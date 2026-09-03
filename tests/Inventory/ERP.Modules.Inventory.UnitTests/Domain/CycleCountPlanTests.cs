using ERP.Modules.Inventory.Domain.CycleCounts;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using CycleCountPlanAggregate = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class CycleCountPlanTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly PlanDate = new(2026, 7, 20);

    private static CycleCountPlanAggregate CreatePlan(decimal systemQuantity = 10m, string code = "cc-1") =>
        CycleCountPlanAggregate.Create(
            TenantId, CompanyId, code, WarehouseId, PlanDate, ActorId, "Alice", "remark",
            [new CycleCountTaskInput(ProductId, "LOT-1", "BATCH-1", systemQuantity, null)], ActorId);

    [Fact]
    public void Create_Should_UppercaseCode_And_SetDraftStatus()
    {
        var plan = CreatePlan();

        plan.Code.Should().Be("CC-1");
        plan.Status.Should().Be(CycleCountPlanStatus.Draft);
        plan.Tasks.Should().ContainSingle();
        plan.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "CycleCountPlanCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NoTasks() =>
        FluentActions.Invoking(() => CycleCountPlanAggregate.Create(
                TenantId, CompanyId, "cc-2", WarehouseId, PlanDate, ActorId, "Alice", null, [], ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_PLAN_NO_TASKS");

    [Fact]
    public void Create_Should_Throw_When_CodeMissing() =>
        FluentActions.Invoking(() => CreatePlan(code: " "))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_PLAN_CODE_REQUIRED");

    [Fact]
    public void RecordTaskCount_Should_SetVariance_When_Surplus()
    {
        var plan = CreatePlan(systemQuantity: 10m);
        var taskId = plan.Tasks.Single().Id;

        plan.RecordTaskCount(taskId, 15m, "found extra");

        var task = plan.Tasks.Single();
        task.CountedQuantity.Should().Be(15m);
        task.Variance.Should().Be(5m);
        task.Status.Should().Be(CycleCountTaskStatus.Counted);
    }

    [Fact]
    public void RecordTaskCount_Should_SetVariance_When_Shortage()
    {
        var plan = CreatePlan(systemQuantity: 10m);
        var taskId = plan.Tasks.Single().Id;

        plan.RecordTaskCount(taskId, 6m, null);

        plan.Tasks.Single().Variance.Should().Be(-4m);
    }

    [Fact]
    public void RecordTaskCount_Should_Throw_When_AlreadyCounted()
    {
        var plan = CreatePlan();
        var taskId = plan.Tasks.Single().Id;
        plan.RecordTaskCount(taskId, 10m, null);

        FluentActions.Invoking(() => plan.RecordTaskCount(taskId, 12m, null))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_TASK_ALREADY_COUNTED");
    }

    [Fact]
    public void RequestTaskRecount_Should_ResetTask_And_IncrementRecountCount()
    {
        var plan = CreatePlan();
        var taskId = plan.Tasks.Single().Id;
        plan.RecordTaskCount(taskId, 12m, null);

        plan.RequestTaskRecount(taskId);

        var task = plan.Tasks.Single();
        task.Status.Should().Be(CycleCountTaskStatus.Pending);
        task.CountedQuantity.Should().BeNull();
        task.Variance.Should().BeNull();
        task.RecountCount.Should().Be(1);
    }

    [Fact]
    public void RequestTaskRecount_Should_Throw_When_NotCounted()
    {
        var plan = CreatePlan();
        var taskId = plan.Tasks.Single().Id;

        FluentActions.Invoking(() => plan.RequestTaskRecount(taskId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_TASK_NOT_COUNTED");
    }

    [Fact]
    public void Submit_Should_Throw_When_AnyTaskPending()
    {
        var plan = CreatePlan();

        FluentActions.Invoking(() => plan.Submit(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_TASKS_INCOMPLETE");
    }

    [Fact]
    public void Submit_Should_Succeed_When_AllTasksCounted()
    {
        var plan = CreatePlan();
        plan.RecordTaskCount(plan.Tasks.Single().Id, 10m, null);

        plan.Submit(ActorId);

        plan.Status.Should().Be(CycleCountPlanStatus.Submitted);
        plan.DomainEvents.Should().Contain(e => e.GetType().Name == "CycleCountPlanSubmitted");
    }

    [Fact]
    public void Approve_Should_Throw_When_NotSubmitted() =>
        FluentActions.Invoking(() => CreatePlan().Approve(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_PLAN_INVALID_TRANSITION");

    [Fact]
    public void Complete_Should_Throw_When_NotApproved() =>
        FluentActions.Invoking(() => CreatePlan().Complete(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_PLAN_INVALID_TRANSITION");

    [Fact]
    public void FullLifecycle_Should_ReachCompleted()
    {
        var plan = CreatePlan();
        plan.RecordTaskCount(plan.Tasks.Single().Id, 10m, null);
        plan.Submit(ActorId);
        plan.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        plan.Approve(ActorId);
        plan.Complete(ActorId);

        plan.Status.Should().Be(CycleCountPlanStatus.Completed);
        plan.DomainEvents.Should().Contain(e => e.GetType().Name == "CycleCountPlanCompleted");
    }

    [Theory]
    [InlineData(CycleCountPlanStatus.Draft)]
    [InlineData(CycleCountPlanStatus.Submitted)]
    [InlineData(CycleCountPlanStatus.Approved)]
    public void Cancel_Should_Succeed_From_DraftSubmittedOrApproved(CycleCountPlanStatus status)
    {
        var plan = CreatePlan();
        if (status is CycleCountPlanStatus.Submitted or CycleCountPlanStatus.Approved)
        {
            plan.RecordTaskCount(plan.Tasks.Single().Id, 10m, null);
            plan.Submit(ActorId);
        }

        if (status == CycleCountPlanStatus.Approved)
        {
            plan.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
            plan.Approve(ActorId);
        }

        plan.Cancel(ActorId);

        plan.Status.Should().Be(CycleCountPlanStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyCompleted()
    {
        var plan = CreatePlan();
        plan.RecordTaskCount(plan.Tasks.Single().Id, 10m, null);
        plan.Submit(ActorId);
        plan.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        plan.Approve(ActorId);
        plan.Complete(ActorId);

        FluentActions.Invoking(() => plan.Cancel(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("CYCLE_COUNT_PLAN_INVALID_TRANSITION");
    }
}

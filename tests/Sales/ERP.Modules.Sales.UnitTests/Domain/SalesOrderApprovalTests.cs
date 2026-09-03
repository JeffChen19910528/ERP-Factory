using ERP.Modules.Sales.Domain.SalesOrderApprovals;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using SalesOrderApprovalAggregate = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class SalesOrderApprovalTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid SalesOrderId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static SalesOrderApprovalAggregate CreateSingleLevel() =>
        SalesOrderApprovalAggregate.Create(TenantId, CompanyId, SalesOrderId, [new ApprovalStepDefinition(1, "SalesManager")], ActorId);

    private static SalesOrderApprovalAggregate CreateTwoSequentialLevels() =>
        SalesOrderApprovalAggregate.Create(
            TenantId, CompanyId, SalesOrderId,
            [new ApprovalStepDefinition(1, "SalesManager"), new ApprovalStepDefinition(2, "Finance")], ActorId);

    private static SalesOrderApprovalAggregate CreateParallelLevel() =>
        SalesOrderApprovalAggregate.Create(
            TenantId, CompanyId, SalesOrderId,
            [new ApprovalStepDefinition(1, "DepartmentManager"), new ApprovalStepDefinition(1, "CompanyManager")], ActorId);

    [Fact]
    public void Create_Should_SetPendingStatusAndFirstLevel()
    {
        var approval = CreateTwoSequentialLevels();

        approval.Status.Should().Be(SalesOrderApprovalStatus.Pending);
        approval.CurrentLevel.Should().Be(1);
        approval.Steps.Should().HaveCount(2);
        approval.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "SalesOrderApprovalCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NoSteps()
    {
        var act = () => SalesOrderApprovalAggregate.Create(TenantId, CompanyId, SalesOrderId, [], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "APPROVAL_CHAIN_EMPTY");
    }

    [Fact]
    public void RecordDecision_Should_Complete_SingleLevelApproval()
    {
        var approval = CreateSingleLevel();

        approval.RecordDecision(1, ActorId, approved: true, "ok", ActorId);

        approval.Status.Should().Be(SalesOrderApprovalStatus.Approved);
        approval.History.Should().ContainSingle(h => h.NewStatus == SalesOrderApprovalStatus.Approved);
    }

    [Fact]
    public void RecordDecision_Should_AdvanceLevel_ThenComplete_ForSequentialLevels()
    {
        var approval = CreateTwoSequentialLevels();

        approval.RecordDecision(1, ActorId, approved: true, null, ActorId);
        approval.CurrentLevel.Should().Be(2);
        approval.Status.Should().Be(SalesOrderApprovalStatus.Pending);

        approval.RecordDecision(2, ActorId, approved: true, null, ActorId);
        approval.Status.Should().Be(SalesOrderApprovalStatus.Approved);
    }

    [Fact]
    public void RecordDecision_Should_Reject_RegardlessOfLevel()
    {
        var approval = CreateTwoSequentialLevels();

        approval.RecordDecision(1, ActorId, approved: false, "denied", ActorId);

        approval.Status.Should().Be(SalesOrderApprovalStatus.Rejected);
    }

    [Fact]
    public void RecordDecision_Should_RequireAllParallelSteps_BeforeCompleting()
    {
        var approval = CreateParallelLevel();
        var firstStep = approval.Steps.First().StepNumber;
        var secondStep = approval.Steps.Last().StepNumber;

        approval.RecordDecision(firstStep, ActorId, approved: true, null, ActorId);
        approval.Status.Should().Be(SalesOrderApprovalStatus.Pending);

        approval.RecordDecision(secondStep, ActorId, approved: true, null, ActorId);
        approval.Status.Should().Be(SalesOrderApprovalStatus.Approved);
    }

    [Fact]
    public void RecordDecision_Should_Throw_When_StepNotAtCurrentLevel()
    {
        var approval = CreateTwoSequentialLevels();
        var secondLevelStep = approval.Steps.Single(s => s.Level == 2).StepNumber;

        var act = () => approval.RecordDecision(secondLevelStep, ActorId, approved: true, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "APPROVAL_STEP_NOT_ACTIONABLE");
    }

    [Fact]
    public void RecordDecision_Should_Throw_When_AlreadyDecided()
    {
        var approval = CreateSingleLevel();
        approval.RecordDecision(1, ActorId, approved: true, null, ActorId);

        var act = () => approval.RecordDecision(1, ActorId, approved: true, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Delegate_Should_ReassignStep()
    {
        var approval = CreateSingleLevel();
        var toApprover = Guid.NewGuid();

        approval.Delegate(1, ActorId, toApprover, ActorId);

        approval.Steps.Single().AssignedApproverId.Should().Be(toApprover);
        approval.Steps.Single().Status.Should().Be(ApprovalStepStatus.Delegated);
    }

    [Fact]
    public void Escalate_Should_RecordHistory_WithoutChangingStatus()
    {
        var approval = CreateSingleLevel();

        approval.Escalate(1, "no response", ActorId);

        approval.Status.Should().Be(SalesOrderApprovalStatus.Pending);
        approval.History.Should().ContainSingle(h => h.Decision == ApprovalDecision.Escalated);
    }

    [Fact]
    public void Recall_Should_SetRecalledStatus()
    {
        var approval = CreateSingleLevel();

        approval.Recall(ActorId);

        approval.Status.Should().Be(SalesOrderApprovalStatus.Recalled);
    }

    [Fact]
    public void Recall_Should_Throw_When_NotPending()
    {
        var approval = CreateSingleLevel();
        approval.RecordDecision(1, ActorId, approved: true, null, ActorId);

        var act = () => approval.Recall(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "APPROVAL_NOT_PENDING");
    }

    [Fact]
    public void Resubmit_Should_ResetStepsAndPreserveHistory()
    {
        var approval = CreateSingleLevel();
        approval.RecordDecision(1, ActorId, approved: false, "denied", ActorId);

        approval.Resubmit([new ApprovalStepDefinition(1, "Finance")], ActorId);

        approval.Status.Should().Be(SalesOrderApprovalStatus.Pending);
        approval.Steps.Should().ContainSingle(s => s.ApproverRole == "Finance" && s.Status == ApprovalStepStatus.Pending);
        approval.History.Should().HaveCount(2);
    }

    [Fact]
    public void Resubmit_Should_Throw_When_StillPending()
    {
        var approval = CreateSingleLevel();

        var act = () => approval.Resubmit([new ApprovalStepDefinition(1, "Finance")], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "APPROVAL_INVALID_TRANSITION");
    }

    [Fact]
    public void Override_Should_ForceApprove_SkippingRemainingSteps()
    {
        var approval = CreateTwoSequentialLevels();

        approval.Override(approved: true, "executive decision", ActorId);

        approval.Status.Should().Be(SalesOrderApprovalStatus.Approved);
        approval.Steps.Should().OnlyContain(s => s.Status == ApprovalStepStatus.Approved);
        approval.History.Should().ContainSingle(h => h.Decision == ApprovalDecision.Overridden);
    }

    [Fact]
    public void Override_Should_ForceReject()
    {
        var approval = CreateTwoSequentialLevels();

        approval.Override(approved: false, "risk too high", ActorId);

        approval.Status.Should().Be(SalesOrderApprovalStatus.Rejected);
    }

    [Fact]
    public void Override_Should_Throw_When_ReasonMissing()
    {
        var approval = CreateSingleLevel();

        var act = () => approval.Override(true, " ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "APPROVAL_OVERRIDE_REASON_REQUIRED");
    }
}

using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.UnitTests.Domain;

public class WarehouseTaskTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SourceBinId = Guid.NewGuid();
    private static readonly Guid DestinationBinId = Guid.NewGuid();

    private static WarehouseTask CreatePutAway() =>
        WarehouseTask.Create(
            TenantId, CompanyId, WarehouseTaskType.PutAway, WarehouseId, ProductId, 10m, "LOT-1", "BATCH-1", null,
            null, DestinationBinId, WarehouseTaskPriority.Medium, "Purchase.GoodsReceipt", Guid.NewGuid(), null, ActorId);

    private static WarehouseTask CreateMovement() =>
        WarehouseTask.Create(
            TenantId, CompanyId, WarehouseTaskType.Movement, WarehouseId, ProductId, 5m, null, null, null,
            SourceBinId, DestinationBinId, WarehouseTaskPriority.Low, null, null, null, ActorId);

    [Fact]
    public void Create_Should_SetPendingStatus()
    {
        var task = CreatePutAway();

        task.Status.Should().Be(WarehouseTaskStatus.Pending);
        task.TaskType.Should().Be(WarehouseTaskType.PutAway);
        task.DestinationBinId.Should().Be(DestinationBinId);
    }

    [Fact]
    public void Create_Should_Throw_When_WarehouseIdEmpty()
    {
        var act = () => WarehouseTask.Create(
            TenantId, CompanyId, WarehouseTaskType.PutAway, Guid.Empty, ProductId, 10m, null, null, null, null,
            DestinationBinId, WarehouseTaskPriority.Medium, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_WAREHOUSE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_QuantityNotPositive()
    {
        var act = () => WarehouseTask.Create(
            TenantId, CompanyId, WarehouseTaskType.PutAway, WarehouseId, ProductId, 0m, null, null, null, null,
            DestinationBinId, WarehouseTaskPriority.Medium, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_QUANTITY_MUST_BE_POSITIVE");
    }

    [Fact]
    public void Create_PutAway_Should_Throw_When_NoDestinationBin()
    {
        var act = () => WarehouseTask.Create(
            TenantId, CompanyId, WarehouseTaskType.PutAway, WarehouseId, ProductId, 10m, null, null, null, null,
            null, WarehouseTaskPriority.Medium, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_DESTINATION_BIN_REQUIRED");
    }

    [Fact]
    public void Create_Picking_Should_Throw_When_NoSourceBin()
    {
        var act = () => WarehouseTask.Create(
            TenantId, CompanyId, WarehouseTaskType.Picking, WarehouseId, ProductId, 10m, null, null, null, null,
            null, WarehouseTaskPriority.Medium, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_SOURCE_BIN_REQUIRED");
    }

    [Theory]
    [InlineData(WarehouseTaskType.Movement)]
    [InlineData(WarehouseTaskType.Replenishment)]
    public void Create_MovementOrReplenishment_Should_Throw_When_MissingEitherBin(WarehouseTaskType taskType)
    {
        var act = () => WarehouseTask.Create(
            TenantId, CompanyId, taskType, WarehouseId, ProductId, 10m, null, null, null, SourceBinId,
            null, WarehouseTaskPriority.Medium, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_SOURCE_AND_DESTINATION_BIN_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_SourceAndDestinationBinAreSame()
    {
        var act = () => WarehouseTask.Create(
            TenantId, CompanyId, WarehouseTaskType.Movement, WarehouseId, ProductId, 10m, null, null, null, SourceBinId,
            SourceBinId, WarehouseTaskPriority.Medium, null, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_SAME_BIN");
    }

    [Fact]
    public void Assign_Should_TransitionPendingToAssigned()
    {
        var task = CreatePutAway();
        var userId = Guid.NewGuid();

        task.Assign(userId, "Alice", ActorId);

        task.Status.Should().Be(WarehouseTaskStatus.Assigned);
        task.AssignedToUserId.Should().Be(userId);
        task.AssignedToUserName.Should().Be("Alice");
    }

    [Fact]
    public void Assign_Should_NotRevertStatus_WhenAlreadyInProgress()
    {
        var task = CreatePutAway();
        task.Assign(Guid.NewGuid(), "Alice", ActorId);
        task.Start(ActorId);

        task.Assign(Guid.NewGuid(), "Bob", ActorId);

        task.Status.Should().Be(WarehouseTaskStatus.InProgress);
        task.AssignedToUserName.Should().Be("Bob");
    }

    [Fact]
    public void Start_Should_Throw_When_NotAssigned()
    {
        var task = CreatePutAway();

        var act = () => task.Start(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_INVALID_TRANSITION");
    }

    [Fact]
    public void Complete_Should_Throw_When_NotInProgress()
    {
        var task = CreatePutAway();
        task.Assign(Guid.NewGuid(), "Alice", ActorId);

        var act = () => task.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_INVALID_TRANSITION");
    }

    [Fact]
    public void FullLifecycle_Should_ReachCompleted()
    {
        var task = CreateMovement();

        task.Assign(Guid.NewGuid(), "Alice", ActorId);
        task.Start(ActorId);
        task.Complete(ActorId);

        task.Status.Should().Be(WarehouseTaskStatus.Completed);
    }

    [Theory]
    [InlineData(WarehouseTaskStatus.Pending)]
    [InlineData(WarehouseTaskStatus.Assigned)]
    [InlineData(WarehouseTaskStatus.InProgress)]
    public void Cancel_Should_Succeed_FromNonTerminalStates(WarehouseTaskStatus status)
    {
        var task = CreateMovement();
        if (status is WarehouseTaskStatus.Assigned or WarehouseTaskStatus.InProgress)
        {
            task.Assign(Guid.NewGuid(), "Alice", ActorId);
        }

        if (status == WarehouseTaskStatus.InProgress)
        {
            task.Start(ActorId);
        }

        task.Cancel(ActorId);

        task.Status.Should().Be(WarehouseTaskStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyCompleted()
    {
        var task = CreateMovement();
        task.Assign(Guid.NewGuid(), "Alice", ActorId);
        task.Start(ActorId);
        task.Complete(ActorId);

        var act = () => task.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_INVALID_TRANSITION");
    }

    [Fact]
    public void ChangePriority_Should_UpdatePriority()
    {
        var task = CreatePutAway();

        task.ChangePriority(WarehouseTaskPriority.Urgent, ActorId);

        task.Priority.Should().Be(WarehouseTaskPriority.Urgent);
    }

    [Fact]
    public void ChangePriority_Should_Throw_When_Terminal()
    {
        var task = CreateMovement();
        task.Assign(Guid.NewGuid(), "Alice", ActorId);
        task.Start(ActorId);
        task.Complete(ActorId);

        var act = () => task.ChangePriority(WarehouseTaskPriority.Urgent, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_INVALID_TRANSITION");
    }
}

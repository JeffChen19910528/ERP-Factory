using ERP.Modules.WarehouseManagement.Domain.CrossDock;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using CrossDockTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTask;

namespace ERP.Modules.WarehouseManagement.UnitTests.CrossDock;

public class CrossDockTaskTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseTaskId = Guid.NewGuid();
    private static readonly Guid SourceBinId = Guid.NewGuid();
    private static readonly Guid DestinationBinId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CrossDockTaskAggregate CreateTask() =>
        CrossDockTaskAggregate.Create(
            TenantId, CompanyId, WarehouseTaskId, SourceBinId, DestinationBinId, "Purchase.GoodsReceipt", Guid.NewGuid(),
            "WarehouseManagement.PickListLine", Guid.NewGuid(), "Remark", ActorId);

    [Fact]
    public void Create_Should_SetIdentifiedStatus()
    {
        var task = CreateTask();

        task.Status.Should().Be(CrossDockTaskStatus.Identified);
        task.SourceBinId.Should().Be(SourceBinId);
        task.DestinationBinId.Should().Be(DestinationBinId);
    }

    [Fact]
    public void Create_Should_Throw_When_WarehouseTaskIdEmpty()
    {
        var act = () => CrossDockTaskAggregate.Create(
            TenantId, CompanyId, Guid.Empty, SourceBinId, DestinationBinId, null, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CROSS_DOCK_WAREHOUSE_TASK_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_SourceBinIdEmpty()
    {
        var act = () => CrossDockTaskAggregate.Create(
            TenantId, CompanyId, WarehouseTaskId, Guid.Empty, DestinationBinId, null, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CROSS_DOCK_SOURCE_BIN_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_DestinationBinIdEmpty()
    {
        var act = () => CrossDockTaskAggregate.Create(
            TenantId, CompanyId, WarehouseTaskId, SourceBinId, Guid.Empty, null, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CROSS_DOCK_DESTINATION_BIN_REQUIRED");
    }

    [Fact]
    public void RecordSourceBinConfirmation_Should_FlagException_When_Mismatch()
    {
        var task = CreateTask();

        task.RecordSourceBinConfirmation(isMatch: false, ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Exception);
        task.ExceptionReason.Should().Be("CROSS_DOCK_SOURCE_BIN_MISMATCH");
    }

    [Fact]
    public void RecordItemConfirmation_Should_FlagException_When_VariantMismatch()
    {
        var task = CreateTask();

        task.RecordItemConfirmation("LOT-2", null, null, isVariantMatch: false, ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Exception);
        task.ExceptionReason.Should().Be("CROSS_DOCK_ITEM_MISMATCH");
    }

    [Fact]
    public void RecordDestinationBinConfirmation_Should_FlagException_When_Mismatch()
    {
        var task = CreateTask();

        task.RecordDestinationBinConfirmation(isMatch: false, ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Exception);
        task.ExceptionReason.Should().Be("CROSS_DOCK_DESTINATION_BIN_MISMATCH");
    }

    [Fact]
    public void AllThreeConfirmations_Should_TransitionToConfirmed()
    {
        var task = CreateTask();

        task.RecordSourceBinConfirmation(isMatch: true, ActorId);
        task.RecordItemConfirmation("LOT-1", null, null, isVariantMatch: true, ActorId);
        task.RecordDestinationBinConfirmation(isMatch: true, ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Confirmed);
        task.IsSourceBinConfirmed.Should().BeTrue();
        task.IsItemConfirmed.Should().BeTrue();
        task.IsDestinationBinConfirmed.Should().BeTrue();
    }

    [Fact]
    public void PartialConfirmations_Should_NotTransitionToConfirmed()
    {
        var task = CreateTask();

        task.RecordSourceBinConfirmation(isMatch: true, ActorId);
        task.RecordItemConfirmation(null, null, null, isVariantMatch: true, ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Identified);
    }

    [Fact]
    public void ResolveException_Should_ResetToIdentified_AndClearAllThreeConfirmations()
    {
        var task = CreateTask();
        task.RecordSourceBinConfirmation(isMatch: true, ActorId);
        task.RecordItemConfirmation("LOT-1", null, null, isVariantMatch: false, ActorId);

        task.ResolveException(ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Identified);
        task.ExceptionReason.Should().BeNull();
        task.IsSourceBinConfirmed.Should().BeFalse();
        task.IsItemConfirmed.Should().BeFalse();
        task.IsDestinationBinConfirmed.Should().BeFalse();
    }

    [Fact]
    public void ResolveException_Should_Throw_When_NotInException()
    {
        var task = CreateTask();

        var act = () => task.ResolveException(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CROSS_DOCK_NOT_IN_EXCEPTION");
    }

    [Fact]
    public void Complete_Should_Throw_When_NotConfirmed()
    {
        var task = CreateTask();

        var act = () => task.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CROSS_DOCK_NOT_CONFIRMED");
    }

    [Fact]
    public void Complete_Should_Succeed_WhenConfirmed()
    {
        var task = CreateTask();
        task.RecordSourceBinConfirmation(isMatch: true, ActorId);
        task.RecordItemConfirmation(null, null, null, isVariantMatch: true, ActorId);
        task.RecordDestinationBinConfirmation(isMatch: true, ActorId);

        task.Complete(ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Completed);
    }

    [Theory]
    [InlineData(CrossDockTaskStatus.Identified)]
    [InlineData(CrossDockTaskStatus.Exception)]
    public void Cancel_Should_Succeed_FromNonTerminalStatus(CrossDockTaskStatus status)
    {
        var task = CreateTask();
        if (status == CrossDockTaskStatus.Exception)
        {
            task.RecordSourceBinConfirmation(isMatch: false, ActorId);
        }

        task.Cancel(ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Succeed_FromConfirmed()
    {
        var task = CreateTask();
        task.RecordSourceBinConfirmation(isMatch: true, ActorId);
        task.RecordItemConfirmation(null, null, null, isVariantMatch: true, ActorId);
        task.RecordDestinationBinConfirmation(isMatch: true, ActorId);

        task.Cancel(ActorId);

        task.Status.Should().Be(CrossDockTaskStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyCompleted()
    {
        var task = CreateTask();
        task.RecordSourceBinConfirmation(isMatch: true, ActorId);
        task.RecordItemConfirmation(null, null, null, isVariantMatch: true, ActorId);
        task.RecordDestinationBinConfirmation(isMatch: true, ActorId);
        task.Complete(ActorId);

        var act = () => task.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CROSS_DOCK_INVALID_TRANSITION");
    }

    [Fact]
    public void RecordSourceBinConfirmation_Should_Throw_When_NotConfirmable()
    {
        var task = CreateTask();
        task.RecordSourceBinConfirmation(isMatch: false, ActorId);

        var act = () => task.RecordSourceBinConfirmation(isMatch: true, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CROSS_DOCK_NOT_CONFIRMABLE");
    }
}

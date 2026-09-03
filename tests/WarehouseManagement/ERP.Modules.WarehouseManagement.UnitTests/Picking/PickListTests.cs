using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;

namespace ERP.Modules.WarehouseManagement.UnitTests.Picking;

public class PickListTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ShipmentId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static PickListLineInput DirectedLine(decimal requestedQuantity = 10m) => new(
        Guid.NewGuid(), Guid.NewGuid(), requestedQuantity, Guid.NewGuid(), true, Guid.NewGuid());

    private static PickListLineInput ManualLine(decimal requestedQuantity = 10m) => new(
        Guid.NewGuid(), Guid.NewGuid(), requestedQuantity, null, false, Guid.NewGuid());

    private static PickListAggregate CreateDirected(params PickListLineInput[] lines) =>
        PickListAggregate.Create(TenantId, CompanyId, ShipmentId, WarehouseId, PickingStrategy.Directed, null, lines, ActorId);

    [Fact]
    public void Create_Should_SetPendingStatus_And_DeriveLines()
    {
        var pickList = CreateDirected(DirectedLine(), DirectedLine());

        pickList.Status.Should().Be(PickListStatus.Pending);
        pickList.Lines.Should().HaveCount(2);
        pickList.Lines.Should().OnlyContain(l => l.IsDirected && l.SuggestedBinId.HasValue);
    }

    [Fact]
    public void Create_Should_Throw_When_ShipmentIdEmpty()
    {
        var act = () => PickListAggregate.Create(
            TenantId, CompanyId, Guid.Empty, WarehouseId, PickingStrategy.Manual, null, [ManualLine()], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PICK_LIST_SHIPMENT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_WarehouseIdEmpty()
    {
        var act = () => PickListAggregate.Create(
            TenantId, CompanyId, ShipmentId, Guid.Empty, PickingStrategy.Manual, null, [ManualLine()], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PICK_LIST_WAREHOUSE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => PickListAggregate.Create(
            TenantId, CompanyId, ShipmentId, WarehouseId, PickingStrategy.Manual, null, [], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_NO_LINES");
    }

    [Fact]
    public void ConfirmLine_Should_TransitionHeader_FromPending_ToInProgress()
    {
        var line = DirectedLine();
        var pickList = CreateDirected(line);

        pickList.ConfirmLine(pickList.Lines.First().Id, line.SuggestedBinId, false, line.ProductId, 5m, null, null, null, ActorId);

        pickList.Status.Should().Be(PickListStatus.InProgress);
    }

    [Fact]
    public void Complete_Should_Throw_PickListHasIncompleteLines_When_AnyLineNotTerminal()
    {
        var pickList = CreateDirected(DirectedLine());

        var act = () => pickList.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_HAS_INCOMPLETE_LINES");
    }

    [Fact]
    public void Complete_Should_Succeed_When_EveryLineTerminal()
    {
        var line = DirectedLine(10m);
        var pickList = CreateDirected(line);
        var lineId = pickList.Lines.First().Id;

        pickList.ConfirmLine(lineId, line.SuggestedBinId, false, line.ProductId, 10m, null, null, null, ActorId);

        pickList.Complete(ActorId);

        pickList.Status.Should().Be(PickListStatus.Completed);
    }

    [Fact]
    public void Complete_Should_Throw_When_AlreadyCompleted()
    {
        var line = DirectedLine(10m);
        var pickList = CreateDirected(line);
        var lineId = pickList.Lines.First().Id;
        pickList.ConfirmLine(lineId, line.SuggestedBinId, false, line.ProductId, 10m, null, null, null, ActorId);
        pickList.Complete(ActorId);

        var act = () => pickList.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_INVALID_TRANSITION");
    }

    [Fact]
    public void Cancel_Should_Succeed_When_Pending()
    {
        var pickList = CreateDirected(DirectedLine());

        pickList.Cancel(ActorId);

        pickList.Status.Should().Be(PickListStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_NotPending_Because_ALineAlreadyConfirmed()
    {
        var line = DirectedLine(10m);
        var pickList = CreateDirected(line);
        var lineId = pickList.Lines.First().Id;
        pickList.ConfirmLine(lineId, line.SuggestedBinId, false, line.ProductId, 5m, null, null, null, ActorId);

        var act = () => pickList.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_CANNOT_CANCEL");
    }
}

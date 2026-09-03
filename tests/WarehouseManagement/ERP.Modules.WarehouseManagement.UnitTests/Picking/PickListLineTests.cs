using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;

namespace ERP.Modules.WarehouseManagement.UnitTests.Picking;

/// <summary>Exercises PickListLine's own business rules through PickList's public aggregate API - the Line's
/// constructor and mutating methods are internal (PickListLine is an owned entity, never independently
/// constructed), exactly like GoodsReceiptLine's own equivalent testing precedent.</summary>
public class PickListLineTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ShipmentId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid SuggestedBinId = Guid.NewGuid();

    private static PickListAggregate CreateWithDirectedLine(decimal requestedQuantity = 10m)
    {
        var line = new PickListLineInput(Guid.NewGuid(), ProductId, requestedQuantity, SuggestedBinId, true, Guid.NewGuid());
        return PickListAggregate.Create(TenantId, CompanyId, ShipmentId, WarehouseId, PickingStrategy.Directed, null, [line], ActorId);
    }

    private static PickListAggregate CreateWithManualLine(decimal requestedQuantity = 10m)
    {
        var line = new PickListLineInput(Guid.NewGuid(), ProductId, requestedQuantity, null, false, Guid.NewGuid());
        return PickListAggregate.Create(TenantId, CompanyId, ShipmentId, WarehouseId, PickingStrategy.Manual, null, [line], ActorId);
    }

    [Fact]
    public void ConfirmLine_Directed_Should_FlagException_When_BinMismatch()
    {
        var pickList = CreateWithDirectedLine();
        var line = pickList.Lines.First();

        pickList.ConfirmLine(line.Id, Guid.NewGuid(), binMismatch: true, null, null, null, null, null, ActorId);

        line.LineStatus.Should().Be(PickListLineStatus.Exception);
        line.ExceptionReason.Should().Be("PICK_BIN_MISMATCH");
        line.PickedQuantity.Should().Be(0);
    }

    [Fact]
    public void ConfirmLine_Manual_Should_AcceptAnyBin_WithoutException()
    {
        var pickList = CreateWithManualLine();
        var line = pickList.Lines.First();
        var confirmedBin = Guid.NewGuid();

        pickList.ConfirmLine(line.Id, confirmedBin, binMismatch: false, null, null, null, null, null, ActorId);

        line.LineStatus.Should().NotBe(PickListLineStatus.Exception);
        line.ConfirmedBinId.Should().Be(confirmedBin);
    }

    [Fact]
    public void ConfirmLine_Should_Throw_ProductMismatch_When_ProductDiffers()
    {
        var pickList = CreateWithDirectedLine();
        var line = pickList.Lines.First();

        var act = () => pickList.ConfirmLine(line.Id, null, false, Guid.NewGuid(), 1m, null, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_PRODUCT_MISMATCH");
        line.PickedQuantity.Should().Be(0);
    }

    [Fact]
    public void ConfirmLine_Should_AccumulateQuantity_AcrossCalls_And_ReachPicked()
    {
        var pickList = CreateWithDirectedLine(10m);
        var line = pickList.Lines.First();

        pickList.ConfirmLine(line.Id, null, false, ProductId, 6m, null, null, null, ActorId);
        line.PickedQuantity.Should().Be(6m);
        line.LineStatus.Should().Be(PickListLineStatus.InProgress);

        pickList.ConfirmLine(line.Id, null, false, ProductId, 4m, null, null, null, ActorId);
        line.PickedQuantity.Should().Be(10m);
        line.LineStatus.Should().Be(PickListLineStatus.Picked);
    }

    [Fact]
    public void ConfirmLine_Should_Throw_QuantityExceedsRequested_When_OverConfirmed()
    {
        var pickList = CreateWithDirectedLine(10m);
        var line = pickList.Lines.First();
        pickList.ConfirmLine(line.Id, null, false, ProductId, 6m, null, null, null, ActorId);

        var act = () => pickList.ConfirmLine(line.Id, null, false, ProductId, 5m, null, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_QUANTITY_EXCEEDS_REQUESTED");
        line.PickedQuantity.Should().Be(6m);
    }

    [Fact]
    public void ShortPickLine_Should_FreezePickedQuantity_AsTerminal()
    {
        var pickList = CreateWithDirectedLine(10m);
        var line = pickList.Lines.First();
        pickList.ConfirmLine(line.Id, null, false, ProductId, 4m, null, null, null, ActorId);

        pickList.ShortPickLine(line.Id, "Out of stock", ActorId);

        line.LineStatus.Should().Be(PickListLineStatus.ShortPicked);
        line.PickedQuantity.Should().Be(4m);
        line.ShortPickReason.Should().Be("Out of stock");
        line.IsTerminal.Should().BeTrue();
    }

    [Fact]
    public void ShortPickLine_Should_Throw_When_AlreadyTerminal()
    {
        var pickList = CreateWithDirectedLine(10m);
        var line = pickList.Lines.First();
        pickList.ConfirmLine(line.Id, null, false, ProductId, 10m, null, null, null, ActorId);

        var act = () => pickList.ShortPickLine(line.Id, "Too late", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_LINE_NOT_SHORT_PICKABLE");
    }

    [Fact]
    public void ReportExceptionOnLine_Should_FlagException_WithSuppliedReason()
    {
        var pickList = CreateWithDirectedLine();
        var line = pickList.Lines.First();

        pickList.ReportExceptionOnLine(line.Id, "PICK_DAMAGED_GOODS", ActorId);

        line.LineStatus.Should().Be(PickListLineStatus.Exception);
        line.ExceptionReason.Should().Be("PICK_DAMAGED_GOODS");
    }

    [Fact]
    public void ResolveLineException_Should_ReturnToPending_But_RetainPickedQuantity()
    {
        var pickList = CreateWithDirectedLine(10m);
        var line = pickList.Lines.First();
        pickList.ConfirmLine(line.Id, null, false, ProductId, 4m, null, null, null, ActorId);
        pickList.ConfirmLine(line.Id, Guid.NewGuid(), binMismatch: true, null, null, null, null, null, ActorId);
        line.LineStatus.Should().Be(PickListLineStatus.Exception);

        pickList.ResolveLineException(line.Id, ActorId);

        line.LineStatus.Should().Be(PickListLineStatus.Pending);
        line.PickedQuantity.Should().Be(4m);
        line.ExceptionReason.Should().BeNull();
        line.ConfirmedBinId.Should().BeNull();
    }

    [Fact]
    public void ResolveLineException_Should_Throw_When_NotInException()
    {
        var pickList = CreateWithDirectedLine();
        var line = pickList.Lines.First();

        var act = () => pickList.ResolveLineException(line.Id, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_LINE_NOT_IN_EXCEPTION");
    }

    [Fact]
    public void ConfirmLine_Should_Throw_NotConfirmable_When_LineAlreadyPicked()
    {
        var pickList = CreateWithDirectedLine(10m);
        var line = pickList.Lines.First();
        pickList.ConfirmLine(line.Id, null, false, ProductId, 10m, null, null, null, ActorId);

        var act = () => pickList.ConfirmLine(line.Id, null, false, ProductId, 1m, null, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_LINE_NOT_CONFIRMABLE");
    }

    [Fact]
    public void IsTerminal_Should_BeFalse_ForPendingOrInProgressOrException()
    {
        var pickList = CreateWithDirectedLine(10m);
        var line = pickList.Lines.First();
        line.IsTerminal.Should().BeFalse();

        pickList.ConfirmLine(line.Id, null, false, ProductId, 4m, null, null, null, ActorId);
        line.IsTerminal.Should().BeFalse();

        pickList.ReportExceptionOnLine(line.Id, "PICK_STOCK_NOT_FOUND", ActorId);
        line.IsTerminal.Should().BeFalse();
    }
}

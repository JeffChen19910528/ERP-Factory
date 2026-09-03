using ERP.Modules.Sales.Domain.Shipments;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class ShipmentTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid SalesOrderId = Guid.NewGuid();

    private static Shipment CreateWithLine(decimal quantity = 10m)
    {
        var shipment = Shipment.Create(Guid.NewGuid(), Guid.NewGuid(), "SHP-001", SalesOrderId, WarehouseId, "test", ActorId);
        shipment.AddLine(Guid.NewGuid(), Guid.NewGuid(), quantity, ActorId);
        return shipment;
    }

    [Fact]
    public void Create_Should_Start_InDraft_With_CreatedHistoryEntry()
    {
        var shipment = Shipment.Create(Guid.NewGuid(), Guid.NewGuid(), "shp-001", SalesOrderId, WarehouseId, null, ActorId);

        shipment.Status.Should().Be(ShipmentStatus.Draft);
        shipment.Code.Should().Be("SHP-001");
        shipment.History.Should().ContainSingle(h => h.Action == ShipmentHistoryAction.Created);
    }

    [Fact]
    public void GeneratePickList_Should_Throw_When_NoLines() =>
        FluentActions.Invoking(() => Shipment.Create(Guid.NewGuid(), Guid.NewGuid(), "SHP-002", SalesOrderId, WarehouseId, null, ActorId).GeneratePickList(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SHIPMENT_NO_LINES");

    [Fact]
    public void FullLifecycle_Should_ProgressThrough_EveryStatus_InOrder()
    {
        var shipment = CreateWithLine();

        shipment.GeneratePickList(ActorId);
        shipment.Status.Should().Be(ShipmentStatus.Picking);

        shipment.ConfirmPicking(ActorId);
        shipment.Status.Should().Be(ShipmentStatus.Packing);

        shipment.ConfirmPacking(ActorId);
        shipment.Status.Should().Be(ShipmentStatus.ReadyToShip);

        shipment.Ship("Carrier A", "Ground", "TRACK-123", 9.99m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 15), ActorId);
        shipment.Status.Should().Be(ShipmentStatus.Shipped);
        shipment.CarrierName.Should().Be("Carrier A");
        shipment.TrackingNumber.Should().Be("TRACK-123");

        shipment.ConfirmDelivery(new DateOnly(2026, 1, 14), "Left at front door", ActorId);
        shipment.Status.Should().Be(ShipmentStatus.Delivered);
        shipment.ActualDeliveryDate.Should().Be(new DateOnly(2026, 1, 14));

        shipment.History.Should().HaveCount(6);
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.Picking)]
    [InlineData(ShipmentStatus.Packing)]
    [InlineData(ShipmentStatus.ReadyToShip)]
    public void Cancel_Should_Succeed_BeforeShipped(ShipmentStatus status)
    {
        var shipment = CreateWithLine();
        Advance(shipment, status);

        shipment.Cancel("no longer needed", ActorId);

        shipment.Status.Should().Be(ShipmentStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_Once_Shipped()
    {
        var shipment = CreateWithLine();
        Advance(shipment, ShipmentStatus.ReadyToShip);
        shipment.Ship("Carrier A", null, "TRACK-1", null, new DateOnly(2026, 1, 1), null, ActorId);

        FluentActions.Invoking(() => shipment.Cancel("too late", ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SHIPMENT_INVALID_TRANSITION");
    }

    [Fact]
    public void Ship_Should_Throw_When_NotReadyToShip() =>
        FluentActions.Invoking(() => CreateWithLine().Ship("Carrier A", null, "TRACK-1", null, new DateOnly(2026, 1, 1), null, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SHIPMENT_INVALID_TRANSITION");

    [Fact]
    public void Ship_Should_Throw_When_TrackingNumberMissing()
    {
        var shipment = CreateWithLine();
        Advance(shipment, ShipmentStatus.ReadyToShip);

        FluentActions.Invoking(() => shipment.Ship("Carrier A", null, "  ", null, new DateOnly(2026, 1, 1), null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("SHIPMENT_TRACKING_NUMBER_REQUIRED");
    }

    [Fact]
    public void ConfirmDelivery_Should_Throw_When_NotShipped() =>
        FluentActions.Invoking(() => CreateWithLine().ConfirmDelivery(new DateOnly(2026, 1, 1), null, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SHIPMENT_INVALID_TRANSITION");

    [Fact]
    public void AddLine_Should_Throw_When_NotDraft()
    {
        var shipment = CreateWithLine();
        shipment.GeneratePickList(ActorId);

        FluentActions.Invoking(() => shipment.AddLine(Guid.NewGuid(), Guid.NewGuid(), 5m, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SHIPMENT_NOT_EDITABLE");
    }

    [Fact]
    public void AddLine_Should_Throw_When_QuantityNotPositive() =>
        FluentActions.Invoking(() => Shipment.Create(Guid.NewGuid(), Guid.NewGuid(), "SHP-003", SalesOrderId, WarehouseId, null, ActorId)
                .AddLine(Guid.NewGuid(), Guid.NewGuid(), 0m, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("SHIPMENT_LINE_QUANTITY_INVALID");

    private static void Advance(Shipment shipment, ShipmentStatus target)
    {
        if (target >= ShipmentStatus.Picking) shipment.GeneratePickList(ActorId);
        if (target >= ShipmentStatus.Packing) shipment.ConfirmPicking(ActorId);
        if (target >= ShipmentStatus.ReadyToShip) shipment.ConfirmPacking(ActorId);
    }
}

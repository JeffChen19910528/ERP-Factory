using ERP.Modules.Sales.Domain.ShipmentRequests;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using ShipmentRequestAggregate = global::ERP.Modules.Sales.Domain.ShipmentRequests.ShipmentRequest;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class ShipmentRequestTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SalesOrderId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static ShipmentRequestAggregate CreateShipmentRequest() =>
        ShipmentRequestAggregate.Create(TenantId, CompanyId, "shp-001", SalesOrderId, WarehouseId, new DateOnly(2026, 1, 5), null, ActorId);

    [Fact]
    public void Create_Should_CreateDraftShipmentRequest()
    {
        var shipmentRequest = CreateShipmentRequest();

        shipmentRequest.Code.Should().Be("SHP-001");
        shipmentRequest.Status.Should().Be(ShipmentRequestStatus.Draft);
    }

    [Fact]
    public void Request_Should_Throw_When_NoLines()
    {
        var shipmentRequest = CreateShipmentRequest();

        var act = () => shipmentRequest.Request(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SHIPMENT_REQUEST_NO_LINES");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionToConfirmed()
    {
        var shipmentRequest = CreateShipmentRequest();
        shipmentRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 10m, ActorId);

        shipmentRequest.Request(ActorId);
        shipmentRequest.Status.Should().Be(ShipmentRequestStatus.Requested);

        shipmentRequest.Confirm(ActorId);
        shipmentRequest.Status.Should().Be(ShipmentRequestStatus.Confirmed);
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyConfirmed()
    {
        var shipmentRequest = CreateShipmentRequest();
        shipmentRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 10m, ActorId);
        shipmentRequest.Request(ActorId);
        shipmentRequest.Confirm(ActorId);

        var act = () => shipmentRequest.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SHIPMENT_REQUEST_INVALID_TRANSITION");
    }

    [Fact]
    public void AddLine_Should_Throw_When_QuantityInvalid()
    {
        var shipmentRequest = CreateShipmentRequest();

        var act = () => shipmentRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 0m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SHIPMENT_REQUEST_LINE_QUANTITY_INVALID");
    }
}

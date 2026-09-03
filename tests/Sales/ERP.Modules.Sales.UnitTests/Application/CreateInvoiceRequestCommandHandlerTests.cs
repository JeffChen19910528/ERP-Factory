using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.InvoiceRequests.Commands.CreateInvoiceRequest;
using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;
using IInvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;
using InvoiceRequestAggregate = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;
using ISalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;
using IShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;
using ShipmentAggregate = global::ERP.Modules.Sales.Domain.Shipments.Shipment;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises CreateInvoiceRequestCommandHandler's own business rule - "the requested amount/quantity
/// per line must not exceed what was actually shipped for that Sales Order line" - the same ceiling
/// pattern CreateShipmentCommandHandler applies against the ordered quantity, applied here against the
/// shipped quantity instead. Also covers "Only a Shipped or Delivered Shipment may back an Invoice
/// Request". Uses mocked ports (Moq) for the cross-aggregate repositories, the same style
/// SubmitSalesOrderForApprovalCommandHandlerTests established.
/// </summary>
public class CreateInvoiceRequestCommandHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static SalesOrderAggregate CreateOrderWithLine(out Guid lineId, decimal quantity = 10m, decimal unitPrice = 100m)
    {
        var order = SalesOrderAggregate.Create(
            TenantId, CompanyId, "SO-2026-000001", CustomerId, WarehouseId, Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);
        order.AddLine(Guid.NewGuid(), quantity, unitPrice, 0m, null, null, null, ActorId);
        order.ConfirmCreated();
        lineId = order.Lines.Single().Id;
        return order;
    }

    private static ShipmentAggregate CreateShippedShipment(Guid salesOrderId, Guid salesOrderLineId, Guid productId, decimal quantity)
    {
        var shipment = ShipmentAggregate.Create(TenantId, CompanyId, "SHP-1", salesOrderId, WarehouseId, null, ActorId);
        shipment.AddLine(salesOrderLineId, productId, quantity, ActorId);
        shipment.GeneratePickList(ActorId);
        shipment.ConfirmPicking(ActorId);
        shipment.ConfirmPacking(ActorId);
        shipment.Ship("Carrier", null, "TRACK-1", null, new DateOnly(2026, 1, 5), null, ActorId);
        return shipment;
    }

    private static (Mock<IInvoiceRequestRepository> InvoiceRequests, Mock<ISalesOrderRepository> SalesOrders, Mock<IShipmentRepository> Shipments,
        Mock<ICurrencyValidationService> Currency, Mock<IUnitOfWork> UnitOfWork, Mock<ICurrentUserContext> CurrentUser) BuildMocks()
    {
        var invoiceRequests = new Mock<IInvoiceRequestRepository>();
        invoiceRequests.Setup(r => r.CodeExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        invoiceRequests.Setup(r => r.GetBySalesOrderIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<InvoiceRequestAggregate>());

        var currency = new Mock<ICurrencyValidationService>();
        currency.Setup(s => s.GetAsync(CurrencyId, It.IsAny<CancellationToken>())).ReturnsAsync(new CurrencyValidationResult(true, true));

        var unitOfWork = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUserContext>();
        currentUser.SetupGet(c => c.UserId).Returns(ActorId);

        return (invoiceRequests, new Mock<ISalesOrderRepository>(), new Mock<IShipmentRepository>(), currency, unitOfWork, currentUser);
    }

    [Fact]
    public async Task Handle_Should_Create_When_RequestedQuantityWithinShipped()
    {
        var order = CreateOrderWithLine(out var lineId, quantity: 10m);
        var productId = order.Lines.Single().ProductId;
        var shipment = CreateShippedShipment(order.Id, lineId, productId, quantity: 10m);

        var (invoiceRequests, salesOrders, shipments, currency, unitOfWork, currentUser) = BuildMocks();
        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        shipments.Setup(r => r.GetByIdAsync(shipment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(shipment);
        shipments.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync([shipment]);

        var handler = new CreateInvoiceRequestCommandHandler(
            invoiceRequests.Object, salesOrders.Object, shipments.Object, currency.Object, unitOfWork.Object, currentUser.Object);

        var command = new CreateInvoiceRequestCommand(
            "inv-req-1", order.Id, shipment.Id, CurrencyId, [new InvoiceRequestLineInput(lineId, productId, 10m, 100m)]);

        var id = await handler.Handle(command, CancellationToken.None);

        id.Should().NotBeEmpty();
        invoiceRequests.Verify(r => r.Add(It.Is<InvoiceRequestAggregate>(i => i.RequestedAmount == 1000m)), Times.Once);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_RequestedQuantityExceedsShipped()
    {
        var order = CreateOrderWithLine(out var lineId, quantity: 10m);
        var productId = order.Lines.Single().ProductId;
        var shipment = CreateShippedShipment(order.Id, lineId, productId, quantity: 5m);

        var (invoiceRequests, salesOrders, shipments, currency, unitOfWork, currentUser) = BuildMocks();
        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        shipments.Setup(r => r.GetByIdAsync(shipment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(shipment);
        shipments.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync([shipment]);

        var handler = new CreateInvoiceRequestCommandHandler(
            invoiceRequests.Object, salesOrders.Object, shipments.Object, currency.Object, unitOfWork.Object, currentUser.Object);

        var command = new CreateInvoiceRequestCommand(
            "inv-req-2", order.Id, shipment.Id, CurrencyId, [new InvoiceRequestLineInput(lineId, productId, 6m, 100m)]);

        var act = () => handler.Handle(command, CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "INVOICE_REQUEST_QUANTITY_EXCEEDS_SHIPPED");
    }

    [Fact]
    public async Task Handle_Should_Throw_When_PriorRequestsCombinedWithNewOneExceedShipped()
    {
        var order = CreateOrderWithLine(out var lineId, quantity: 10m);
        var productId = order.Lines.Single().ProductId;
        var shipment = CreateShippedShipment(order.Id, lineId, productId, quantity: 10m);

        var priorRequest = InvoiceRequestAggregate.Create(TenantId, CompanyId, "inv-req-prior", order.Id, shipment.Id, CustomerId, CurrencyId, ActorId);
        priorRequest.AddLine(lineId, productId, 8m, 100m, ActorId);

        var (invoiceRequests, salesOrders, shipments, currency, unitOfWork, currentUser) = BuildMocks();
        invoiceRequests.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync([priorRequest]);
        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        shipments.Setup(r => r.GetByIdAsync(shipment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(shipment);
        shipments.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync([shipment]);

        var handler = new CreateInvoiceRequestCommandHandler(
            invoiceRequests.Object, salesOrders.Object, shipments.Object, currency.Object, unitOfWork.Object, currentUser.Object);

        var command = new CreateInvoiceRequestCommand(
            "inv-req-3", order.Id, shipment.Id, CurrencyId, [new InvoiceRequestLineInput(lineId, productId, 3m, 100m)]);

        var act = () => handler.Handle(command, CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "INVOICE_REQUEST_QUANTITY_EXCEEDS_SHIPPED");
    }

    [Fact]
    public async Task Handle_Should_Throw_When_ShipmentNotShippedOrDelivered()
    {
        var order = CreateOrderWithLine(out var lineId, quantity: 10m);
        var productId = order.Lines.Single().ProductId;
        var shipment = ShipmentAggregate.Create(TenantId, CompanyId, "SHP-DRAFT", order.Id, WarehouseId, null, ActorId);
        shipment.AddLine(lineId, productId, 10m, ActorId);

        var (invoiceRequests, salesOrders, shipments, currency, unitOfWork, currentUser) = BuildMocks();
        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        shipments.Setup(r => r.GetByIdAsync(shipment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(shipment);

        var handler = new CreateInvoiceRequestCommandHandler(
            invoiceRequests.Object, salesOrders.Object, shipments.Object, currency.Object, unitOfWork.Object, currentUser.Object);

        var command = new CreateInvoiceRequestCommand(
            "inv-req-4", order.Id, shipment.Id, CurrencyId, [new InvoiceRequestLineInput(lineId, productId, 10m, 100m)]);

        var act = () => handler.Handle(command, CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "INVOICE_REQUEST_SHIPMENT_NOT_FULFILLED");
    }
}

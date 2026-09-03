using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.BuildingBlocks.Application.Inventory;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;
using ShipmentStatus = global::ERP.Modules.Sales.Domain.Shipments.ShipmentStatus;

namespace ERP.Modules.Sales.Application.Shipments.Commands.ShipOrder;

/// <summary>
/// "Ship Order" - assigns Carrier Information/Tracking Information/Shipping Cost and transitions
/// ReadyToShip -> Shipped. This is the single point that triggers Inventory's stock issuance
/// ("Shipment shall decrease On-Hand Quantity. Shipment shall consume Reserved Quantity.") via the
/// shared `InventoryStockIssueRequested` notification - Sales never touches Inventory's own
/// repository/DbContext. `ReleaseRemainingReservation` is computed here (not in Inventory, which has
/// no notion of "how much of this Sales Order is left to ship") by comparing what has now shipped,
/// across every Shipment for this order, against what was actually ordered per line - "Shipment shall
/// automatically release remaining reservation when shipment is completed".
/// </summary>
public sealed record ShipOrderCommand(
    Guid ShipmentId, string CarrierName, string? CarrierService, string TrackingNumber, decimal? ShippingCost,
    DateOnly ShipDate, DateOnly? EstimatedDeliveryDate) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Shipment";
    public string Action => "Ship";
    public string? EntityId => ShipmentId.ToString();
}

public sealed class ShipOrderCommandValidator : AbstractValidator<ShipOrderCommand>
{
    public ShipOrderCommandValidator()
    {
        RuleFor(x => x.ShipmentId).NotEmpty();
        RuleFor(x => x.CarrierName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TrackingNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ShippingCost).GreaterThanOrEqualTo(0).When(x => x.ShippingCost.HasValue);
    }
}

public sealed class ShipOrderCommandHandler(
    ShipmentRepository shipmentRepository,
    SalesOrderRepository salesOrderRepository,
    IUnitOfWork unitOfWork,
    IPublisher publisher,
    ICurrentUserContext currentUser) : IRequestHandler<ShipOrderCommand>
{
    private const string ReservationSourceModule = "Sales.SalesOrder";

    public async Task Handle(ShipOrderCommand request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        shipment.Ship(
            request.CarrierName, request.CarrierService, request.TrackingNumber, request.ShippingCost,
            request.ShipDate, request.EstimatedDeliveryDate, currentUser.UserId);

        var salesOrder = await salesOrderRepository.GetByIdAsync(shipment.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", shipment.SalesOrderId);

        var otherShipments = await shipmentRepository.GetBySalesOrderIdAsync(shipment.SalesOrderId, cancellationToken);
        var shippedByOrderLine = otherShipments
            .Where(s => s.Status != ShipmentStatus.Cancelled)
            .SelectMany(s => s.Lines)
            .Concat(shipment.Lines)
            .GroupBy(l => l.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        var isFinalShipment = salesOrder.Lines.All(orderLine =>
            shippedByOrderLine.GetValueOrDefault(orderLine.Id) >= orderLine.Quantity);

        var issueLines = shipment.Lines
            .GroupBy(l => l.ProductId)
            .Select(g => new InventoryStockIssueLine(g.Key, g.Sum(l => l.Quantity)))
            .ToArray();

        shipmentRepository.Update(shipment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await publisher.Publish(
            new InventoryStockIssueRequested(ReservationSourceModule, salesOrder.Id.ToString(), issueLines, isFinalShipment),
            cancellationToken);
    }
}

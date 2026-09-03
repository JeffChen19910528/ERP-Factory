using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Sales.Domain.SalesOrders.Events;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrders.EventHandlers;

/// <summary>
/// Starts the reservation choreography documented in docs/knowledge/sales/sales-domain-knowledge.md
/// ("SalesOrderApproved -> InventoryReserveRequested -> InventoryReserved -> SalesOrderReadyForShipment")
/// now that the Inventory module exists. Publishes the shared InventoryReservationRequested contract
/// (owned by ERP.BuildingBlocks.Application, not Inventory.Domain) rather than calling Inventory
/// directly, so Sales never takes a compile-time dependency on another module - the same pattern
/// already used for ApprovalOutcomeAnnounced/Workflow. Re-fetches the order because the domain event
/// itself only carries (SalesOrderId, TotalAmount); the full order (TenantId, CompanyId, WarehouseId,
/// Lines) is needed to build the reservation request.
/// </summary>
public sealed class SalesOrderApprovedReservationHandler(
    SalesOrderRepository salesOrderRepository, IPublisher publisher)
    : INotificationHandler<DomainEventNotification<SalesOrderApproved>>
{
    private const string SourceModule = "Sales.SalesOrder";

    public async Task Handle(DomainEventNotification<SalesOrderApproved> notification, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(notification.DomainEvent.SalesOrderId, cancellationToken);
        if (order is null)
        {
            return;
        }

        var lines = order.Lines
            .Select(l => new InventoryReservationLineRequested(l.ProductId, l.Quantity, l.LineWarehouseId))
            .ToList();

        await publisher.Publish(
            new InventoryReservationRequested(
                order.TenantId, order.CompanyId, SourceModule, order.Id.ToString(), order.WarehouseId,
                Priority: 0, ExpiresAt: null, lines),
            cancellationToken);
    }
}

/// <summary>"Cancelled orders automatically release reservations" - releases whatever reservation was
/// created for this order, correlated by SourceModule/SourceEntityId (Inventory owns the lookup; Sales
/// does not need to know the InventoryReservation's own id). A no-op release request (no matching
/// reservation, e.g. the order was cancelled before ever being approved) is handled inside Inventory,
/// not here.</summary>
public sealed class SalesOrderCancelledReservationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<SalesOrderCancelled>>
{
    private const string SourceModule = "Sales.SalesOrder";

    public Task Handle(DomainEventNotification<SalesOrderCancelled> notification, CancellationToken cancellationToken) =>
        publisher.Publish(
            new InventoryReservationReleaseRequested(SourceModule, notification.DomainEvent.SalesOrderId.ToString(), "Sales Order cancelled."),
            cancellationToken);
}

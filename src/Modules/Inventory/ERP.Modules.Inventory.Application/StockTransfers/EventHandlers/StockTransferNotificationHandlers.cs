using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Inventory.Domain.StockTransfers.Events;
using MediatR;

namespace ERP.Modules.Inventory.Application.StockTransfers.EventHandlers;

/// <summary>
/// Notifies the request's own RequestedBy actor once Inventory Issue+Receipt transactions have actually
/// been posted (Completed) or the request has been cancelled. Mirrors
/// StockAdjustmentCompletedNotificationHandler/StockAdjustmentCancelledNotificationHandler exactly.
/// </summary>
public sealed class StockTransferCompletedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<StockTransferCompleted>>
{
    public Task Handle(DomainEventNotification<StockTransferCompleted> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.RequestedBy.ToString(),
                "Email",
                "Stock Transfer completed",
                $"Stock Transfer {domainEvent.StockTransferId} has been completed and its Inventory Issue/Receipt transactions posted."),
            cancellationToken);
    }
}

public sealed class StockTransferCancelledNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<StockTransferCancelled>>
{
    public Task Handle(DomainEventNotification<StockTransferCancelled> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.RequestedBy.ToString(),
                "Email",
                "Stock Transfer cancelled",
                $"Stock Transfer {domainEvent.StockTransferId} has been cancelled."),
            cancellationToken);
    }
}

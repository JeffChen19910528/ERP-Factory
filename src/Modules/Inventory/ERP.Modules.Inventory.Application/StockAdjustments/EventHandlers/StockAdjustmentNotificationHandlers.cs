using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Inventory.Domain.StockAdjustments.Events;
using MediatR;

namespace ERP.Modules.Inventory.Application.StockAdjustments.EventHandlers;

/// <summary>
/// Notifies the request's own RequestedBy actor once Inventory Adjustments have actually been posted
/// (Completed) or the request has been cancelled. Mirrors CycleCountPlanCompletedNotificationHandler/
/// CycleCountPlanCancelledNotificationHandler exactly - no external validation service lookup needed,
/// RequestedByName is already captured at Create time.
/// </summary>
public sealed class StockAdjustmentCompletedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<StockAdjustmentCompleted>>
{
    public Task Handle(DomainEventNotification<StockAdjustmentCompleted> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.RequestedBy.ToString(),
                "Email",
                "Stock Adjustment completed",
                $"Stock Adjustment {domainEvent.StockAdjustmentId} has been completed and its Inventory Adjustments posted."),
            cancellationToken);
    }
}

public sealed class StockAdjustmentCancelledNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<StockAdjustmentCancelled>>
{
    public Task Handle(DomainEventNotification<StockAdjustmentCancelled> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.RequestedBy.ToString(),
                "Email",
                "Stock Adjustment cancelled",
                $"Stock Adjustment {domainEvent.StockAdjustmentId} has been cancelled."),
            cancellationToken);
    }
}

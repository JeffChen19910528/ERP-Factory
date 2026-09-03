using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Inventory.Domain.CycleCounts.Events;
using MediatR;

namespace ERP.Modules.Inventory.Application.CycleCounts.EventHandlers;

/// <summary>
/// Notifies the Plan's own PlannedBy actor once Inventory Adjustments have actually been posted
/// (Completed). Unlike Purchase Return's own notification handler, no external validation service lookup is
/// needed - PlannedByName is already captured on the Plan at Create time.
/// </summary>
public sealed class CycleCountPlanCompletedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<CycleCountPlanCompleted>>
{
    public Task Handle(DomainEventNotification<CycleCountPlanCompleted> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.PlannedBy.ToString(),
                "Email",
                "Cycle Count completed",
                $"Cycle Count Plan {domainEvent.CycleCountPlanId} has been completed and its Inventory Adjustments posted."),
            cancellationToken);
    }
}

public sealed class CycleCountPlanCancelledNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<CycleCountPlanCancelled>>
{
    public Task Handle(DomainEventNotification<CycleCountPlanCancelled> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.PlannedBy.ToString(),
                "Email",
                "Cycle Count cancelled",
                $"Cycle Count Plan {domainEvent.CycleCountPlanId} has been cancelled."),
            cancellationToken);
    }
}

using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Purchase.Domain.PurchaseRequests.Events;
using MediatR;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.EventHandlers;

/// <summary>
/// Notifies the original requester once the Workflow module's decision has been applied
/// (PurchaseRequestWorkflowOutcomeHandler). Notifying an approver on Submit is a documented gap - no
/// approver-identity/contact resolution exists yet (Organization's Department.ManagerId is itself an
/// unvalidated Guid with no contact info attached); see the module README's "Notification integration"
/// section.
/// </summary>
public sealed class PurchaseRequestApprovedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<PurchaseRequestApproved>>
{
    public Task Handle(DomainEventNotification<PurchaseRequestApproved> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.RequestedByName,
                "Email",
                "Purchase Request approved",
                $"Your Purchase Request {domainEvent.PurchaseRequestId} has been approved."),
            cancellationToken);
    }
}

public sealed class PurchaseRequestRejectedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<PurchaseRequestRejected>>
{
    public Task Handle(DomainEventNotification<PurchaseRequestRejected> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.RequestedByName,
                "Email",
                "Purchase Request rejected",
                $"Your Purchase Request {domainEvent.PurchaseRequestId} was rejected: {domainEvent.Reason}"),
            cancellationToken);
    }
}

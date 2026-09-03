using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Purchase.Domain.PurchaseOrders.Events;
using MediatR;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.EventHandlers;

/// <summary>
/// Notifies the Buyer once the Workflow module's decision has been applied
/// (PurchaseOrderWorkflowOutcomeHandler) - mirrors PurchaseRequestApprovedNotificationHandler/
/// RejectedNotificationHandler exactly, addressed by BuyerName captured on the aggregate at Create rather
/// than a second HTTP round-trip. No Supplier-facing acknowledgement channel exists this pass (BA spec's
/// "Constraints" section) - an Approved Purchase Order is not itself sent to the Supplier by this feature.
/// </summary>
public sealed class PurchaseOrderApprovedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<PurchaseOrderApproved>>
{
    public Task Handle(DomainEventNotification<PurchaseOrderApproved> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.BuyerName,
                "Email",
                "Purchase Order approved",
                $"Purchase Order {domainEvent.PurchaseOrderId} has been approved."),
            cancellationToken);
    }
}

public sealed class PurchaseOrderRejectedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<PurchaseOrderRejected>>
{
    public Task Handle(DomainEventNotification<PurchaseOrderRejected> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.BuyerName,
                "Email",
                "Purchase Order rejected",
                $"Purchase Order {domainEvent.PurchaseOrderId} was rejected: {domainEvent.Reason}"),
            cancellationToken);
    }
}

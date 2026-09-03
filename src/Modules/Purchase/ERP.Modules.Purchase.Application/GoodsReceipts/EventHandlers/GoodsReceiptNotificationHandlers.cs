using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Purchase.Domain.GoodsReceipts.Events;
using MediatR;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.EventHandlers;

/// <summary>
/// Notifies the Receiver once the Workflow module's decision has been applied
/// (GoodsReceiptWorkflowOutcomeHandler) - mirrors PurchaseOrderApprovedNotificationHandler/
/// RejectedNotificationHandler exactly, addressed by ReceiverName captured on the aggregate at Create.
/// </summary>
public sealed class GoodsReceiptReceivedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<GoodsReceiptReceived>>
{
    public Task Handle(DomainEventNotification<GoodsReceiptReceived> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.ReceiverName,
                "Email",
                "Goods Receipt received",
                $"Goods Receipt {domainEvent.GoodsReceiptId} has been received and posted to Inventory."),
            cancellationToken);
    }
}

public sealed class GoodsReceiptCancelledNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<GoodsReceiptCancelled>>
{
    public Task Handle(DomainEventNotification<GoodsReceiptCancelled> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.ReceiverName,
                "Email",
                "Goods Receipt cancelled",
                $"Goods Receipt {domainEvent.GoodsReceiptId} was cancelled."),
            cancellationToken);
    }
}

using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Domain.Rfqs.Events;
using MediatR;

namespace ERP.Modules.Purchase.Application.Rfqs.EventHandlers;

/// <summary>
/// Notifies each invited Supplier once the RFQ is Sent (BA spec's "Supplier Invitation"/"RFQ Status
/// Lifecycle" sections). Same shape as PurchaseRequestApprovedNotificationHandler - one NotificationRequested
/// per recipient. Supplier contact resolution beyond a display Name is a documented gap, identical in spirit
/// to Purchase Request's own "no approver contact resolution" gap - no supplier-facing portal/response
/// channel exists yet.
/// </summary>
public sealed class RfqSentNotificationHandler(IPublisher publisher, ISupplierValidationService supplierValidationService)
    : INotificationHandler<DomainEventNotification<RfqSent>>
{
    public async Task Handle(DomainEventNotification<RfqSent> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        foreach (var supplierId in domainEvent.SupplierIds)
        {
            var supplier = await supplierValidationService.GetAsync(supplierId, cancellationToken);
            var recipient = supplier.Name ?? supplierId.ToString();

            await publisher.Publish(
                new NotificationRequested(
                    domainEvent.TenantId,
                    recipient,
                    "Email",
                    "Request for Quotation",
                    $"You have been invited to respond to RFQ {domainEvent.Code}."),
                cancellationToken);
        }
    }
}

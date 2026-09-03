using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Domain.PurchaseReturns.Events;
using MediatR;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.EventHandlers;

/// <summary>
/// Notifies the Supplier once a Purchase Return has actually been executed (Returned), addressed by Name
/// resolved via the existing ISupplierValidationService (already registered for RFQ's own Send
/// notification - reused unchanged here, no new Notification capability invented). Mirrors
/// SupplierQuotationAcceptedNotificationHandler's exact shape.
/// </summary>
public sealed class PurchaseReturnReturnedNotificationHandler(IPublisher publisher, ISupplierValidationService supplierValidationService)
    : INotificationHandler<DomainEventNotification<PurchaseReturnReturned>>
{
    public async Task Handle(DomainEventNotification<PurchaseReturnReturned> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        var supplier = await supplierValidationService.GetAsync(domainEvent.SupplierId, cancellationToken);
        var recipient = supplier.Name ?? domainEvent.SupplierId.ToString();

        await publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                recipient,
                "Email",
                "Purchase Return completed",
                $"Purchase Return {domainEvent.PurchaseReturnId} has been returned to you."),
            cancellationToken);
    }
}

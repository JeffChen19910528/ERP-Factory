using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Domain.SupplierQuotations.Events;
using MediatR;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.EventHandlers;

/// <summary>
/// Notifies the Supplier once their quotation has been Accepted/Rejected, addressed by Name resolved via
/// ISupplierValidationService (already registered for RFQ's own Send notification - reused unchanged here,
/// no new Notification capability invented). Same shape as RfqSentNotificationHandler.
/// </summary>
public sealed class SupplierQuotationAcceptedNotificationHandler(IPublisher publisher, ISupplierValidationService supplierValidationService)
    : INotificationHandler<DomainEventNotification<SupplierQuotationAccepted>>
{
    public async Task Handle(DomainEventNotification<SupplierQuotationAccepted> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        var supplier = await supplierValidationService.GetAsync(domainEvent.SupplierId, cancellationToken);
        var recipient = supplier.Name ?? domainEvent.SupplierId.ToString();

        await publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                recipient,
                "Email",
                "Supplier Quotation accepted",
                $"Your Supplier Quotation {domainEvent.SupplierQuotationId} has been accepted."),
            cancellationToken);
    }
}

public sealed class SupplierQuotationRejectedNotificationHandler(IPublisher publisher, ISupplierValidationService supplierValidationService)
    : INotificationHandler<DomainEventNotification<SupplierQuotationRejected>>
{
    public async Task Handle(DomainEventNotification<SupplierQuotationRejected> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        var supplier = await supplierValidationService.GetAsync(domainEvent.SupplierId, cancellationToken);
        var recipient = supplier.Name ?? domainEvent.SupplierId.ToString();

        await publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                recipient,
                "Email",
                "Supplier Quotation rejected",
                $"Your Supplier Quotation {domainEvent.SupplierQuotationId} was rejected: {domainEvent.Reason}"),
            cancellationToken);
    }
}

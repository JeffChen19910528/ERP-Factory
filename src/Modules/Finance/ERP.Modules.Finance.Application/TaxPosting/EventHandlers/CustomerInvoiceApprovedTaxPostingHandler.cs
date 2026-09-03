using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.Finance.Application.TaxPosting.Commands.PostTaxPosting;
using MediatR;
using CustomerInvoiceApproved = global::ERP.Modules.Finance.Domain.AccountsReceivable.Events.CustomerInvoiceApproved;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingSourceTypes = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingSourceTypes;

namespace ERP.Modules.Finance.Application.TaxPosting.EventHandlers;

/// <summary>Output Tax integration: the structural mirror image of SupplierInvoiceApprovedTaxPostingHandler -
/// once a Customer Invoice is Approved, every Line carrying a Tax Profile reclassifies the tax portion of its
/// own Revenue Amount into the configured Output Tax (payable) Account.</summary>
public sealed class CustomerInvoiceApprovedTaxPostingHandler(ICustomerInvoiceRepository invoiceRepository, ISender sender)
    : INotificationHandler<DomainEventNotification<CustomerInvoiceApproved>>
{
    public async Task Handle(DomainEventNotification<CustomerInvoiceApproved> notification, CancellationToken cancellationToken)
    {
        var invoice = await invoiceRepository.GetByIdAsync(notification.DomainEvent.CustomerInvoiceId, cancellationToken);
        if (invoice is null)
        {
            return;
        }

        foreach (var line in invoice.Lines.Where(l => l.TaxProfileId is not null))
        {
            await sender.Send(
                new PostTaxPostingCommand(
                    TaxDirection.Output, TaxPostingSourceTypes.CustomerInvoice, line.Id, line.TaxProfileId, line.Amount, line.AccountId,
                    CurrencyId: null, invoice.FiscalPeriodId, invoice.InvoiceDate,
                    $"Output Tax - Customer Invoice {invoice.InvoiceNumber}"),
                cancellationToken);
        }
    }
}

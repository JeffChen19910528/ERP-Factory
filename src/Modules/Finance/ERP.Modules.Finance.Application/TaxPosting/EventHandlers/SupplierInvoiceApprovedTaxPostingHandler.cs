using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.Finance.Application.TaxPosting.Commands.PostTaxPosting;
using MediatR;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using SupplierInvoiceApproved = global::ERP.Modules.Finance.Domain.AccountsPayable.Events.SupplierInvoiceApproved;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingSourceTypes = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingSourceTypes;

namespace ERP.Modules.Finance.Application.TaxPosting.EventHandlers;

/// <summary>
/// Input Tax integration: once a Supplier Invoice is Approved, every one of its own Lines that carries a Tax
/// Profile becomes a separate Tax Posting - reclassifying the tax portion of that Line's own (tax-inclusive)
/// Amount out of its Expense/Asset Account into the configured Input Tax (receivable) Account. A Line with no
/// Tax Profile is untouched (the pre-existing behavior before this feature). SourceReferenceId is the Line's
/// own Id, not the Invoice's, so multiple taxed Lines on one Invoice each get their own independent, idempotent
/// posting (docs/specifications/usecases/finance/TaxPosting.md).
/// </summary>
public sealed class SupplierInvoiceApprovedTaxPostingHandler(ISupplierInvoiceRepository invoiceRepository, ISender sender)
    : INotificationHandler<DomainEventNotification<SupplierInvoiceApproved>>
{
    public async Task Handle(DomainEventNotification<SupplierInvoiceApproved> notification, CancellationToken cancellationToken)
    {
        var invoice = await invoiceRepository.GetByIdAsync(notification.DomainEvent.SupplierInvoiceId, cancellationToken);
        if (invoice is null)
        {
            return;
        }

        foreach (var line in invoice.Lines.Where(l => l.TaxProfileId is not null))
        {
            await sender.Send(
                new PostTaxPostingCommand(
                    TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, line.Id, line.TaxProfileId, line.Amount, line.AccountId,
                    CurrencyId: null, invoice.FiscalPeriodId, invoice.InvoiceDate,
                    $"Input Tax - Supplier Invoice {invoice.InvoiceNumber}"),
                cancellationToken);
        }
    }
}

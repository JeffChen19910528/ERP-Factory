using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.SharedKernel.Domain;
using MediatR;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsPayable.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Supplier Invoices - mirrors
/// VoucherWorkflowOutcomeHandler exactly. This is the only place SupplierInvoice.Approve()/Reject() are
/// called from - there is no public Approve/Reject API endpoint (docs/specifications/usecases/finance/
/// AccountsPayable.md, Business Rule 5).
/// </summary>
public sealed class SupplierInvoiceWorkflowOutcomeHandler(
    ISupplierInvoiceRepository invoiceRepository, AccountsPayablePostingService postingService, IUnitOfWork unitOfWork)
    : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.SupplierInvoice";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var invoice = await invoiceRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (invoice is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            var lines = invoice.Lines.Select(l => (l.AccountId, l.Amount));
            var voucherLines = AccountsPayablePostingService.BuildDebitShapedLines(lines, invoice.PayableAccountId, invoice.TotalAmount);

            var voucherId = await postingService.PostAsync(
                $"AP-{invoice.InvoiceNumber}", invoice.InvoiceDate, invoice.FiscalPeriodId, invoice.Description, voucherLines, SystemActorId,
                cancellationToken);

            invoice.Approve(voucherId, SystemActorId);
        }
        else
        {
            invoice.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        invoiceRepository.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

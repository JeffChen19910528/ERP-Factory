using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.SharedKernel.Domain;
using MediatR;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Customer Invoices - mirrors
/// SupplierInvoiceWorkflowOutcomeHandler exactly. This is the only place CustomerInvoice.Approve()/Reject()
/// are called from - there is no public Approve/Reject API endpoint (docs/specifications/usecases/finance/
/// AccountsReceivable.md, Business Rule 5).
/// </summary>
public sealed class CustomerInvoiceWorkflowOutcomeHandler(
    ICustomerInvoiceRepository invoiceRepository, AccountsReceivablePostingService postingService, IUnitOfWork unitOfWork)
    : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.CustomerInvoice";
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
            var voucherLines = AccountsReceivablePostingService.BuildDebitShapedLines(invoice.ReceivableAccountId, invoice.TotalAmount, lines);

            var voucherId = await postingService.PostAsync(
                $"AR-{invoice.InvoiceNumber}", invoice.InvoiceDate, invoice.FiscalPeriodId, invoice.Description, voucherLines, SystemActorId,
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

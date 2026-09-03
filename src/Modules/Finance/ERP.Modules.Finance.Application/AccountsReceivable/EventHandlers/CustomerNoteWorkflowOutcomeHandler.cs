using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.SharedKernel.Domain;
using MediatR;
using CustomerNoteType = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteType;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using ICustomerNoteRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Customer Notes - mirrors
/// CustomerInvoiceWorkflowOutcomeHandler exactly. Credit Note and Debit Note post structurally-mirrored
/// Voucher shapes (docs/specifications/usecases/finance/AccountsReceivable.md, Business Rule 8), using the
/// referenced Customer Invoice's own ReceivableAccountId.
/// </summary>
public sealed class CustomerNoteWorkflowOutcomeHandler(
    ICustomerNoteRepository noteRepository, ICustomerInvoiceRepository invoiceRepository, AccountsReceivablePostingService postingService,
    IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.CustomerNote";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var note = await noteRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (note is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            var invoice = await invoiceRepository.GetByIdAsync(note.CustomerInvoiceId, cancellationToken);
            if (invoice is null)
            {
                return;
            }

            var lines = note.Lines.Select(l => (l.AccountId, l.Amount));
            var voucherLines = note.NoteType == CustomerNoteType.Credit
                ? AccountsReceivablePostingService.BuildCreditShapedLines(invoice.ReceivableAccountId, note.TotalAmount, lines)
                : AccountsReceivablePostingService.BuildDebitShapedLines(invoice.ReceivableAccountId, note.TotalAmount, lines);

            var voucherId = await postingService.PostAsync(
                $"CN-{note.NoteNumber}", note.PostingDate, note.FiscalPeriodId, note.Description, voucherLines, SystemActorId, cancellationToken);

            note.Approve(voucherId, SystemActorId);
        }
        else
        {
            note.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        noteRepository.Update(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

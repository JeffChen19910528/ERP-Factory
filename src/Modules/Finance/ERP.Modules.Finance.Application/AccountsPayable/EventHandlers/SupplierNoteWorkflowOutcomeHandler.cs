using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.SharedKernel.Domain;
using MediatR;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using SupplierNoteType = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteType;

namespace ERP.Modules.Finance.Application.AccountsPayable.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Supplier Notes - mirrors
/// SupplierInvoiceWorkflowOutcomeHandler exactly. Credit Note and Debit Note post structurally-mirrored
/// Voucher shapes (docs/specifications/usecases/finance/AccountsPayable.md, Business Rule 8), using the
/// referenced Supplier Invoice's own PayableAccountId.
/// </summary>
public sealed class SupplierNoteWorkflowOutcomeHandler(
    ISupplierNoteRepository noteRepository, ISupplierInvoiceRepository invoiceRepository, AccountsPayablePostingService postingService,
    IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.SupplierNote";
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

            var invoice = await invoiceRepository.GetByIdAsync(note.SupplierInvoiceId, cancellationToken);
            if (invoice is null)
            {
                return;
            }

            var lines = note.Lines.Select(l => (l.AccountId, l.Amount));
            var voucherLines = note.NoteType == SupplierNoteType.Credit
                ? AccountsPayablePostingService.BuildCreditShapedLines(lines, invoice.PayableAccountId, note.TotalAmount)
                : AccountsPayablePostingService.BuildDebitShapedLines(lines, invoice.PayableAccountId, note.TotalAmount);

            var voucherId = await postingService.PostAsync(
                $"SN-{note.NoteNumber}", note.PostingDate, note.FiscalPeriodId, note.Description, voucherLines, SystemActorId, cancellationToken);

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

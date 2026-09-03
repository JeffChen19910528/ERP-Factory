using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using SupplierNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNote;

namespace ERP.Modules.Finance.Application.AccountsPayable.Mapping;

public static class SupplierNoteMapping
{
    public static SupplierNoteDto ToDto(this SupplierNoteAggregate note) =>
        new(
            note.Id, note.NoteNumber, note.NoteType.ToString(), note.SupplierInvoiceId, note.FiscalPeriodId, note.PostingDate,
            note.Description, note.Status.ToString(), note.WorkflowInstanceId, note.VoucherId, note.TotalAmount, note.RejectionReason,
            note.Lines.Select(l => new SupplierNoteLineDto(l.Id, l.AccountId, l.Amount, l.Description)).ToList());
}

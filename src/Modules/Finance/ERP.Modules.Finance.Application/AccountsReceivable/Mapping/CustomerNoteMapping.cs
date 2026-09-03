using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using CustomerNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNote;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Mapping;

public static class CustomerNoteMapping
{
    public static CustomerNoteDto ToDto(this CustomerNoteAggregate note) =>
        new(
            note.Id, note.NoteNumber, note.NoteType.ToString(), note.CustomerInvoiceId, note.FiscalPeriodId, note.PostingDate,
            note.Description, note.Status.ToString(), note.WorkflowInstanceId, note.VoucherId, note.TotalAmount, note.RejectionReason,
            note.Lines.Select(l => new CustomerNoteLineDto(l.Id, l.AccountId, l.Amount, l.Description)).ToList());
}

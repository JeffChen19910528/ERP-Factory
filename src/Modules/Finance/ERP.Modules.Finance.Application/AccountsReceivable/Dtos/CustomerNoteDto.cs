namespace ERP.Modules.Finance.Application.AccountsReceivable.Dtos;

public sealed record CustomerNoteLineDto(Guid Id, Guid AccountId, decimal Amount, string? Description);

public sealed record CustomerNoteDto(
    Guid Id, string NoteNumber, string NoteType, Guid CustomerInvoiceId, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    string Status, Guid? WorkflowInstanceId, Guid? VoucherId, decimal TotalAmount, string? RejectionReason,
    IReadOnlyList<CustomerNoteLineDto> Lines);

public sealed record CustomerNoteLineRequest(Guid AccountId, decimal Amount, string? Description);

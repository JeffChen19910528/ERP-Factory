namespace ERP.Modules.Finance.Application.AccountsPayable.Dtos;

public sealed record SupplierNoteLineDto(Guid Id, Guid AccountId, decimal Amount, string? Description);

public sealed record SupplierNoteDto(
    Guid Id, string NoteNumber, string NoteType, Guid SupplierInvoiceId, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    string Status, Guid? WorkflowInstanceId, Guid? VoucherId, decimal TotalAmount, string? RejectionReason,
    IReadOnlyList<SupplierNoteLineDto> Lines);

public sealed record SupplierNoteLineRequest(Guid AccountId, decimal Amount, string? Description);

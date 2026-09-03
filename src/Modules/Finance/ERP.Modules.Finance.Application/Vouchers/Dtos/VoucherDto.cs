namespace ERP.Modules.Finance.Application.Vouchers.Dtos;

public sealed record VoucherLineDto(Guid Id, Guid AccountId, decimal DebitAmount, decimal CreditAmount, Guid? CurrencyId, string? Description);

public sealed record VoucherDto(
    Guid Id, string VoucherNumber, string VoucherType, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    string? SourceReferenceType, Guid? SourceReferenceId, string Status, Guid? WorkflowInstanceId, Guid? JournalEntryId,
    string? RejectionReason, decimal TotalDebit, decimal TotalCredit, IReadOnlyList<VoucherLineDto> Lines);

public sealed record VoucherLineRequest(Guid AccountId, decimal DebitAmount, decimal CreditAmount, Guid? CurrencyId, string? Description);

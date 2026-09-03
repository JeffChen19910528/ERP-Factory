namespace ERP.Modules.Finance.Application.JournalEntries.Dtos;

public sealed record JournalEntryLineDto(Guid Id, Guid AccountId, decimal DebitAmount, decimal CreditAmount, Guid? CurrencyId, string? Description);

public sealed record JournalEntryDto(
    Guid Id, Guid FiscalPeriodId, DateOnly PostingDate, string Description, string? SourceReferenceType, Guid? SourceReferenceId,
    string Status, string JournalType, decimal TotalDebit, decimal TotalCredit, IReadOnlyList<JournalEntryLineDto> Lines);

public sealed record JournalEntryLineRequest(Guid AccountId, decimal DebitAmount, decimal CreditAmount, Guid? CurrencyId, string? Description);

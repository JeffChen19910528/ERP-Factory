namespace ERP.Modules.Finance.Application.JournalEntries.Dtos;

public sealed record JournalRegisterRowDto(
    Guid Id, Guid FiscalPeriodId, DateOnly PostingDate, string Description, string JournalType, string Status,
    decimal TotalDebit, decimal TotalCredit);

/// <summary>TotalDebit/TotalCredit/Count are summed across every matching entry, not just one page - the
/// capability SearchJournalEntries does not provide (docs/specifications/usecases/finance/Journal.md,
/// Business Rule 4).</summary>
public sealed record JournalRegisterDto(IReadOnlyList<JournalRegisterRowDto> Rows, decimal TotalDebit, decimal TotalCredit, int Count);

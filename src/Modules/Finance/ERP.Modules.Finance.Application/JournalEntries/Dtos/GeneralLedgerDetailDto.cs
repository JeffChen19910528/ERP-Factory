namespace ERP.Modules.Finance.Application.JournalEntries.Dtos;

/// <summary>One posted Journal Entry Line referencing the report's own Account, in posting-date order, with
/// a running balance computed the same normal-balance direction LedgerBalance.ApplyPosting uses (Business
/// Rule, docs/specifications/usecases/finance/FinancialReports.md's GetGeneralLedgerDetailQuery). The first
/// row of a result with no matching Lines (Edge Cases) carries JournalEntryId = null and Description =
/// "Opening Balance" - a synthetic row, never an empty result.</summary>
public sealed record GeneralLedgerDetailRowDto(
    Guid? JournalEntryId, DateOnly? PostingDate, string? JournalType, string Description, decimal DebitAmount, decimal CreditAmount,
    decimal RunningBalance);

/// <summary>One Account's own transaction-level detail for one Fiscal Period - the report neither Trial
/// Balance (Account-level totals only) nor Journal Register (all Accounts on one entry, not one Account
/// across many) provides. ClosingBalance is the final row's own RunningBalance, asserted equal to this
/// Account's real LedgerBalance.ClosingBalance for the Period by a dedicated test.</summary>
public sealed record GeneralLedgerDetailDto(
    Guid AccountId, string AccountCode, string AccountName, Guid FiscalPeriodId, decimal OpeningBalance,
    IReadOnlyList<GeneralLedgerDetailRowDto> Rows, decimal ClosingBalance);

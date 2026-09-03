namespace ERP.Modules.Finance.Domain.FiscalYears;

/// <summary>Open (default at Create) -> PendingClose -> Closed (docs/specifications/usecases/finance/
/// GeneralLedger.md; the terminal Closed value and its Reopen path were added by the Financial Closing sprint,
/// docs/specifications/usecases/finance/FinancialClosing.md). PendingClose was "terminal this sprint" only for
/// General Ledger's own sprint - Financial Closing's own YearEndClosing aggregate is what actually reaches
/// Closed (FiscalYear.CompleteYearEndClosing) and can return a Closed Year back to Open
/// (FiscalYear.ReopenYear), never rolling ClosingBalance forward or reopening any of the Year's own Periods
/// (Financial Closing, Business Rule 7).</summary>
public enum FiscalYearStatus
{
    Open = 0,
    PendingClose = 1,
    Closed = 2
}

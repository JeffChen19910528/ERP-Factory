namespace ERP.Modules.Finance.Application.LedgerBalances.Dtos;

public sealed record LedgerBalanceDto(
    Guid Id, Guid AccountId, Guid FiscalPeriodId, decimal OpeningBalance, decimal PeriodDebitTotal, decimal PeriodCreditTotal,
    decimal ClosingBalance);

public sealed record TrialBalanceRowDto(
    Guid AccountId, string AccountCode, string AccountName, string AccountGroup, decimal PeriodDebitTotal, decimal PeriodCreditTotal,
    decimal ClosingBalance);

public sealed record TrialBalanceDto(Guid FiscalPeriodId, IReadOnlyList<TrialBalanceRowDto> Rows, decimal TotalDebit, decimal TotalCredit);

/// <summary>One Account's own summed ClosingBalance within the Revenue or Expense AccountGroup, for the
/// Income Statement Summary read (Financial Dashboard sprint) - mirrors TrialBalanceRowDto's own shape,
/// scoped to the two P&amp;L AccountGroups only.</summary>
public sealed record IncomeStatementLineDto(Guid AccountId, string AccountCode, string AccountName, string AccountGroup, decimal Amount);

/// <summary>Company-scoped Revenue/Expense roll-up for one Fiscal Period, computed the same way
/// GetTrialBalanceQuery computes its own Debit/Credit totals - joining every LedgerBalance row for the
/// Period to its owning Account and summing ClosingBalance by AccountGroup (Revenue, Expense). Never
/// recalculates General Ledger posting logic; this is a read over the already-posted LedgerBalance
/// projection only.</summary>
public sealed record IncomeStatementSummaryDto(
    Guid FiscalPeriodId, IReadOnlyList<IncomeStatementLineDto> RevenueLines, IReadOnlyList<IncomeStatementLineDto> ExpenseLines,
    decimal TotalRevenue, decimal TotalExpense, decimal NetProfit);

/// <summary>One Account's own ClosingBalance as of a Fiscal Period, for the Balance Sheet read (Financial
/// Reports sprint) - "as of" means the most recent existing LedgerBalance row for the Account at or before
/// the target Period (docs/specifications/usecases/finance/FinancialReports.md's GetBalanceSheetQuery),
/// carried forward even when the Account had no activity in the target Period itself.</summary>
public sealed record BalanceSheetLineDto(Guid AccountId, string AccountCode, string AccountName, string AccountGroup, decimal ClosingBalance);

/// <summary>Company-scoped snapshot as of one Fiscal Period: every Asset/Liability/Equity Account's own
/// as-of ClosingBalance, grouped under its own AccountGroup. TotalAssets must equal
/// TotalLiabilities + TotalEquity (footer assertion, mirrors GetTrialBalanceQuery's own Debit==Credit
/// footer).</summary>
public sealed record BalanceSheetDto(
    Guid FiscalPeriodId, IReadOnlyList<BalanceSheetLineDto> AssetLines, IReadOnlyList<BalanceSheetLineDto> LiabilityLines,
    IReadOnlyList<BalanceSheetLineDto> EquityLines, decimal TotalAssets, decimal TotalLiabilities, decimal TotalEquity);

/// <summary>One Account's own period-over-period ClosingBalance movement, classified into a Cash Flow
/// Statement section by its own (immutable) AccountCategory - a fixed mapping, never an invented rule engine
/// (docs/specifications/usecases/finance/FinancialReports.md's GetCashFlowStatementQuery).</summary>
public sealed record CashFlowLineDto(
    Guid AccountId, string AccountCode, string AccountName, string AccountCategory, decimal PriorClosingBalance,
    decimal CurrentClosingBalance, decimal CashEffect);

/// <summary>Indirect-Method Cash Flow Statement for one Fiscal Period: starts from NetIncome (reused
/// unchanged from GetIncomeStatementSummaryQuery), adjusts for classified Operating/Investing/Financing
/// movements, and reconciles the computed NetChangeInCash against every Cash/Bank Account's own actual
/// ClosingBalance movement for the Period (IsReconciled = false surfaces a discrepancy rather than silently
/// presenting an unreconciled statement as correct - Risk section).</summary>
public sealed record CashFlowStatementDto(
    Guid FiscalPeriodId, decimal NetIncome, IReadOnlyList<CashFlowLineDto> OperatingLines,
    IReadOnlyList<CashFlowLineDto> InvestingLines, IReadOnlyList<CashFlowLineDto> FinancingLines, decimal TotalOperating,
    decimal TotalInvesting, decimal TotalFinancing, decimal NetChangeInCash, decimal ActualCashChange, bool IsReconciled);

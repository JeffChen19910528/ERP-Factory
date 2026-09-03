namespace ERP.Modules.Finance.Application.Dashboard.Providers.Internal;

/// <summary>
/// Permission code string constants the Financial Dashboard sprint's own eleven IReportDataProvider
/// implementations re-check before dispatching a query via ISender (see each provider's own doc comment
/// for why: Finance query handlers enforce permissions ONLY at the API controller
/// [Authorize(Policy = FinancePermissions.X)] level, never inside the handler itself, and a provider calling
/// a handler directly through ISender bypasses that controller entirely).
///
/// Deviation from the task spec: the spec asked these checks to reference
/// ERP.Modules.Finance.Api.Authorization.FinancePermissions directly. That type lives in
/// ERP.Modules.Finance.Api, which itself references ERP.Modules.Finance.Application (Api -> Application is
/// this repo's own Clean Architecture dependency direction, see CLAUDE.md "Dependencies must only flow
/// inward") - Application referencing Api back would be a circular/inward-violating project reference, so it
/// cannot compile. Every value below is copied verbatim from FinancePermissions and MUST be kept in sync with
/// it by hand (there is no other Finance permission-constant surface reachable from the Application layer
/// today, in any module in this repository - every module's own "Permissions" class lives only in its Api
/// project). The Permission module's own catalog is the true source of truth for the string values
/// themselves; this class only avoids retyping the literals at each provider's own call site.
/// </summary>
internal static class FinancePermissionCodes
{
    public const string FinanceCashAccountRead = "Finance.CashAccount.Read";
    public const string FinanceBankAccountRead = "Finance.BankAccount.Read";
    public const string FinanceAccountsReceivableRead = "Finance.AccountsReceivable.Read";
    public const string FinanceAccountsPayableRead = "Finance.AccountsPayable.Read";
    public const string FinanceLedgerBalanceRead = "Finance.LedgerBalance.Read";
    public const string FinanceBudgetRead = "Finance.Budget.Read";
    public const string FinanceFixedAssetRead = "Finance.FixedAsset.Read";
    public const string FinanceExchangeGainLossRead = "Finance.ExchangeGainLoss.Read";
    public const string FinanceTaxSettlementRead = "Finance.TaxSettlement.Read";
    public const string FinanceFiscalYearRead = "Finance.FiscalYear.Read";
    public const string FinanceVoucherRead = "Finance.Voucher.Read";
    public const string FinanceJournalEntryRead = "Finance.JournalEntry.Read";

    /// <summary>Gates the Finance Overview dashboard's own DashboardDefinition.RequiredPermission (Core
    /// Dashboard Framework concept - checked by GetDashboardDataQuery before any widget even runs). Each
    /// individual provider above separately re-checks its own underlying Finance read permission on top of
    /// this (defense in depth) - a user who can open the dashboard is not automatically assumed to be
    /// entitled to every one of its underlying data sources.</summary>
    public const string FinanceDashboardRead = "Finance.Dashboard.Read";
}

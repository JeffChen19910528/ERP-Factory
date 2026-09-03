namespace ERP.Modules.Finance.Domain.Closing;

/// <summary>A fixed, documented set - not an invented rule engine (docs/specifications/usecases/finance/
/// FinancialClosing.md, "Closing Checklist"). Each member maps to a check the Application layer's
/// ClosingReadinessService runs against an already-shipped Finance capability's own same-module repository.
/// ExchangeDifferencePosted/TaxPostingComplete/RequiredAdjustmentsPosted always resolve to NotApplicable this
/// sprint (those capabilities do not exist yet).</summary>
public enum ClosingChecklistItemType
{
    NoDraftJournalEntries = 0,
    NoDraftOrPendingVouchers = 1,
    NoPendingSupplierInvoices = 2,
    NoPendingCustomerInvoices = 3,
    CashPeriodClosingComplete = 4,
    BankPeriodClosingComplete = 5,
    NoPendingDepreciationRuns = 6,
    NoPendingFixedAssetTransactions = 7,
    ExchangeDifferencePosted = 8,
    TaxPostingComplete = 9,
    RequiredAdjustmentsPosted = 10
}

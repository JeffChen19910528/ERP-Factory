namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>Unmatched -> Matched (auto or manual) / Adjusted (via a Reconciliation Adjustment)
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 7).</summary>
public enum BankStatementLineMatchStatus
{
    Unmatched = 0,
    Matched = 1,
    Adjusted = 2
}

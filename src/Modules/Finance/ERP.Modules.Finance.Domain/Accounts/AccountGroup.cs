namespace ERP.Modules.Finance.Domain.Accounts;

/// <summary>The five classic double-entry classifications every later Journal/GL feature will rely on to
/// know which side of the accounting equation an Account sits on (Business Rule 3,
/// docs/specifications/usecases/finance/ChartOfAccounts.md) - immutable after Create.</summary>
public enum AccountGroup
{
    Asset = 0,
    Liability = 1,
    Equity = 2,
    Revenue = 3,
    Expense = 4
}

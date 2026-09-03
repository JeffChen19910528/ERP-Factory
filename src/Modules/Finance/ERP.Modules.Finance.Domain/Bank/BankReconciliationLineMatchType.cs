namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>How one BankReconciliationLine came to pair a Statement Line with a Bank Transaction
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 9-10).</summary>
public enum BankReconciliationLineMatchType
{
    Auto = 0,
    Manual = 1,
    Adjustment = 2
}

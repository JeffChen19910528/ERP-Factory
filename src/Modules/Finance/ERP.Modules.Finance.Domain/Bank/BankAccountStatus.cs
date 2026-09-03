namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>Active⇄Inactive, either -> Closed (terminal - mirrors CashAccountStatus's own Active-Inactive-
/// Closed lifecycle, docs/specifications/usecases/finance/BankManagement.md, Business Rule 1). A Closed Bank
/// Account can never post a new Bank Transaction again.</summary>
public enum BankAccountStatus
{
    Active = 0,
    Inactive = 1,
    Closed = 2
}

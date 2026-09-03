namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>Active⇄Inactive, either -> Closed (terminal - mirrors Account's own Active-Inactive-Closed
/// lifecycle, docs/specifications/usecases/finance/CashManagement.md, Business Rule 1). A Closed Cash
/// Account can never post a new Cash Transaction again.</summary>
public enum CashAccountStatus
{
    Active = 0,
    Inactive = 1,
    Closed = 2
}

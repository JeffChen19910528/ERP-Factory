namespace ERP.Modules.Finance.Domain.Accounts;

/// <summary>Active (default at Create) is reversible with Inactive via explicit Activate/Deactivate.
/// Closed is terminal, one-way, set only by the explicit Close command (Business Rule 9).</summary>
public enum AccountStatus
{
    Active = 0,
    Inactive = 1,
    Closed = 2
}

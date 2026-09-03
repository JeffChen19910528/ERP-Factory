namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>The three Cash Account classes this platform supports (docs/specifications/usecases/finance/
/// CashManagement.md). Immutable after Create - determines which Chart of Accounts AccountType the linked
/// GL Account must carry (Cash/Bank/PettyCash, validated by the Application layer).</summary>
public enum CashAccountType
{
    Cash = 0,
    Bank = 1,
    PettyCash = 2
}

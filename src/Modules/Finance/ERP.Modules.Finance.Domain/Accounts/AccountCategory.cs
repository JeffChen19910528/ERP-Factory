using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Accounts;

/// <summary>A finer classification than <see cref="AccountGroup"/> - each value belongs to exactly one
/// AccountGroup (Business Rule 4, docs/specifications/usecases/finance/ChartOfAccounts.md). Renamed from the
/// original <c>AccountType</c> (Amendment 2026-07-25) - a new, more granular <see cref="AccountType"/> now
/// sits one tier below this one.</summary>
public enum AccountCategory
{
    CurrentAsset = 0,
    FixedAsset = 1,
    OtherAsset = 2,
    CurrentLiability = 3,
    LongTermLiability = 4,
    OwnerEquity = 5,
    RetainedEarnings = 6,
    OperatingRevenue = 7,
    OtherRevenue = 8,
    CostOfGoodsSold = 9,
    OperatingExpense = 10,
    OtherExpense = 11
}

/// <summary>The single source of truth for the AccountCategory -> AccountGroup mapping every Create/Update
/// must validate against (ACCOUNT_CATEGORY_GROUP_MISMATCH otherwise).</summary>
public static class AccountCategoryExtensions
{
    public static AccountGroup ToAccountGroup(this AccountCategory accountCategory) => accountCategory switch
    {
        AccountCategory.CurrentAsset or AccountCategory.FixedAsset or AccountCategory.OtherAsset => AccountGroup.Asset,
        AccountCategory.CurrentLiability or AccountCategory.LongTermLiability => AccountGroup.Liability,
        AccountCategory.OwnerEquity or AccountCategory.RetainedEarnings => AccountGroup.Equity,
        AccountCategory.OperatingRevenue or AccountCategory.OtherRevenue => AccountGroup.Revenue,
        AccountCategory.CostOfGoodsSold or AccountCategory.OperatingExpense or AccountCategory.OtherExpense => AccountGroup.Expense,
        _ => throw new DomainException("ACCOUNT_CATEGORY_UNKNOWN", $"Unknown Account Category '{accountCategory}'.")
    };

    public static bool IsConsistentWith(this AccountCategory accountCategory, AccountGroup accountGroup) =>
        accountCategory.ToAccountGroup() == accountGroup;
}

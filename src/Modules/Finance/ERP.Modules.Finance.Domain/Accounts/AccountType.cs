using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Accounts;

/// <summary>A finer classification than <see cref="AccountCategory"/> - each value belongs to exactly one
/// AccountCategory (Business Rule 16, docs/specifications/usecases/finance/ChartOfAccounts.md, Amendment
/// 2026-07-25). The most granular of the three tiers: AccountGroup -> AccountCategory -> AccountType.</summary>
public enum AccountType
{
    // CurrentAsset
    Cash = 0,
    Bank = 1,
    AccountsReceivable = 2,
    Inventory = 3,
    PrepaidExpense = 4,
    OtherCurrentAsset = 5,

    // FixedAsset
    Land = 6,
    Building = 7,
    MachineryEquipment = 8,
    Vehicle = 9,
    AccumulatedDepreciation = 10,
    OtherFixedAsset = 11,

    // OtherAsset
    IntangibleAsset = 12,
    OtherNonCurrentAsset = 13,

    // CurrentLiability
    AccountsPayable = 14,
    AccruedLiability = 15,
    ShortTermLoan = 16,
    TaxPayable = 17,
    OtherCurrentLiability = 18,

    // LongTermLiability
    LongTermLoan = 19,
    BondsPayable = 20,
    OtherLongTermLiability = 21,

    // OwnerEquity
    ShareCapital = 22,
    AdditionalPaidInCapital = 23,
    OwnerDrawings = 24,

    // RetainedEarnings
    RetainedEarnings = 25,
    CurrentYearEarnings = 26,

    // OperatingRevenue
    SalesRevenue = 27,
    ServiceRevenue = 28,

    // OtherRevenue
    InterestIncome = 29,
    OtherIncome = 30,

    // CostOfGoodsSold
    CostOfGoodsSold = 31,

    // OperatingExpense
    SalaryExpense = 32,
    RentExpense = 33,
    UtilitiesExpense = 34,
    DepreciationExpense = 35,
    OtherOperatingExpense = 36,

    // OtherExpense
    InterestExpense = 37,
    OtherExpense = 38
}

/// <summary>The single source of truth for the AccountType -> AccountCategory mapping every Create/Update
/// must validate against (ACCOUNT_TYPE_CATEGORY_MISMATCH otherwise).</summary>
public static class AccountTypeExtensions
{
    public static AccountCategory ToAccountCategory(this AccountType accountType) => accountType switch
    {
        AccountType.Cash or AccountType.Bank or AccountType.AccountsReceivable or AccountType.Inventory
            or AccountType.PrepaidExpense or AccountType.OtherCurrentAsset => AccountCategory.CurrentAsset,

        AccountType.Land or AccountType.Building or AccountType.MachineryEquipment or AccountType.Vehicle
            or AccountType.AccumulatedDepreciation or AccountType.OtherFixedAsset => AccountCategory.FixedAsset,

        AccountType.IntangibleAsset or AccountType.OtherNonCurrentAsset => AccountCategory.OtherAsset,

        AccountType.AccountsPayable or AccountType.AccruedLiability or AccountType.ShortTermLoan
            or AccountType.TaxPayable or AccountType.OtherCurrentLiability => AccountCategory.CurrentLiability,

        AccountType.LongTermLoan or AccountType.BondsPayable or AccountType.OtherLongTermLiability
            => AccountCategory.LongTermLiability,

        AccountType.ShareCapital or AccountType.AdditionalPaidInCapital or AccountType.OwnerDrawings
            => AccountCategory.OwnerEquity,

        AccountType.RetainedEarnings or AccountType.CurrentYearEarnings => AccountCategory.RetainedEarnings,

        AccountType.SalesRevenue or AccountType.ServiceRevenue => AccountCategory.OperatingRevenue,

        AccountType.InterestIncome or AccountType.OtherIncome => AccountCategory.OtherRevenue,

        AccountType.CostOfGoodsSold => AccountCategory.CostOfGoodsSold,

        AccountType.SalaryExpense or AccountType.RentExpense or AccountType.UtilitiesExpense
            or AccountType.DepreciationExpense or AccountType.OtherOperatingExpense => AccountCategory.OperatingExpense,

        AccountType.InterestExpense or AccountType.OtherExpense => AccountCategory.OtherExpense,

        _ => throw new DomainException("ACCOUNT_TYPE_UNKNOWN", $"Unknown Account Type '{accountType}'.")
    };

    public static bool IsConsistentWith(this AccountType accountType, AccountCategory accountCategory) =>
        accountType.ToAccountCategory() == accountCategory;
}

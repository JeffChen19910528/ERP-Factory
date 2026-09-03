/** Mirrors ERP.Modules.Finance.Application.Accounts.Dtos (backend is the source of truth). */
export type AccountGroup = 'Asset' | 'Liability' | 'Equity' | 'Revenue' | 'Expense'

/** Renamed from the original AccountType (Amendment 2026-07-25) - a mid-tier grouping under AccountGroup.
 * A new, more granular AccountType now sits one tier below this one. */
export type AccountCategory =
  | 'CurrentAsset'
  | 'FixedAsset'
  | 'OtherAsset'
  | 'CurrentLiability'
  | 'LongTermLiability'
  | 'OwnerEquity'
  | 'RetainedEarnings'
  | 'OperatingRevenue'
  | 'OtherRevenue'
  | 'CostOfGoodsSold'
  | 'OperatingExpense'
  | 'OtherExpense'

/** The most granular of the three tiers: AccountGroup -> AccountCategory -> AccountType (Amendment
 * 2026-07-25). */
export type AccountType =
  | 'Cash'
  | 'Bank'
  | 'AccountsReceivable'
  | 'Inventory'
  | 'PrepaidExpense'
  | 'OtherCurrentAsset'
  | 'Land'
  | 'Building'
  | 'MachineryEquipment'
  | 'Vehicle'
  | 'AccumulatedDepreciation'
  | 'OtherFixedAsset'
  | 'IntangibleAsset'
  | 'OtherNonCurrentAsset'
  | 'AccountsPayable'
  | 'AccruedLiability'
  | 'ShortTermLoan'
  | 'TaxPayable'
  | 'OtherCurrentLiability'
  | 'LongTermLoan'
  | 'BondsPayable'
  | 'OtherLongTermLiability'
  | 'ShareCapital'
  | 'AdditionalPaidInCapital'
  | 'OwnerDrawings'
  | 'RetainedEarnings'
  | 'CurrentYearEarnings'
  | 'SalesRevenue'
  | 'ServiceRevenue'
  | 'InterestIncome'
  | 'OtherIncome'
  | 'CostOfGoodsSold'
  | 'SalaryExpense'
  | 'RentExpense'
  | 'UtilitiesExpense'
  | 'DepreciationExpense'
  | 'OtherOperatingExpense'
  | 'InterestExpense'
  | 'OtherExpense'

export type AccountStatus = 'Active' | 'Inactive' | 'Closed'

export const ACCOUNT_GROUPS: AccountGroup[] = ['Asset', 'Liability', 'Equity', 'Revenue', 'Expense']

export const ACCOUNT_CATEGORIES: AccountCategory[] = [
  'CurrentAsset',
  'FixedAsset',
  'OtherAsset',
  'CurrentLiability',
  'LongTermLiability',
  'OwnerEquity',
  'RetainedEarnings',
  'OperatingRevenue',
  'OtherRevenue',
  'CostOfGoodsSold',
  'OperatingExpense',
  'OtherExpense'
]

export const ACCOUNT_TYPES: AccountType[] = [
  'Cash',
  'Bank',
  'AccountsReceivable',
  'Inventory',
  'PrepaidExpense',
  'OtherCurrentAsset',
  'Land',
  'Building',
  'MachineryEquipment',
  'Vehicle',
  'AccumulatedDepreciation',
  'OtherFixedAsset',
  'IntangibleAsset',
  'OtherNonCurrentAsset',
  'AccountsPayable',
  'AccruedLiability',
  'ShortTermLoan',
  'TaxPayable',
  'OtherCurrentLiability',
  'LongTermLoan',
  'BondsPayable',
  'OtherLongTermLiability',
  'ShareCapital',
  'AdditionalPaidInCapital',
  'OwnerDrawings',
  'RetainedEarnings',
  'CurrentYearEarnings',
  'SalesRevenue',
  'ServiceRevenue',
  'InterestIncome',
  'OtherIncome',
  'CostOfGoodsSold',
  'SalaryExpense',
  'RentExpense',
  'UtilitiesExpense',
  'DepreciationExpense',
  'OtherOperatingExpense',
  'InterestExpense',
  'OtherExpense'
]

export const ACCOUNT_STATUSES: AccountStatus[] = ['Active', 'Inactive', 'Closed']

/**
 * Single source of truth for the AccountCategory -> AccountGroup mapping (mirrors
 * ERP.Modules.Finance.Domain.Accounts.AccountCategoryExtensions.ToAccountGroup on the backend) - used only to
 * filter/validate the client-side AccountCategory dropdown against the selected AccountGroup (Business Rule
 * 4, docs/specifications/usecases/finance/ChartOfAccounts.md). The backend remains the final authority
 * (ACCOUNT_CATEGORY_GROUP_MISMATCH).
 */
export const ACCOUNT_CATEGORIES_BY_GROUP: Record<AccountGroup, AccountCategory[]> = {
  Asset: ['CurrentAsset', 'FixedAsset', 'OtherAsset'],
  Liability: ['CurrentLiability', 'LongTermLiability'],
  Equity: ['OwnerEquity', 'RetainedEarnings'],
  Revenue: ['OperatingRevenue', 'OtherRevenue'],
  Expense: ['CostOfGoodsSold', 'OperatingExpense', 'OtherExpense']
}

/**
 * Single source of truth for the AccountType -> AccountCategory mapping (mirrors
 * ERP.Modules.Finance.Domain.Accounts.AccountTypeExtensions.ToAccountCategory on the backend) - used only to
 * filter/validate the client-side AccountType dropdown against the selected AccountCategory (Business Rule
 * 16, Amendment 2026-07-25). The backend remains the final authority (ACCOUNT_TYPE_CATEGORY_MISMATCH).
 */
export const ACCOUNT_TYPES_BY_CATEGORY: Record<AccountCategory, AccountType[]> = {
  CurrentAsset: ['Cash', 'Bank', 'AccountsReceivable', 'Inventory', 'PrepaidExpense', 'OtherCurrentAsset'],
  FixedAsset: ['Land', 'Building', 'MachineryEquipment', 'Vehicle', 'AccumulatedDepreciation', 'OtherFixedAsset'],
  OtherAsset: ['IntangibleAsset', 'OtherNonCurrentAsset'],
  CurrentLiability: ['AccountsPayable', 'AccruedLiability', 'ShortTermLoan', 'TaxPayable', 'OtherCurrentLiability'],
  LongTermLiability: ['LongTermLoan', 'BondsPayable', 'OtherLongTermLiability'],
  OwnerEquity: ['ShareCapital', 'AdditionalPaidInCapital', 'OwnerDrawings'],
  RetainedEarnings: ['RetainedEarnings', 'CurrentYearEarnings'],
  OperatingRevenue: ['SalesRevenue', 'ServiceRevenue'],
  OtherRevenue: ['InterestIncome', 'OtherIncome'],
  CostOfGoodsSold: ['CostOfGoodsSold'],
  OperatingExpense: ['SalaryExpense', 'RentExpense', 'UtilitiesExpense', 'DepreciationExpense', 'OtherOperatingExpense'],
  OtherExpense: ['InterestExpense', 'OtherExpense']
}

export interface AccountDto {
  id: string
  accountCode: string
  accountName: string
  accountGroup: AccountGroup
  accountCategory: AccountCategory
  accountType: AccountType
  parentAccountId?: string | null
  isPostingAllowed: boolean
  currencyId?: string | null
  status: AccountStatus
  effectiveDate: string
  closingDate?: string | null
  remark?: string | null
}

/** Computed read (Business Rule 11) - nested tree rooted at every Account with no parent, or, if a caller
 * supplies a starting AccountId, rooted there instead. No materialized/cached tree state is persisted. */
export interface AccountTreeNodeDto {
  id: string
  accountCode: string
  accountName: string
  accountGroup: AccountGroup
  accountCategory: AccountCategory
  accountType: AccountType
  status: AccountStatus
  children: AccountTreeNodeDto[]
}

export interface CreateAccountRequest {
  accountCode: string
  accountName: string
  accountGroup: AccountGroup
  accountCategory: AccountCategory
  accountType: AccountType
  parentAccountId?: string | null
  isPostingAllowed: boolean
  currencyId?: string | null
  effectiveDate: string
  remark?: string | null
}

export interface UpdateAccountRequest {
  accountName: string
  accountCategory: AccountCategory
  accountType: AccountType
  isPostingAllowed: boolean
  currencyId?: string | null
  remark?: string | null
}

export interface ReparentAccountRequest {
  newParentAccountId?: string | null
}

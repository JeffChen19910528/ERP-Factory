/** Mirrors ERP.Modules.Finance.Application.Bank.Dtos (backend is the source of truth). */
export type BankAccountStatus = 'Active' | 'Inactive' | 'Closed'

export const BANK_ACCOUNT_STATUSES: BankAccountStatus[] = ['Active', 'Inactive', 'Closed']

/**
 * AccountNumber is always masked (****-prefixed, last 4 digits only) by the backend - even the
 * single-entity detail read never returns it un-masked (BankManagement.md Constraints). Never attempt to
 * un-mask it client-side; display whatever the API returns.
 */
export interface BankAccountDto {
  id: string
  accountCode: string
  accountName: string
  bankName: string
  branchName?: string | null
  accountNumber: string
  iban?: string | null
  swiftCode?: string | null
  linkedGlAccountId: string
  currencyId?: string | null
  openingBalance: number
  openingBalanceDate: string
  status: BankAccountStatus
}

export interface CreateBankAccountRequest {
  accountCode: string
  accountName: string
  bankName: string
  branchName?: string | null
  accountNumber: string
  iban?: string | null
  swiftCode?: string | null
  linkedGlAccountId: string
  currencyId?: string | null
  openingBalance: number
  openingBalanceDate: string
}

export interface UpdateBankAccountRequest {
  accountName: string
  bankName: string
  branchName?: string | null
  swiftCode?: string | null
}

export interface BankBalanceDto {
  bankAccountId: string
  accountCode: string
  accountName: string
  openingBalance: number
  currentBalance: number
}

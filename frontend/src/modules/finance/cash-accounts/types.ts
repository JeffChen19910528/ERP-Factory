/** Mirrors ERP.Modules.Finance.Application.Cash.Dtos (backend is the source of truth). */
export type CashAccountType = 'Cash' | 'Bank' | 'PettyCash'

export const CASH_ACCOUNT_TYPES: CashAccountType[] = ['Cash', 'Bank', 'PettyCash']

export type CashAccountStatus = 'Active' | 'Inactive' | 'Closed'

export const CASH_ACCOUNT_STATUSES: CashAccountStatus[] = ['Active', 'Inactive', 'Closed']

export interface CashAccountDto {
  id: string
  accountCode: string
  accountName: string
  cashAccountType: CashAccountType
  linkedGlAccountId: string
  currencyId?: string | null
  custodian?: string | null
  openingBalance: number
  status: CashAccountStatus
}

export interface CreateCashAccountRequest {
  accountCode: string
  accountName: string
  cashAccountType: CashAccountType
  linkedGlAccountId: string
  currencyId?: string | null
  custodian?: string | null
  openingBalance: number
}

export interface UpdateCashAccountRequest {
  accountName: string
  custodian?: string | null
}

export interface CashBalanceDto {
  cashAccountId: string
  accountCode: string
  accountName: string
  openingBalance: number
  currentBalance: number
}

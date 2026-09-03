/** Mirrors ERP.Modules.Finance.Application.AccountsReceivable.Dtos (backend is the source of truth). */
export interface AccountsReceivableAgingRowDto {
  customerId: string
  current: number
  days1To30: number
  days31To60: number
  days61To90: number
  days90Plus: number
  total: number
}

export interface AccountsReceivableAgingDto {
  rows: AccountsReceivableAgingRowDto[]
  total: number
}

export interface CustomerStatementRowDto {
  id: string
  documentType: string
  documentNumber: string
  date: string
  description: string
  amount: number
  runningBalance: number
}

export interface CustomerStatementDto {
  customerId: string
  rows: CustomerStatementRowDto[]
  closingBalance: number
}

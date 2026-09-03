/** Mirrors ERP.Modules.Finance.Application.AccountsPayable.Dtos (backend is the source of truth). */
export interface AccountsPayableAgingRowDto {
  supplierId: string
  current: number
  days1To30: number
  days31To60: number
  days61To90: number
  days90Plus: number
  total: number
}

export interface AccountsPayableAgingDto {
  rows: AccountsPayableAgingRowDto[]
  total: number
}

export interface VendorStatementRowDto {
  id: string
  documentType: string
  documentNumber: string
  date: string
  description: string
  amount: number
  runningBalance: number
}

export interface VendorStatementDto {
  supplierId: string
  rows: VendorStatementRowDto[]
  closingBalance: number
}

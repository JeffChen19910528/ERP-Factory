/** Mirrors ERP.Modules.Finance.Application.Cash.Dtos (backend is the source of truth). */
export type ReconciliationStatus = 'Draft' | 'Completed'

export interface CashReconciliationLineDto {
  id: string
  cashTransactionId: string
  signedAmount: number
  cleared: boolean
}

export interface CashReconciliationDto {
  id: string
  cashAccountId: string
  statementDate: string
  openingBalance: number
  statementBalance: number
  status: ReconciliationStatus
  clearedBalance: number
  lines: CashReconciliationLineDto[]
}

export interface CreateCashReconciliationRequest {
  cashAccountId: string
  statementDate: string
  statementBalance: number
}

export interface CloseCashPeriodRequest {
  cashAccountId: string
  fiscalPeriodId: string
}

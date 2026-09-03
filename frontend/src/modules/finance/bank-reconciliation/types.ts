/** Mirrors ERP.Modules.Finance.Application.Bank.Dtos (backend is the source of truth). */
export type BankReconciliationStatus = 'Draft' | 'Completed'

export type BankReconciliationLineMatchType = 'Auto' | 'Manual' | 'Adjustment'

export interface BankReconciliationLineDto {
  id: string
  bankStatementLineId: string
  bankTransactionId?: string | null
  matchType?: BankReconciliationLineMatchType | null
  cleared: boolean
}

export interface BankReconciliationDto {
  id: string
  bankAccountId: string
  statementId: string
  openingBalance: number
  statementBalance: number
  status: BankReconciliationStatus
  lines: BankReconciliationLineDto[]
}

export interface CreateBankReconciliationRequest {
  bankAccountId: string
  statementId: string
}

export interface MatchBankReconciliationLineRequest {
  bankTransactionId: string
}

export interface CreateBankReconciliationAdjustmentRequest {
  transactionNumber: string
  counterpartAccountId: string
  fiscalPeriodId: string
}

export interface CloseBankPeriodRequest {
  bankAccountId: string
  fiscalPeriodId: string
}

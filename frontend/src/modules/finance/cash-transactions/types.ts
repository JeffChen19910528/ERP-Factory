/** Mirrors ERP.Modules.Finance.Application.Cash.Dtos (backend is the source of truth). */
export type CashTransactionType = 'Receipt' | 'Payment' | 'TransferOut' | 'TransferIn' | 'Adjustment'

export const CASH_TRANSACTION_TYPES: CashTransactionType[] = ['Receipt', 'Payment', 'TransferOut', 'TransferIn', 'Adjustment']

export type CashTransactionStatus = 'Draft' | 'PendingApproval' | 'Posted' | 'Rejected' | 'Reversed'

export const CASH_TRANSACTION_STATUSES: CashTransactionStatus[] = ['Draft', 'PendingApproval', 'Posted', 'Rejected', 'Reversed']

export interface CashTransactionDto {
  id: string
  transactionNumber: string
  cashAccountId: string
  transactionType: CashTransactionType
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
  counterpartCashAccountId?: string | null
  transferGroupId?: string | null
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  status: CashTransactionStatus
  workflowInstanceId?: string | null
  voucherId?: string | null
  rejectionReason?: string | null
  cashReconciliationId?: string | null
}

export interface CreateCashReceiptRequest {
  transactionNumber: string
  cashAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
}

export interface CreateCashPaymentRequest {
  transactionNumber: string
  cashAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
}

export interface CreateCashTransferRequest {
  transactionNumber: string
  sourceCashAccountId: string
  destinationCashAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
}

export interface CreateCashAdjustmentRequest {
  transactionNumber: string
  cashAccountId: string
  amount: number
  isIncrease: boolean
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
}

export interface ReverseCashTransactionRequest {
  reversalTransactionDate: string
}

export interface CashRegisterLineDto {
  cashTransactionId: string
  transactionNumber: string
  cashAccountId: string
  transactionType: CashTransactionType
  transactionDate: string
  amount: number
  description: string
  status: CashTransactionStatus
}

export interface CashRegisterDto {
  lines: CashRegisterLineDto[]
  totalReceipts: number
  totalPayments: number
  count: number
}

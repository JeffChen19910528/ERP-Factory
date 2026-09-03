/** Mirrors ERP.Modules.Finance.Application.Bank.Dtos (backend is the source of truth). */
export type BankTransactionType = 'Deposit' | 'Withdrawal' | 'TransferOut' | 'TransferIn' | 'Fee' | 'Interest'

export const BANK_TRANSACTION_TYPES: BankTransactionType[] = ['Deposit', 'Withdrawal', 'TransferOut', 'TransferIn', 'Fee', 'Interest']

export type BankTransactionStatus = 'Draft' | 'PendingApproval' | 'Posted' | 'Rejected' | 'Reversed'

export const BANK_TRANSACTION_STATUSES: BankTransactionStatus[] = ['Draft', 'PendingApproval', 'Posted', 'Rejected', 'Reversed']

export interface BankTransactionDto {
  id: string
  transactionNumber: string
  bankAccountId: string
  transactionType: BankTransactionType
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
  counterpartBankAccountId?: string | null
  transferGroupId?: string | null
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  status: BankTransactionStatus
  workflowInstanceId?: string | null
  voucherId?: string | null
  rejectionReason?: string | null
  bankStatementLineId?: string | null
  isIncrease: boolean
  signedAmount: number
}

export interface CreateBankDepositRequest {
  transactionNumber: string
  bankAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
}

export interface CreateBankWithdrawalRequest {
  transactionNumber: string
  bankAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
}

export interface CreateBankTransferRequest {
  transactionNumber: string
  sourceBankAccountId: string
  destinationBankAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
}

export interface CreateBankFeeRequest {
  transactionNumber: string
  bankAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
}

export interface CreateBankInterestRequest {
  transactionNumber: string
  bankAccountId: string
  amount: number
  transactionDate: string
  fiscalPeriodId: string
  description: string
  counterpartAccountId: string
}

export interface ReverseBankTransactionRequest {
  reversalTransactionDate: string
}

export interface BankRegisterLineDto {
  bankTransactionId: string
  transactionNumber: string
  bankAccountId: string
  transactionType: BankTransactionType
  transactionDate: string
  amount: number
  description: string
  status: BankTransactionStatus
}

export interface BankRegisterDto {
  lines: BankRegisterLineDto[]
  totalDeposits: number
  totalWithdrawals: number
  count: number
}

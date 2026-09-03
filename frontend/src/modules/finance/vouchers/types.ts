/** Mirrors ERP.Modules.Finance.Application.Vouchers.Dtos (backend is the source of truth). */
export type VoucherType = 'Payment' | 'Receipt' | 'Contra' | 'Journal'

export const VOUCHER_TYPES: VoucherType[] = ['Payment', 'Receipt', 'Contra', 'Journal']

export type VoucherStatus = 'Draft' | 'PendingApproval' | 'Posted' | 'Rejected' | 'Reversed'

export const VOUCHER_STATUSES: VoucherStatus[] = ['Draft', 'PendingApproval', 'Posted', 'Rejected', 'Reversed']

export interface VoucherLineDto {
  id: string
  accountId: string
  debitAmount: number
  creditAmount: number
  currencyId?: string | null
  description?: string | null
}

export interface VoucherDto {
  id: string
  voucherNumber: string
  voucherType: VoucherType
  fiscalPeriodId: string
  postingDate: string
  description: string
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  status: VoucherStatus
  workflowInstanceId?: string | null
  journalEntryId?: string | null
  rejectionReason?: string | null
  totalDebit: number
  totalCredit: number
  lines: VoucherLineDto[]
}

export interface VoucherLineRequest {
  accountId: string
  debitAmount: number
  creditAmount: number
  currencyId?: string | null
  description?: string | null
}

export interface CreateVoucherRequest {
  voucherNumber: string
  voucherType: VoucherType
  fiscalPeriodId: string
  postingDate: string
  description: string
  lines: VoucherLineRequest[]
}

export interface ReverseVoucherRequest {
  reversalPostingDate: string
}

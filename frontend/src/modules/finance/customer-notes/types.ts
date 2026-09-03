/** Mirrors ERP.Modules.Finance.Application.AccountsReceivable.Dtos (backend is the source of truth). */
export type CustomerNoteType = 'Credit' | 'Debit'

export const CUSTOMER_NOTE_TYPES: CustomerNoteType[] = ['Credit', 'Debit']

export type CustomerNoteStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected' | 'Cancelled'

export const CUSTOMER_NOTE_STATUSES: CustomerNoteStatus[] = ['Draft', 'PendingApproval', 'Approved', 'Rejected', 'Cancelled']

export interface CustomerNoteLineDto {
  id: string
  accountId: string
  amount: number
  description?: string | null
}

export interface CustomerNoteDto {
  id: string
  noteNumber: string
  noteType: CustomerNoteType
  customerInvoiceId: string
  fiscalPeriodId: string
  postingDate: string
  description: string
  status: CustomerNoteStatus
  workflowInstanceId?: string | null
  voucherId?: string | null
  totalAmount: number
  rejectionReason?: string | null
  lines: CustomerNoteLineDto[]
}

export interface CustomerNoteLineRequest {
  accountId: string
  amount: number
  description?: string | null
}

export interface CreateCustomerNoteRequest {
  noteNumber: string
  noteType: CustomerNoteType
  customerInvoiceId: string
  fiscalPeriodId: string
  postingDate: string
  description: string
  lines: CustomerNoteLineRequest[]
}

/** Mirrors ERP.Modules.Finance.Application.AccountsPayable.Dtos (backend is the source of truth). */
export type SupplierNoteType = 'Credit' | 'Debit'

export const SUPPLIER_NOTE_TYPES: SupplierNoteType[] = ['Credit', 'Debit']

export type SupplierNoteStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected' | 'Cancelled'

export const SUPPLIER_NOTE_STATUSES: SupplierNoteStatus[] = ['Draft', 'PendingApproval', 'Approved', 'Rejected', 'Cancelled']

export interface SupplierNoteLineDto {
  id: string
  accountId: string
  amount: number
  description?: string | null
}

export interface SupplierNoteDto {
  id: string
  noteNumber: string
  noteType: SupplierNoteType
  supplierInvoiceId: string
  fiscalPeriodId: string
  postingDate: string
  description: string
  status: SupplierNoteStatus
  workflowInstanceId?: string | null
  voucherId?: string | null
  totalAmount: number
  rejectionReason?: string | null
  lines: SupplierNoteLineDto[]
}

export interface SupplierNoteLineRequest {
  accountId: string
  amount: number
  description?: string | null
}

export interface CreateSupplierNoteRequest {
  noteNumber: string
  noteType: SupplierNoteType
  supplierInvoiceId: string
  fiscalPeriodId: string
  postingDate: string
  description: string
  lines: SupplierNoteLineRequest[]
}

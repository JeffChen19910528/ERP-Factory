/** Mirrors ERP.Modules.Finance.Application.AccountsReceivable.Dtos (backend is the source of truth). */
export type CustomerInvoiceStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected' | 'Cancelled'

export const CUSTOMER_INVOICE_STATUSES: CustomerInvoiceStatus[] = ['Draft', 'PendingApproval', 'Approved', 'Rejected', 'Cancelled']

export type CustomerInvoiceMatchStatus = 'NotMatched' | 'Matched' | 'Variance'

export type CustomerInvoiceCollectionStatus = 'Uncollected' | 'PartiallyCollected' | 'Collected'

export const CUSTOMER_INVOICE_COLLECTION_STATUSES: CustomerInvoiceCollectionStatus[] = ['Uncollected', 'PartiallyCollected', 'Collected']

export interface CustomerInvoiceLineDto {
  id: string
  accountId: string
  amount: number
  description?: string | null
}

export interface CustomerInvoiceDto {
  id: string
  invoiceNumber: string
  customerId: string
  invoiceRequestId?: string | null
  receivableAccountId: string
  fiscalPeriodId: string
  invoiceDate: string
  dueDate: string
  description: string
  status: CustomerInvoiceStatus
  matchStatus: CustomerInvoiceMatchStatus
  workflowInstanceId?: string | null
  voucherId?: string | null
  receivedAmount: number
  totalAmount: number
  outstandingAmount: number
  collectionStatus: CustomerInvoiceCollectionStatus
  rejectionReason?: string | null
  lines: CustomerInvoiceLineDto[]
}

export interface CustomerInvoiceLineRequest {
  accountId: string
  amount: number
  description?: string | null
}

export interface CreateCustomerInvoiceRequest {
  invoiceNumber: string
  customerId: string
  invoiceRequestId?: string | null
  receivableAccountId: string
  fiscalPeriodId: string
  invoiceDate: string
  dueDate: string
  description: string
  lines: CustomerInvoiceLineRequest[]
}

export interface RecordCustomerInvoiceCollectionRequest {
  amount: number
}

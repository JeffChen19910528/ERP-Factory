/** Mirrors ERP.Modules.Finance.Application.AccountsPayable.Dtos (backend is the source of truth). */
export type SupplierInvoiceStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected' | 'Cancelled'

export const SUPPLIER_INVOICE_STATUSES: SupplierInvoiceStatus[] = ['Draft', 'PendingApproval', 'Approved', 'Rejected', 'Cancelled']

export type SupplierInvoiceMatchStatus = 'NotMatched' | 'Matched' | 'Variance'

export type SupplierInvoicePaymentStatus = 'Unpaid' | 'PartiallyPaid' | 'Paid'

export const SUPPLIER_INVOICE_PAYMENT_STATUSES: SupplierInvoicePaymentStatus[] = ['Unpaid', 'PartiallyPaid', 'Paid']

export interface SupplierInvoiceLineDto {
  id: string
  accountId: string
  amount: number
  description?: string | null
}

export interface SupplierInvoiceDto {
  id: string
  invoiceNumber: string
  supplierId: string
  purchaseOrderId?: string | null
  goodsReceiptId?: string | null
  payableAccountId: string
  fiscalPeriodId: string
  invoiceDate: string
  dueDate: string
  description: string
  status: SupplierInvoiceStatus
  matchStatus: SupplierInvoiceMatchStatus
  workflowInstanceId?: string | null
  voucherId?: string | null
  paidAmount: number
  totalAmount: number
  outstandingAmount: number
  paymentStatus: SupplierInvoicePaymentStatus
  rejectionReason?: string | null
  lines: SupplierInvoiceLineDto[]
}

export interface SupplierInvoiceLineRequest {
  accountId: string
  amount: number
  description?: string | null
}

export interface CreateSupplierInvoiceRequest {
  invoiceNumber: string
  supplierId: string
  purchaseOrderId?: string | null
  goodsReceiptId?: string | null
  payableAccountId: string
  fiscalPeriodId: string
  invoiceDate: string
  dueDate: string
  description: string
  lines: SupplierInvoiceLineRequest[]
}

export interface RecordSupplierInvoicePaymentRequest {
  amount: number
}

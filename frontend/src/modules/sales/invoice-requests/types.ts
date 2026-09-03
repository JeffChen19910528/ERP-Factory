/** Mirrors ERP.Modules.Sales.Application.InvoiceRequests.Dtos (backend is the source of truth). */
export interface InvoiceRequestLineInput {
  salesOrderLineId: string
  productId: string
  quantity: number
  unitPrice: number
}

export interface InvoiceRequestLineDto {
  id: string
  salesOrderLineId: string
  productId: string
  quantity: number
  unitPrice: number
  lineAmount: number
}

export interface InvoiceRequestDto {
  id: string
  code: string
  salesOrderId: string
  shipmentId: string
  customerId: string
  currencyId: string
  status: string
  workflowInstanceId?: string | null
  requestedAmount: number
  lines: InvoiceRequestLineDto[]
}

export interface CreateInvoiceRequestRequest {
  code: string
  salesOrderId: string
  shipmentId: string
  currencyId: string
  lines: InvoiceRequestLineInput[]
}

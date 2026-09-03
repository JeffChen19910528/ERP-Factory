/** Mirrors ERP.Modules.Sales.Application.SalesReturns.Dtos (backend is the source of truth). */
export interface SalesReturnLineInput {
  salesOrderLineId: string
  productId: string
  quantity: number
  unitPrice: number
  reason?: string | null
}

export interface SalesReturnLineDto {
  id: string
  salesOrderLineId: string
  productId: string
  quantity: number
  unitPrice: number
  reason?: string | null
  lineTotal: number
}

export interface SalesReturnDto {
  id: string
  code: string
  salesOrderId: string
  customerId: string
  warehouseId: string
  returnDate: string
  reason?: string | null
  status: string
  workflowInstanceId?: string | null
  totalAmount: number
  lines: SalesReturnLineDto[]
}

export interface CreateSalesReturnRequest {
  code: string
  salesOrderId: string
  warehouseId: string
  returnDate: string
  reason?: string | null
  lines: SalesReturnLineInput[]
}

export interface SalesReturnDashboardDto {
  pendingApprovalCount: number
  approvedCount: number
  rejectedCount: number
  cancelledCount: number
  pendingApprovalTotalAmount: number
  approvedTotalAmount: number
}

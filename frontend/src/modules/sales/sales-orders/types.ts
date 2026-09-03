/** Mirrors ERP.Modules.Sales.Application.SalesOrders.Dtos (backend is the source of truth). */
export interface SalesOrderLineInput {
  productId: string
  quantity: number
  unitPrice: number | null
  discountPercentage: number
  taxProfileId?: string | null
  lineWarehouseId?: string | null
  remark?: string | null
}

export interface SalesOrderLineDto extends Omit<SalesOrderLineInput, 'unitPrice'> {
  id: string
  unitPrice: number
  taxAmount: number
  lineTotal: number
}

export interface SalesOrderDto {
  id: string
  code: string
  customerId: string
  warehouseId: string
  currencyId: string
  priceListId?: string | null
  exchangeRate: number
  orderDate: string
  deliveryDate: string
  salespersonId?: string | null
  departmentId?: string | null
  projectId?: string | null
  sourceQuotationId?: string | null
  remark?: string | null
  status: string
  documentDiscountPercentage: number
  workflowInstanceId?: string | null
  linesSubtotal: number
  totalAmount: number
  lines: SalesOrderLineDto[]
}

export interface CreateSalesOrderRequest {
  customerId: string
  warehouseId: string
  currencyId: string
  priceListId?: string | null
  exchangeRate: number
  orderDate: string
  deliveryDate: string
  salespersonId?: string | null
  departmentId?: string | null
  projectId?: string | null
  documentDiscountPercentage: number
  remark?: string | null
  lines: SalesOrderLineInput[]
}

/** Mirrors ERP.Modules.Sales.Application.Quotations.Dtos (backend is the source of truth). */
export interface QuotationLineInput {
  productId: string
  quantity: number
  unitPrice: number
  discountPercentage: number
  taxProfileId?: string | null
  remark?: string | null
}

export interface QuotationLineDto extends QuotationLineInput {
  id: string
  lineTotal: number
}

export interface QuotationDto {
  id: string
  code: string
  customerId: string
  warehouseId: string
  currencyId: string
  exchangeRate: number
  quotationDate: string
  expiryDate: string
  salespersonId?: string | null
  departmentId?: string | null
  remark?: string | null
  status: string
  convertedSalesOrderId?: string | null
  workflowInstanceId?: string | null
  totalAmount: number
  lines: QuotationLineDto[]
}

export interface CreateQuotationRequest {
  code: string
  customerId: string
  warehouseId: string
  currencyId: string
  exchangeRate: number
  quotationDate: string
  expiryDate: string
  salespersonId?: string | null
  departmentId?: string | null
  remark?: string | null
  lines: QuotationLineInput[]
}

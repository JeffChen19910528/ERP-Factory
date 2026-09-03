/** Mirrors ERP.Modules.Purchase.Application.SupplierQuotations.Dtos (backend is the source of truth). */
export interface SupplierQuotationLineInput {
  productId: string
  quantity: number
  unitPrice: number
  discountPercentage: number
  taxProfileId?: string | null
}

export interface SupplierQuotationLineDto extends SupplierQuotationLineInput {
  id: string
  lineTotal: number
}

export interface SupplierQuotationDto {
  id: string
  code: string
  rfqId: string
  supplierId: string
  previousSupplierQuotationId?: string | null
  currencyId: string
  exchangeRate: number
  validUntil: string
  deliveryLeadTimeDays: number
  incoterms?: string | null
  paymentTerms?: string | null
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  lines: SupplierQuotationLineDto[]
}

export interface CreateSupplierQuotationRequest {
  rfqId: string
  supplierId: string
  currencyId: string
  exchangeRate: number
  validUntil: string
  deliveryLeadTimeDays: number
  incoterms?: string | null
  paymentTerms?: string | null
  remark?: string | null
  lines: SupplierQuotationLineInput[]
}

export interface ReviseSupplierQuotationRequest {
  newValidUntil: string
}

export interface SupplierQuotationComparisonItemDto {
  supplierQuotationId: string
  supplierId: string
  code: string
  status: string
  totalPrice: number
  deliveryLeadTimeDays: number
  score: number
  createdAt: string
  isRecommended: boolean
}

export interface SupplierQuotationComparisonResultDto {
  rfqId: string
  items: SupplierQuotationComparisonItemDto[]
  recommendedSupplierQuotationId?: string | null
  recommendedSupplierId?: string | null
}

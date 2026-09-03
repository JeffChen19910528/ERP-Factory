/** Mirrors ERP.Modules.Purchase.Application.PurchaseOrders.Dtos (backend is the source of truth). */
export interface PurchaseOrderLineDto {
  id: string
  sourceSupplierQuotationLineId?: string | null
  productId: string
  warehouseId: string
  quantity: number
  unitPrice: number
  discountPercentage: number
  taxProfileId?: string | null
  lineTotal: number
  receivedQuantity: number
  outstandingQuantity: number
}

export interface PurchaseOrderDto {
  id: string
  code: string
  sourceSupplierQuotationId?: string | null
  supplierId: string
  buyerId: string
  buyerName: string
  previousPurchaseOrderId?: string | null
  currencyId: string
  exchangeRate: number
  expectedDeliveryDate: string
  incoterms?: string | null
  paymentTerms?: string | null
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  lines: PurchaseOrderLineDto[]
}

export interface CreatePurchaseOrderFromSupplierQuotationLineInput {
  sourceSupplierQuotationLineId: string
  warehouseId: string
  orderQuantity: number
}

export interface CreatePurchaseOrderFromSupplierQuotationRequest {
  supplierQuotationId: string
  expectedDeliveryDate: string
  incoterms?: string | null
  paymentTerms?: string | null
  remark?: string | null
  lines: CreatePurchaseOrderFromSupplierQuotationLineInput[]
}

export interface CreateManualPurchaseOrderLineInput {
  productId: string
  warehouseId: string
  quantity: number
  unitPrice: number
  discountPercentage: number
  taxProfileId?: string | null
}

export interface CreateManualPurchaseOrderRequest {
  supplierId: string
  currencyId: string
  exchangeRate: number
  expectedDeliveryDate: string
  incoterms?: string | null
  paymentTerms?: string | null
  remark?: string | null
  lines: CreateManualPurchaseOrderLineInput[]
}

export interface RevisePurchaseOrderRequest {
  newExpectedDeliveryDate: string
}

export interface OutstandingSupplierQuotationLineDto {
  supplierQuotationLineId: string
  productId: string
  quotedQuantity: number
  orderedQuantity: number
  outstandingQuantity: number
}

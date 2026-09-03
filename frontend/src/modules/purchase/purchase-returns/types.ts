/** Mirrors ERP.Modules.Purchase.Application.PurchaseReturns.Dtos (backend is the source of truth). */
export interface PurchaseReturnLineDto {
  id: string
  sourceGoodsReceiptLineId: string
  productId: string
  warehouseId: string
  quantity: number
  lotNumber?: string | null
  batchNumber?: string | null
  remark?: string | null
}

export interface PurchaseReturnDto {
  id: string
  code: string
  goodsReceiptId: string
  purchaseOrderId: string
  supplierId: string
  returnReason: string
  returnDate: string
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  lines: PurchaseReturnLineDto[]
}

export interface CreatePurchaseReturnLineInput {
  sourceGoodsReceiptLineId: string
  quantity: number
  remark?: string | null
}

export interface CreatePurchaseReturnRequest {
  goodsReceiptId: string
  returnReason: string
  returnDate: string
  remark?: string | null
  lines: CreatePurchaseReturnLineInput[]
}

export interface RemainingGoodsReceiptLineDto {
  goodsReceiptLineId: string
  productId: string
  receivedQuantity: number
  returnedQuantity: number
  remainingQuantity: number
}

/** Mirrors ERP.Modules.Purchase.Application.GoodsReceipts.Dtos (backend is the source of truth). */
export interface GoodsReceiptLineDto {
  id: string
  sourcePurchaseOrderLineId: string
  productId: string
  warehouseId: string
  quantity: number
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers: string[]
  remark?: string | null
}

export interface GoodsReceiptDto {
  id: string
  code: string
  purchaseOrderId: string
  receiverId: string
  receiverName: string
  receiptDate: string
  inspectionStatus: string
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  lines: GoodsReceiptLineDto[]
}

export interface CreateGoodsReceiptLineInput {
  sourcePurchaseOrderLineId: string
  warehouseId: string
  quantity: number
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string[] | null
  remark?: string | null
}

export interface CreateGoodsReceiptRequest {
  purchaseOrderId: string
  receiverId: string
  receiverName: string
  receiptDate: string
  remark?: string | null
  lines: CreateGoodsReceiptLineInput[]
}

/** Backend enum GoodsReceiptInspectionStatus: Pending=0, Passed=1, Failed=2. */
export type GoodsReceiptInspectionStatusValue = 0 | 1 | 2

export interface RecordGoodsReceiptInspectionRequest {
  inspectionStatus: GoodsReceiptInspectionStatusValue
}

export interface RemainingPurchaseOrderLineDto {
  purchaseOrderLineId: string
  productId: string
  orderedQuantity: number
  receivedQuantity: number
  remainingQuantity: number
}

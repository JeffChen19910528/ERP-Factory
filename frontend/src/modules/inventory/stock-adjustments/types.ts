/** Mirrors ERP.Modules.Inventory.Application.StockAdjustments.Dtos (backend is the source of truth). */
export interface StockAdjustmentLineDto {
  id: string
  productId: string
  warehouseId: string
  lotNumber?: string | null
  batchNumber?: string | null
  direction: string
  quantity: number
  remark?: string | null
}

export interface StockAdjustmentDto {
  id: string
  code: string
  reason: string
  referenceDocumentType?: string | null
  referenceDocumentId?: string | null
  requestedBy: string
  requestedByName: string
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  lines: StockAdjustmentLineDto[]
}

export type StockAdjustmentDirectionInput = 'Positive' | 'Negative'

export interface CreateStockAdjustmentLineInput {
  productId: string
  warehouseId: string
  lotNumber?: string | null
  batchNumber?: string | null
  direction: StockAdjustmentDirectionInput
  quantity: number
  remark?: string | null
}

export interface CreateStockAdjustmentRequest {
  reason: string
  referenceDocumentType?: string | null
  referenceDocumentId?: string | null
  remark?: string | null
  lines: CreateStockAdjustmentLineInput[]
}

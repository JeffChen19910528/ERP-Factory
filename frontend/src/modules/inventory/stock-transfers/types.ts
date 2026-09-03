/** Mirrors ERP.Modules.Inventory.Application.StockTransfers.Dtos (backend is the source of truth). */
export interface StockTransferLineDto {
  id: string
  productId: string
  lotNumber?: string | null
  batchNumber?: string | null
  sourceZoneCode?: string | null
  destinationZoneCode?: string | null
  quantity: number
  remark?: string | null
}

export interface StockTransferDto {
  id: string
  code: string
  sourceWarehouseId: string
  destinationWarehouseId: string
  transferReason: string
  transferDate: string
  requestedBy: string
  requestedByName: string
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  lines: StockTransferLineDto[]
}

export interface CreateStockTransferLineInput {
  productId: string
  lotNumber?: string | null
  batchNumber?: string | null
  sourceZoneCode?: string | null
  destinationZoneCode?: string | null
  quantity: number
  remark?: string | null
}

export interface CreateStockTransferRequest {
  sourceWarehouseId: string
  destinationWarehouseId: string
  transferReason: string
  transferDate: string
  remark?: string | null
  lines: CreateStockTransferLineInput[]
}

/** Mirrors ERP.Modules.Inventory.Application.Batches.Dtos (backend is the source of truth). */
export interface BatchDto {
  id: string
  productId: string
  batchNumber: string
  lotId?: string | null
  manufacturingDate?: string | null
  expirationDate?: string | null
  supplierBatchNumber?: string | null
  status: string
  remark?: string | null
}

export interface BatchWarehouseAvailabilityDto {
  warehouseId: string
  onHandQuantity: number
  reservedQuantity: number
  availableQuantity: number
}

export interface BatchAvailabilityDto {
  productId: string
  batchNumber: string
  totalOnHandQuantity: number
  totalReservedQuantity: number
  totalAvailableQuantity: number
  byWarehouse: BatchWarehouseAvailabilityDto[]
}

/** Mirrors ERP.Modules.Inventory.Application.Transactions.Dtos.InventoryTransactionDto - reused for Batch
 * History since the backend query returns that same shape. */
export interface InventoryTransactionDto {
  id: string
  productId: string
  warehouseId: string
  transactionType: string
  direction: string
  quantity: number
  lotNumber?: string | null
  batchNumber?: string | null
  expirationDate?: string | null
  transactionDate: string
  referenceType: string
  referenceId: string
  remark?: string | null
  createdAt: string
}

export interface BatchReservationDto {
  inventoryReservationId: string
  sourceModule: string
  sourceEntityId: string
  warehouseId: string
  quantity: number
  fulfilledQuantity: number
  remainingToFulfill: number
  isReleased: boolean
}

export interface CreateBatchRequest {
  productId: string
  batchNumber: string
  lotId?: string | null
  manufacturingDate?: string | null
  expirationDate?: string | null
  supplierBatchNumber?: string | null
  remark?: string | null
}

export interface UpdateBatchDetailsRequest {
  lotId?: string | null
  manufacturingDate?: string | null
  expirationDate?: string | null
  supplierBatchNumber?: string | null
  remark?: string | null
}

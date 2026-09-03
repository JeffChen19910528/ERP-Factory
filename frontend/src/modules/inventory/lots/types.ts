/** Mirrors ERP.Modules.Inventory.Application.Lots.Dtos (backend is the source of truth). */
export interface LotDto {
  id: string
  productId: string
  lotNumber: string
  manufacturingDate?: string | null
  expirationDate?: string | null
  supplierLotNumber?: string | null
  status: string
  remark?: string | null
}

export interface LotWarehouseAvailabilityDto {
  warehouseId: string
  onHandQuantity: number
  reservedQuantity: number
  availableQuantity: number
}

export interface LotAvailabilityDto {
  productId: string
  lotNumber: string
  totalOnHandQuantity: number
  totalReservedQuantity: number
  totalAvailableQuantity: number
  byWarehouse: LotWarehouseAvailabilityDto[]
}

/** Mirrors ERP.Modules.Inventory.Application.Transactions.Dtos.InventoryTransactionDto - reused for Lot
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

export interface LotReservationDto {
  inventoryReservationId: string
  sourceModule: string
  sourceEntityId: string
  warehouseId: string
  quantity: number
  fulfilledQuantity: number
  remainingToFulfill: number
  isReleased: boolean
}

export interface CreateLotRequest {
  productId: string
  lotNumber: string
  manufacturingDate?: string | null
  expirationDate?: string | null
  supplierLotNumber?: string | null
  remark?: string | null
}

export interface UpdateLotDetailsRequest {
  manufacturingDate?: string | null
  expirationDate?: string | null
  supplierLotNumber?: string | null
  remark?: string | null
}

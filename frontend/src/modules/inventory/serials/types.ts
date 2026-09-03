/** Mirrors ERP.Modules.Inventory.Application.Serials.Dtos (backend is the source of truth). */
export interface SerialDto {
  id: string
  productId: string
  serialNumber: string
  lotId?: string | null
  batchId?: string | null
  status: string
  remark?: string | null
}

export interface SerialAvailabilityDto {
  productId: string
  serialNumber: string
  isOnHand: boolean
  netQuantity: number
  isReserved: boolean
}

/** Mirrors ERP.Modules.Inventory.Application.Transactions.Dtos.InventoryTransactionDto - reused for Serial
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

export interface SerialReservationDto {
  inventoryReservationId: string
  sourceModule: string
  sourceEntityId: string
  warehouseId: string
  isReleased: boolean
}

export interface CreateSerialRequest {
  productId: string
  serialNumber: string
  lotId?: string | null
  batchId?: string | null
  remark?: string | null
}

export interface UpdateSerialDetailsRequest {
  lotId?: string | null
  batchId?: string | null
  remark?: string | null
}

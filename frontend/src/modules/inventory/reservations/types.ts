/** Mirrors ERP.Modules.Inventory.Application.Reservations.Dtos (backend is the source of truth). */
export interface ReservationLineInput {
  productId: string
  quantity: number
  warehouseId?: string | null
}

export interface ReservationRequestLineDto {
  id: string
  lineNumber: number
  productId: string
  requestedQuantity: number
  requestedWarehouseId?: string | null
  allocatedQuantity: number
  remainingQuantity: number
}

export interface ReservationAllocationDto {
  id: string
  lineNumber: number
  productId: string
  warehouseId: string
  stockItemId: string
  lotNumber?: string | null
  batchNumber?: string | null
  quantity: number
  isReleased: boolean
  serialNumbers: string[]
}

export interface ReservationHistoryEntryDto {
  id: string
  action: string
  operatorId: string
  warehouseId?: string | null
  lotNumber?: string | null
  serialNumber?: string | null
  quantity?: number | null
  reason?: string | null
  occurredAt: string
}

export interface InventoryReservationDto {
  id: string
  sourceModule: string
  sourceEntityId: string
  warehouseId: string
  priority: number
  expiresAt?: string | null
  status: string
  requestLines: ReservationRequestLineDto[]
  allocations: ReservationAllocationDto[]
  history: ReservationHistoryEntryDto[]
}

export interface ReservationStatusDto {
  id: string
  sourceModule: string
  sourceEntityId: string
  status: string
  priority: number
  expiresAt?: string | null
}

export interface ReserveInventoryRequest {
  sourceModule: string
  sourceEntityId: string
  warehouseId: string
  priority: number
  expiresAt?: string | null
  lines: ReservationLineInput[]
}

export interface WarehouseReservationStatDto {
  warehouseId: string
  activeReservationCount: number
  reservedQuantity: number
}

export interface InventoryDashboardDto {
  totalOnHandQuantity: number
  totalReservedQuantity: number
  totalAvailableQuantity: number
  activeReservationCount: number
  partiallyReservedCount: number
  expiredReservationCount: number
  reservationUtilizationPercentage: number
  warehouseStatistics: WarehouseReservationStatDto[]
}

export interface StockItemDto {
  id: string
  productId: string
  warehouseId: string
  lotNumber?: string | null
  batchNumber?: string | null
  expirationDate?: string | null
  receivedDate: string
  onHandQuantity: number
  reservedQuantity: number
  availableQuantity: number
}

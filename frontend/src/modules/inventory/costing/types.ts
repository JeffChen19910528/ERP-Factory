/** Mirrors ERP.Modules.Inventory.Application.Costing.Dtos (backend is the source of truth). */
export interface CostingPolicyDto {
  id: string
  productId: string
  warehouseId: string
  method: string
  standardCost?: number | null
  lastRecalculatedOnHandQuantity: number
  lastRecalculatedAverageCost: number
  lastRecalculatedTotalValue: number
  lastRecalculatedAt?: string | null
}

export interface CostLayerDto {
  id: string
  productId: string
  warehouseId: string
  lotNumber?: string | null
  quantity: number
  remainingQuantity: number
  unitCost: number
  receivedDate: string
  referenceType: string
  referenceId: string
}

export interface CostAdjustmentDto {
  id: string
  productId: string
  warehouseId: string
  amount: number
  reason: string
  adjustedAt: string
}

export interface InventoryValuationDto {
  productId: string
  warehouseId: string
  method: string
  onHandQuantity: number
  averageCost: number
  totalValue: number
  asOf?: string | null
}

export interface InventoryValueHistoryEntryDto {
  transactionDate: string
  transactionType: string
  direction: string
  quantity: number
  unitCost?: number | null
  runningOnHandQuantity: number
  runningTotalValue: number
}

export interface CreateCostingPolicyRequest {
  productId: string
  warehouseId: string
  method: string
  standardCost?: number | null
}

export interface ChangeCostingMethodRequest {
  method: string
  standardCost?: number | null
}

export interface UpdateStandardCostRequest {
  standardCost: number
}

export interface CreateCostAdjustmentRequest {
  productId: string
  warehouseId: string
  amount: number
  reason: string
  adjustedAt: string
}

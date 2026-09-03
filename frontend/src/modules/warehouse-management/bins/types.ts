/** Mirrors ERP.Modules.WarehouseManagement.Application.Bins.Dtos (backend is the source of truth). */
export type BinType =
  | 'Storage'
  | 'Picking'
  | 'Staging'
  | 'Receiving'
  | 'Shipping'
  | 'Quarantine'
  | 'Damage'
  | 'Returns'

export type BinStatus = 'Active' | 'Blocked' | 'Full' | 'Maintenance' | 'Inactive'

export interface BinDto {
  id: string
  warehouseId: string
  code: string
  zoneCode: string
  aisleCode: string
  rackCode: string
  shelfCode: string
  binType: BinType
  status: BinStatus
  capacityMaxQuantity?: number | null
  capacityUnitOfMeasure?: string | null
  remark?: string | null
  isAvailable: boolean
}

export interface BinAvailabilityDto {
  binId: string
  status: BinStatus
  isAvailable: boolean
}

export interface CreateBinRequest {
  warehouseId: string
  code: string
  zoneCode: string
  aisleCode: string
  rackCode: string
  shelfCode: string
  binType: BinType
  capacityMaxQuantity?: number | null
  capacityUnitOfMeasure?: string | null
  remark?: string | null
}

export interface UpdateBinRequest {
  binType: BinType
  capacityMaxQuantity?: number | null
  capacityUnitOfMeasure?: string | null
  remark?: string | null
}

export const BIN_TYPES: BinType[] = [
  'Storage',
  'Picking',
  'Staging',
  'Receiving',
  'Shipping',
  'Quarantine',
  'Damage',
  'Returns'
]

/** Mirrors ERP.Modules.WarehouseManagement.Application.PutAway.Dtos (backend is the source of truth). */
export type PutAwayStrategy = 'FixedBin' | 'NearestEmptyBin' | 'ZoneBased' | 'Manual'
export type PutAwayTaskStatus = 'Pending' | 'Confirmed' | 'Exception' | 'Completed'

export interface PutAwayTaskDto {
  id: string
  warehouseTaskId: string
  strategy: PutAwayStrategy
  suggestedBinId: string
  isDirected: boolean
  status: PutAwayTaskStatus
  confirmedBinId?: string | null
  isItemConfirmed: boolean
  confirmedLotNumber?: string | null
  confirmedBatchNumber?: string | null
  confirmedSerialNumbers?: string | null
  exceptionReason?: string | null
}

export interface CreatePutAwayTaskRequest {
  warehouseId: string
  productId: string
  quantity: number
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string | null
  strategy: PutAwayStrategy
  explicitBinId?: string | null
  zoneCode?: string | null
  priority: 'Low' | 'Medium' | 'High' | 'Urgent'
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  remark?: string | null
}

export interface ConfirmPutAwayBinRequest {
  scannedBinCode: string
}

export interface ConfirmPutAwayItemRequest {
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string | null
}

export const PUT_AWAY_STRATEGIES: PutAwayStrategy[] = ['FixedBin', 'NearestEmptyBin', 'ZoneBased', 'Manual']

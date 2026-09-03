/** Mirrors ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos (backend is the source of truth). */
export type CrossDockTaskStatus = 'Identified' | 'Confirmed' | 'Exception' | 'Completed' | 'Cancelled'

export interface CrossDockTaskDto {
  id: string
  warehouseTaskId: string
  sourceBinId: string
  destinationBinId: string
  status: CrossDockTaskStatus
  isSourceBinConfirmed: boolean
  isItemConfirmed: boolean
  isDestinationBinConfirmed: boolean
  confirmedLotNumber?: string | null
  confirmedBatchNumber?: string | null
  confirmedSerialNumbers?: string | null
  exceptionReason?: string | null
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  demandReferenceType?: string | null
  demandReferenceId?: string | null
  remark?: string | null
}

export interface CrossDockHistoryEntryDto {
  id: string
  eventType: string
  detail: string
  occurredAt: string
  actorId?: string | null
}

export interface CreateCrossDockTaskRequest {
  warehouseId: string
  productId: string
  quantity: number
  sourceBinId: string
  destinationBinId: string
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string | null
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  demandReferenceType?: string | null
  demandReferenceId?: string | null
  remark?: string | null
}

export interface ConfirmCrossDockSourceBinRequest {
  scannedBinCode: string
}

export interface ConfirmCrossDockItemRequest {
  productId: string
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string | null
}

export interface ConfirmCrossDockDestinationBinRequest {
  scannedBinCode: string
}

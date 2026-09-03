/** Mirrors ERP.Modules.WarehouseManagement.Application.Picking.Dtos (backend is the source of truth). */
export type PickingStrategy = 'Directed' | 'Manual'
export type PickListStatus = 'Pending' | 'InProgress' | 'Completed' | 'Cancelled'
export type PickListLineStatus = 'Pending' | 'InProgress' | 'Picked' | 'ShortPicked' | 'Exception'

export interface PickListLineDto {
  id: string
  shipmentLineId: string
  productId: string
  requestedQuantity: number
  pickedQuantity: number
  suggestedBinId?: string | null
  isDirected: boolean
  warehouseTaskId: string
  lineStatus: PickListLineStatus
  confirmedBinId?: string | null
  confirmedLotNumber?: string | null
  confirmedBatchNumber?: string | null
  confirmedSerialNumbers?: string | null
  shortPickReason?: string | null
  exceptionReason?: string | null
}

export interface PickListDto {
  id: string
  shipmentId: string
  warehouseId: string
  pickingStrategy: PickingStrategy
  status: PickListStatus
  remark?: string | null
  lines: PickListLineDto[]
}

export interface CreatePickListRequest {
  shipmentId: string
  strategy: PickingStrategy
  zoneCode?: string | null
  remark?: string | null
}

export interface ConfirmPickListLineRequest {
  scannedBinCode?: string | null
  scannedProductId?: string | null
  quantity?: number | null
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string | null
}

export interface ShortPickPickListLineRequest {
  shortPickReason: string
}

export interface ReportPickExceptionRequest {
  exceptionReason: string
}

export const PICKING_STRATEGIES: PickingStrategy[] = ['Directed', 'Manual']

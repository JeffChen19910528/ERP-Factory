/** Mirrors ERP.Modules.WarehouseManagement.Application.Waves.Dtos (backend is the source of truth). */
export type WavePriority = 'Low' | 'Medium' | 'High' | 'Urgent'
export type WaveStatus = 'Draft' | 'Released' | 'Completed' | 'Cancelled'

export interface WaveLineDto {
  id: string
  pickListId: string
  shipmentId: string
}

export interface WaveDto {
  id: string
  warehouseId: string
  priority: WavePriority
  status: WaveStatus
  remark?: string | null
  lines: WaveLineDto[]
}

export interface WaveHistoryEntryDto {
  id: string
  eventType: string
  detail: string
  occurredAt: string
  actorId?: string | null
}

/** One computed grouped row of the Consolidated Pick view (Business Rule 5) - never persisted, always
 * aggregated at query time from Picking's own already-existing PickListLine rows. */
export interface WaveConsolidatedLineDto {
  productId: string
  suggestedBinId?: string | null
  totalRequestedQuantity: number
  contributingShipmentIds: string[]
  contributingPickListLineIds: string[]
}

/** One Zone's worth of Zone Picking rows (Amendment, Business Rule 13) - the same Consolidated Pick view rows,
 * grouped by the resolved Bin's own Zone Code. Zone is the literal string "Unassigned" for rows whose
 * suggestedBinId is null (Manual-strategy Lines never resolve one). */
export interface WaveZoneGroupDto {
  zone: string
  lines: WaveConsolidatedLineDto[]
}

/** One row of the Route Optimization suggested pick sequence (Amendment, Business Rule 14) - the same
 * Consolidated Pick view row plus the resolved Bin's own location path. binCode/zoneCode/aisleCode/rackCode/
 * shelfCode are null for rows with no resolved suggestedBinId (Manual strategy), which sort last. */
export interface WaveRouteLineDto {
  line: WaveConsolidatedLineDto
  binCode?: string | null
  zoneCode?: string | null
  aisleCode?: string | null
  rackCode?: string | null
  shelfCode?: string | null
}

export interface CreateWaveRequest {
  warehouseId: string
  pickListIds: string[]
  priority: WavePriority
  remark?: string | null
}

export interface GenerateWaveRequest {
  warehouseId: string
  maxPickLists: number
  priority: WavePriority
  remark?: string | null
}

export interface ChangeWavePriorityRequest {
  priority: WavePriority
}

export const WAVE_PRIORITIES: WavePriority[] = ['Low', 'Medium', 'High', 'Urgent']

/** Mirrors ERP.Modules.Inventory.Application.CycleCounts.Dtos (backend is the source of truth). */
export interface CycleCountTaskDto {
  id: string
  productId: string
  lotNumber?: string | null
  batchNumber?: string | null
  systemQuantity: number
  countedQuantity?: number | null
  variance?: number | null
  status: string
  recountCount: number
  remark?: string | null
}

export interface CycleCountPlanDto {
  id: string
  code: string
  warehouseId: string
  planDate: string
  plannedBy: string
  plannedByName: string
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  tasks: CycleCountTaskDto[]
}

export interface CreateCycleCountTaskInput {
  productId: string
  lotNumber?: string | null
  batchNumber?: string | null
  remark?: string | null
}

export interface CreateCycleCountPlanRequest {
  warehouseId: string
  planDate: string
  remark?: string | null
  tasks: CreateCycleCountTaskInput[]
}

export interface RecordPhysicalCountRequest {
  countedQuantity: number
  remark?: string | null
}

export interface CountSheetLineDto {
  taskId: string
  productId: string
  lotNumber?: string | null
  batchNumber?: string | null
  status: string
}

export interface CountSheetDto {
  cycleCountPlanId: string
  code: string
  warehouseId: string
  planDate: string
  lines: CountSheetLineDto[]
}

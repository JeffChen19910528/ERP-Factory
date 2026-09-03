/** Mirrors ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos (backend is the source of truth). */
export type WarehouseTaskType = 'PutAway' | 'Picking' | 'Movement' | 'Replenishment'
export type WarehouseTaskPriority = 'Low' | 'Medium' | 'High' | 'Urgent'
export type WarehouseTaskStatus = 'Pending' | 'Assigned' | 'InProgress' | 'Completed' | 'Cancelled'

export interface WarehouseTaskDto {
  id: string
  taskType: WarehouseTaskType
  warehouseId: string
  productId: string
  quantity: number
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string | null
  sourceBinId?: string | null
  destinationBinId?: string | null
  priority: WarehouseTaskPriority
  status: WarehouseTaskStatus
  assignedToUserId?: string | null
  assignedToUserName?: string | null
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  remark?: string | null
}

export interface WarehouseTaskHistoryEntryDto {
  id: string
  eventType: string
  description: string
  occurredAt: string
}

export interface CreateWarehouseTaskRequest {
  taskType: WarehouseTaskType
  warehouseId: string
  productId: string
  quantity: number
  lotNumber?: string | null
  batchNumber?: string | null
  serialNumbers?: string | null
  sourceBinId?: string | null
  destinationBinId?: string | null
  priority: WarehouseTaskPriority
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  remark?: string | null
}

export const WAREHOUSE_TASK_TYPES: WarehouseTaskType[] = ['PutAway', 'Picking', 'Movement', 'Replenishment']
export const WAREHOUSE_TASK_PRIORITIES: WarehouseTaskPriority[] = ['Low', 'Medium', 'High', 'Urgent']

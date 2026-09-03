/** Mirrors ERP.Modules.Purchase.Application.PurchaseRequests.Dtos (backend is the source of truth). */
export type PurchaseRequestPriority = 'Low' | 'Medium' | 'High' | 'Urgent'

export interface PurchaseRequestLineInput {
  productId: string
  description?: string | null
  quantity: number
  warehouseId: string
  remark?: string | null
}

export interface PurchaseRequestLineDto extends PurchaseRequestLineInput {
  id: string
}

export interface PurchaseRequestDto {
  id: string
  code: string
  departmentId: string
  requestedBy: string
  requestedByName: string
  priority: PurchaseRequestPriority
  requiredDate: string
  costCenter?: string | null
  budgetReference?: string | null
  remark?: string | null
  status: string
  workflowInstanceId?: string | null
  lines: PurchaseRequestLineDto[]
}

export interface CreatePurchaseRequestRequest {
  code: string
  departmentId: string
  priority: PurchaseRequestPriority
  requiredDate: string
  costCenter?: string | null
  budgetReference?: string | null
  remark?: string | null
  lines: PurchaseRequestLineInput[]
}

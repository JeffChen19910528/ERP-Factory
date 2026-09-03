/** Mirrors ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos (backend is the source of truth). */
export interface ApprovalStepDto {
  id: string
  stepNumber: number
  level: number
  approverRole: string
  status: string
  assignedApproverId?: string | null
  decidedByApproverId?: string | null
  dueAt?: string | null
}

export interface ApprovalHistoryEntryDto {
  id: string
  stepNumber?: number | null
  approverId: string
  decision: string
  reason?: string | null
  decidedAt: string
  previousStatus: string
  newStatus: string
}

export interface SalesOrderApprovalDto {
  id: string
  salesOrderId: string
  status: string
  currentLevel: number
  workflowInstanceId?: string | null
  steps: ApprovalStepDto[]
  history: ApprovalHistoryEntryDto[]
}

export interface PendingApprovalSummaryDto {
  salesOrderApprovalId: string
  salesOrderId: string
  salesOrderCode: string
  totalAmount: number
  currentLevel: number
  currentLevelApproverRoles: string[]
  submittedAt: string
}

export interface ApprovalDashboardDto {
  pendingCount: number
  approvedCount: number
  rejectedCount: number
  recalledCount: number
  pendingTotalAmount: number
  averageApprovalHours?: number | null
}

import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { ApprovalDashboardDto, ApprovalHistoryEntryDto, PendingApprovalSummaryDto, SalesOrderApprovalDto } from './types'

const orderApprovalUrl = (salesOrderId: string) => `/api/v1/sales/orders/${salesOrderId}/approval`

export const approvalsApi = {
  async getStatus(salesOrderId: string): Promise<SalesOrderApprovalDto> {
    const response = await http.get<ApiResponse<SalesOrderApprovalDto>>(`${orderApprovalUrl(salesOrderId)}/status`)
    return response.data.data
  },

  async getHistory(salesOrderId: string): Promise<ApprovalHistoryEntryDto[]> {
    const response = await http.get<ApiResponse<ApprovalHistoryEntryDto[]>>(`${orderApprovalUrl(salesOrderId)}/history`)
    return response.data.data
  },

  async approve(salesOrderId: string, stepNumber: number | null, comment?: string): Promise<void> {
    await http.post(`${orderApprovalUrl(salesOrderId)}/approve`, { stepNumber, comment })
  },

  async reject(salesOrderId: string, stepNumber: number | null, reason: string): Promise<void> {
    await http.post(`${orderApprovalUrl(salesOrderId)}/reject`, { stepNumber, reason })
  },

  async recall(salesOrderId: string): Promise<void> {
    await http.post(`${orderApprovalUrl(salesOrderId)}/recall`)
  },

  async delegate(salesOrderId: string, stepNumber: number | null, toApproverId: string): Promise<void> {
    await http.post(`${orderApprovalUrl(salesOrderId)}/delegate`, { stepNumber, toApproverId })
  },

  async escalate(salesOrderId: string, stepNumber: number | null, reason?: string): Promise<void> {
    await http.post(`${orderApprovalUrl(salesOrderId)}/escalate`, { stepNumber, reason })
  },

  async override(salesOrderId: string, approved: boolean, reason: string): Promise<void> {
    await http.post(`${orderApprovalUrl(salesOrderId)}/override`, { approved, reason })
  },

  async searchPending(page = 1, pageSize = 20): Promise<PagedResult<PendingApprovalSummaryDto>> {
    const response = await http.get<ApiResponse<PagedResult<PendingApprovalSummaryDto>>>('/api/v1/sales/approvals/pending', {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async getDashboard(): Promise<ApprovalDashboardDto> {
    const response = await http.get<ApiResponse<ApprovalDashboardDto>>('/api/v1/sales/approvals/dashboard')
    return response.data.data
  }
}

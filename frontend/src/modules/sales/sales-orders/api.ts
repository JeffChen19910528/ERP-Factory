import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateSalesOrderRequest, SalesOrderDto, SalesOrderLineInput } from './types'

const BASE_URL = '/api/v1/sales/orders'

export const salesOrdersApi = {
  async search(page = 1, pageSize = 20, keyword?: string, status?: string): Promise<PagedResult<SalesOrderDto>> {
    const response = await http.get<ApiResponse<PagedResult<SalesOrderDto>>>(BASE_URL, {
      params: { page, pageSize, keyword, status: status || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<SalesOrderDto> {
    const response = await http.get<ApiResponse<SalesOrderDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateSalesOrderRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async addLine(id: string, line: SalesOrderLineInput): Promise<void> {
    await http.post(`${BASE_URL}/${id}/lines`, { line })
  },

  /** Returns the SalesOrderApproval id (backend: SubmitSalesOrderForApprovalCommand) - see
   * modules/sales/approvals for the rest of the approval flow. */
  async submit(id: string): Promise<string> {
    const response = await http.patch<ApiResponse<string>>(`${BASE_URL}/${id}/submit`)
    return response.data.data
  },

  async recall(id: string): Promise<void> {
    await http.post(`/api/v1/sales/orders/${id}/approval/recall`)
  },

  async cancel(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/cancel`)
  },

  async close(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/close`)
  }
}

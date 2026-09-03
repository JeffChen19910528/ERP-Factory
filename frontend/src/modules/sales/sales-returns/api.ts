import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateSalesReturnRequest, SalesReturnDashboardDto, SalesReturnDto } from './types'

const BASE_URL = '/api/v1/sales/returns'

export const salesReturnsApi = {
  async search(page = 1, pageSize = 20, keyword?: string): Promise<PagedResult<SalesReturnDto>> {
    const response = await http.get<ApiResponse<PagedResult<SalesReturnDto>>>(BASE_URL, {
      params: { page, pageSize, keyword: keyword || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<SalesReturnDto> {
    const response = await http.get<ApiResponse<SalesReturnDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getDashboard(): Promise<SalesReturnDashboardDto> {
    const response = await http.get<ApiResponse<SalesReturnDashboardDto>>(`${BASE_URL}/dashboard`)
    return response.data.data
  },

  async create(request: CreateSalesReturnRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/submit`)
  },

  async cancel(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/cancel`)
  }
}

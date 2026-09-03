import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreatePurchaseRequestRequest, PurchaseRequestDto } from './types'

const BASE_URL = '/api/v1/purchase/purchase-requests'

export const purchaseRequestsApi = {
  async search(page = 1, pageSize = 20, keyword?: string): Promise<PagedResult<PurchaseRequestDto>> {
    const response = await http.get<ApiResponse<PagedResult<PurchaseRequestDto>>>(BASE_URL, {
      params: { page, pageSize, keyword }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PurchaseRequestDto> {
    const response = await http.get<ApiResponse<PurchaseRequestDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreatePurchaseRequestRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

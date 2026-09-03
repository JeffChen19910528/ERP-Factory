import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateRfqRequest, ReviseRfqRequest, RfqDto } from './types'

const BASE_URL = '/api/v1/purchase/rfqs'

export const rfqsApi = {
  async search(page = 1, pageSize = 20, keyword?: string): Promise<PagedResult<RfqDto>> {
    const response = await http.get<ApiResponse<PagedResult<RfqDto>>>(BASE_URL, {
      params: { page, pageSize, keyword }
    })
    return response.data.data
  },

  async getById(id: string): Promise<RfqDto> {
    const response = await http.get<ApiResponse<RfqDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateRfqRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async inviteSupplier(id: string, supplierId: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/suppliers`, { supplierId })
  },

  async removeSupplier(id: string, supplierId: string): Promise<void> {
    await http.delete(`${BASE_URL}/${id}/suppliers/${supplierId}`)
  },

  async send(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/send`)
  },

  async close(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/close`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  },

  async revise(id: string, request: ReviseRfqRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/revise`, request)
    return response.data.data
  }
}

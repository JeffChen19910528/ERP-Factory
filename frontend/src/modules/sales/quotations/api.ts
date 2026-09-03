import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateQuotationRequest, QuotationDto } from './types'

const BASE_URL = '/api/v1/sales/quotations'

export const quotationsApi = {
  async search(page = 1, pageSize = 20, keyword?: string): Promise<PagedResult<QuotationDto>> {
    const response = await http.get<ApiResponse<PagedResult<QuotationDto>>>(BASE_URL, {
      params: { page, pageSize, keyword }
    })
    return response.data.data
  },

  async getById(id: string): Promise<QuotationDto> {
    const response = await http.get<ApiResponse<QuotationDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateQuotationRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/submit`)
  },

  async cancel(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/cancel`)
  },

  async convert(id: string, deliveryDate: string): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/convert`, { deliveryDate })
    return response.data.data
  }
}

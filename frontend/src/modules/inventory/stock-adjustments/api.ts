import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateStockAdjustmentRequest, StockAdjustmentDto } from './types'

const BASE_URL = '/api/v1/inventory/stock-adjustments'

export const stockAdjustmentsApi = {
  async search(page = 1, pageSize = 20): Promise<PagedResult<StockAdjustmentDto>> {
    const response = await http.get<ApiResponse<PagedResult<StockAdjustmentDto>>>(BASE_URL, {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async getById(id: string): Promise<StockAdjustmentDto> {
    const response = await http.get<ApiResponse<StockAdjustmentDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateStockAdjustmentRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

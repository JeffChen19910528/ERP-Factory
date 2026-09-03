import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateStockTransferRequest, StockTransferDto } from './types'

const BASE_URL = '/api/v1/inventory/stock-transfers'

export const stockTransfersApi = {
  async search(page = 1, pageSize = 20): Promise<PagedResult<StockTransferDto>> {
    const response = await http.get<ApiResponse<PagedResult<StockTransferDto>>>(BASE_URL, {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async getById(id: string): Promise<StockTransferDto> {
    const response = await http.get<ApiResponse<StockTransferDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateStockTransferRequest): Promise<string> {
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

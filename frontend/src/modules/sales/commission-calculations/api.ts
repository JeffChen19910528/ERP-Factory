import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CommissionCalculationDto } from './types'

const BASE_URL = '/api/v1/sales/commission-calculations'

export const commissionCalculationsApi = {
  async search(
    page = 1,
    pageSize = 20,
    status?: string,
    salespersonId?: string,
    salesOrderId?: string
  ): Promise<PagedResult<CommissionCalculationDto>> {
    const response = await http.get<ApiResponse<PagedResult<CommissionCalculationDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        status: status || undefined,
        salespersonId: salespersonId || undefined,
        salesOrderId: salesOrderId || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CommissionCalculationDto> {
    const response = await http.get<ApiResponse<CommissionCalculationDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async approve(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/approve`)
  },

  async reject(id: string, reason: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/reject`, { reason })
  },

  async settle(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/settle`)
  },

  async void(id: string, reason: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/void`, { reason })
  }
}

import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CommissionPlanDto, CreateCommissionPlanRequest, UpdateCommissionPlanRequest } from './types'

const BASE_URL = '/api/v1/sales/commission-plans'

export const commissionPlansApi = {
  async search(page = 1, pageSize = 20, status?: string, code?: string): Promise<PagedResult<CommissionPlanDto>> {
    const response = await http.get<ApiResponse<PagedResult<CommissionPlanDto>>>(BASE_URL, {
      params: { page, pageSize, status: status || undefined, code: code || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CommissionPlanDto> {
    const response = await http.get<ApiResponse<CommissionPlanDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateCommissionPlanRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateCommissionPlanRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async activate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/deactivate`)
  },

  async expire(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/expire`)
  },

  async archive(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/archive`)
  },

  async createNewVersion(id: string): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/new-version`)
    return response.data.data
  }
}

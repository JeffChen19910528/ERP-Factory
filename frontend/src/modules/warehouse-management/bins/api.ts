import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { BinAvailabilityDto, BinDto, CreateBinRequest, UpdateBinRequest } from './types'

const BASE_URL = '/api/v1/warehouse-management/bins'

export const binsApi = {
  async search(page = 1, pageSize = 20): Promise<PagedResult<BinDto>> {
    const response = await http.get<ApiResponse<PagedResult<BinDto>>>(BASE_URL, {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async getById(id: string): Promise<BinDto> {
    const response = await http.get<ApiResponse<BinDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getAvailability(id: string): Promise<BinAvailabilityDto> {
    const response = await http.get<ApiResponse<BinAvailabilityDto>>(`${BASE_URL}/${id}/availability`)
    return response.data.data
  },

  async create(request: CreateBinRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateBinRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async activate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/activate`)
  },

  async block(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/block`)
  },

  async setUnderMaintenance(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/maintenance`)
  },

  async markFull(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/mark-full`)
  },

  async deactivate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/deactivate`)
  },

  async remove(id: string): Promise<void> {
    await http.delete(`${BASE_URL}/${id}`)
  }
}

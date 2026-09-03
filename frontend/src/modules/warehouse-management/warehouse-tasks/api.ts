import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateWarehouseTaskRequest, WarehouseTaskDto, WarehouseTaskHistoryEntryDto, WarehouseTaskPriority } from './types'

const BASE_URL = '/api/v1/warehouse-management/warehouse-tasks'

export const warehouseTasksApi = {
  async search(page = 1, pageSize = 20): Promise<PagedResult<WarehouseTaskDto>> {
    const response = await http.get<ApiResponse<PagedResult<WarehouseTaskDto>>>(BASE_URL, {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async getById(id: string): Promise<WarehouseTaskDto> {
    const response = await http.get<ApiResponse<WarehouseTaskDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getHistory(id: string): Promise<WarehouseTaskHistoryEntryDto[]> {
    const response = await http.get<ApiResponse<WarehouseTaskHistoryEntryDto[]>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async create(request: CreateWarehouseTaskRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async assign(id: string, assignedToUserId: string, assignedToUserName: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/assign`, { assignedToUserId, assignedToUserName })
  },

  async changePriority(id: string, priority: WarehouseTaskPriority): Promise<void> {
    await http.post(`${BASE_URL}/${id}/priority`, { priority })
  },

  async start(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/start`)
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CountSheetDto,
  CreateCycleCountPlanRequest,
  CycleCountPlanDto,
  RecordPhysicalCountRequest
} from './types'

const BASE_URL = '/api/v1/inventory/cycle-count-plans'

export const cycleCountPlansApi = {
  async search(page = 1, pageSize = 20, warehouseId?: string): Promise<PagedResult<CycleCountPlanDto>> {
    const response = await http.get<ApiResponse<PagedResult<CycleCountPlanDto>>>(BASE_URL, {
      params: { page, pageSize, warehouseId }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CycleCountPlanDto> {
    const response = await http.get<ApiResponse<CycleCountPlanDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getCountSheet(id: string): Promise<CountSheetDto> {
    const response = await http.get<ApiResponse<CountSheetDto>>(`${BASE_URL}/${id}/count-sheet`)
    return response.data.data
  },

  async create(request: CreateCycleCountPlanRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async recordPhysicalCount(id: string, taskId: string, request: RecordPhysicalCountRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/tasks/${taskId}/count`, request)
  },

  async requestRecount(id: string, taskId: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/tasks/${taskId}/recount`)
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

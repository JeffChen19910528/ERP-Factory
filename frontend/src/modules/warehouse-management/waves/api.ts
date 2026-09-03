import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  ChangeWavePriorityRequest,
  CreateWaveRequest,
  GenerateWaveRequest,
  WaveConsolidatedLineDto,
  WaveDto,
  WaveHistoryEntryDto,
  WaveRouteLineDto,
  WaveStatus,
  WaveZoneGroupDto
} from './types'

const BASE_URL = '/api/v1/warehouse-management/waves'

export const wavesApi = {
  async search(page = 1, pageSize = 20, status?: WaveStatus): Promise<PagedResult<WaveDto>> {
    const response = await http.get<ApiResponse<PagedResult<WaveDto>>>(BASE_URL, {
      params: { page, pageSize, status }
    })
    return response.data.data
  },

  async getById(id: string): Promise<WaveDto> {
    const response = await http.get<ApiResponse<WaveDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getConsolidatedLines(id: string): Promise<WaveConsolidatedLineDto[]> {
    const response = await http.get<ApiResponse<WaveConsolidatedLineDto[]>>(`${BASE_URL}/${id}/consolidated-lines`)
    return response.data.data
  },

  async getZonePickView(id: string): Promise<WaveZoneGroupDto[]> {
    const response = await http.get<ApiResponse<WaveZoneGroupDto[]>>(`${BASE_URL}/${id}/zone-pick-view`)
    return response.data.data
  },

  async getRoute(id: string): Promise<WaveRouteLineDto[]> {
    const response = await http.get<ApiResponse<WaveRouteLineDto[]>>(`${BASE_URL}/${id}/route`)
    return response.data.data
  },

  async getHistory(id: string): Promise<WaveHistoryEntryDto[]> {
    const response = await http.get<ApiResponse<WaveHistoryEntryDto[]>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async create(request: CreateWaveRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async generate(request: GenerateWaveRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/generate`, request)
    return response.data.data
  },

  async changePriority(id: string, request: ChangeWavePriorityRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/priority`, request)
  },

  async release(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/release`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

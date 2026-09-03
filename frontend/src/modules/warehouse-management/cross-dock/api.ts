import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  ConfirmCrossDockDestinationBinRequest,
  ConfirmCrossDockItemRequest,
  ConfirmCrossDockSourceBinRequest,
  CreateCrossDockTaskRequest,
  CrossDockHistoryEntryDto,
  CrossDockTaskDto,
  CrossDockTaskStatus
} from './types'

const BASE_URL = '/api/v1/warehouse-management/cross-dock-tasks'

export const crossDockTasksApi = {
  async search(page = 1, pageSize = 20, status?: CrossDockTaskStatus): Promise<PagedResult<CrossDockTaskDto>> {
    const response = await http.get<ApiResponse<PagedResult<CrossDockTaskDto>>>(BASE_URL, {
      params: { page, pageSize, status }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CrossDockTaskDto> {
    const response = await http.get<ApiResponse<CrossDockTaskDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getHistory(id: string): Promise<CrossDockHistoryEntryDto[]> {
    const response = await http.get<ApiResponse<CrossDockHistoryEntryDto[]>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async create(request: CreateCrossDockTaskRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async confirmSourceBin(id: string, request: ConfirmCrossDockSourceBinRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/confirm-source-bin`, request)
  },

  async confirmItem(id: string, request: ConfirmCrossDockItemRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/confirm-item`, request)
  },

  async confirmDestinationBin(id: string, request: ConfirmCrossDockDestinationBinRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/confirm-destination-bin`, request)
  },

  async resolveException(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/resolve-exception`)
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

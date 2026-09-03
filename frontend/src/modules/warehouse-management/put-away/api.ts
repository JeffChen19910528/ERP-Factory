import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { ConfirmPutAwayBinRequest, ConfirmPutAwayItemRequest, CreatePutAwayTaskRequest, PutAwayTaskDto, PutAwayTaskStatus } from './types'

const BASE_URL = '/api/v1/warehouse-management/put-away-tasks'

export const putAwayTasksApi = {
  async search(page = 1, pageSize = 20, status?: PutAwayTaskStatus): Promise<PagedResult<PutAwayTaskDto>> {
    const response = await http.get<ApiResponse<PagedResult<PutAwayTaskDto>>>(BASE_URL, {
      params: { page, pageSize, status }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PutAwayTaskDto> {
    const response = await http.get<ApiResponse<PutAwayTaskDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreatePutAwayTaskRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async confirmBin(id: string, request: ConfirmPutAwayBinRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/confirm-bin`, request)
  },

  async confirmItem(id: string, request: ConfirmPutAwayItemRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/confirm-item`, request)
  },

  async resolveException(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/resolve-exception`)
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  }
}

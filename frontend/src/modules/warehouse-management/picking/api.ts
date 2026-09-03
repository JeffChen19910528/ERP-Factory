import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  ConfirmPickListLineRequest,
  CreatePickListRequest,
  PickListDto,
  PickListStatus,
  ReportPickExceptionRequest,
  ShortPickPickListLineRequest
} from './types'

const BASE_URL = '/api/v1/warehouse-management/pick-lists'

export const pickListsApi = {
  async search(page = 1, pageSize = 20, status?: PickListStatus): Promise<PagedResult<PickListDto>> {
    const response = await http.get<ApiResponse<PagedResult<PickListDto>>>(BASE_URL, {
      params: { page, pageSize, status }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PickListDto> {
    const response = await http.get<ApiResponse<PickListDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreatePickListRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async confirmLine(id: string, lineId: string, request: ConfirmPickListLineRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/lines/${lineId}/confirm`, request)
  },

  async shortPickLine(id: string, lineId: string, request: ShortPickPickListLineRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/lines/${lineId}/short-pick`, request)
  },

  async reportException(id: string, lineId: string, request: ReportPickExceptionRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/lines/${lineId}/report-exception`, request)
  },

  async resolveException(id: string, lineId: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/lines/${lineId}/resolve-exception`)
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

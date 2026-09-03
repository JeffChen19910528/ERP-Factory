import { http, type ApiResponse, type PagedResult } from '../../../../api/http'
import type { CreateReportDefinitionRequest, ReportDefinitionDto, UpdateReportDefinitionRequest } from './types'

const BASE_URL = '/api/v1/core/report-definitions'

export const reportDefinitionsApi = {
  async search(page = 1, pageSize = 20, status?: string, code?: string): Promise<PagedResult<ReportDefinitionDto>> {
    const response = await http.get<ApiResponse<PagedResult<ReportDefinitionDto>>>(BASE_URL, {
      params: { page, pageSize, status: status || undefined, code: code || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<ReportDefinitionDto> {
    const response = await http.get<ApiResponse<ReportDefinitionDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateReportDefinitionRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateReportDefinitionRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async activate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/deactivate`)
  },

  async archive(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/archive`)
  }
}

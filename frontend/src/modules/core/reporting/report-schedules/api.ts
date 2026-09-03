import { http, type ApiResponse, type PagedResult } from '../../../../api/http'
import type { CreateReportScheduleRequest, ReportScheduleDto } from './types'

const BASE_URL = '/api/v1/core/report-schedules'

export const reportSchedulesApi = {
  async search(page = 1, pageSize = 20, reportDefinitionId?: string): Promise<PagedResult<ReportScheduleDto>> {
    const response = await http.get<ApiResponse<PagedResult<ReportScheduleDto>>>(BASE_URL, {
      params: { page, pageSize, reportDefinitionId: reportDefinitionId || undefined }
    })
    return response.data.data
  },

  async create(request: CreateReportScheduleRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async remove(id: string): Promise<void> {
    await http.delete(`${BASE_URL}/${id}`)
  }
}

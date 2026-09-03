import { http, type ApiResponse, type PagedResult } from '../../../../api/http'
import type { ReportExecutionDto, ReportOutputFormat } from './types'

const BASE_URL = '/api/v1/core/report-executions'

export const reportExecutionsApi = {
  async search(page = 1, pageSize = 20, reportDefinitionId?: string, status?: string): Promise<PagedResult<ReportExecutionDto>> {
    const response = await http.get<ApiResponse<PagedResult<ReportExecutionDto>>>(BASE_URL, {
      params: { page, pageSize, reportDefinitionId: reportDefinitionId || undefined, status: status || undefined }
    })
    return response.data.data
  },

  async getStatus(id: string): Promise<ReportExecutionDto> {
    const response = await http.get<ApiResponse<ReportExecutionDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  downloadUrl(id: string): string {
    return `${BASE_URL}/${id}/download`
  },

  /** Synchronous run - returns the exported file as a Blob for small/interactive reports. */
  async run(reportDefinitionId: string, parameters: Record<string, string>, outputFormat: ReportOutputFormat): Promise<Blob> {
    const response = await http.post(`${BASE_URL}/${reportDefinitionId}/run`, { parameters, outputFormat }, { responseType: 'blob' })
    return response.data as Blob
  },

  /** Queues the run via Hangfire and returns the execution id immediately for polling. */
  async runAsync(reportDefinitionId: string, parameters: Record<string, string>, outputFormat: ReportOutputFormat): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${reportDefinitionId}/run-async`, { parameters, outputFormat })
    return response.data.data
  }
}

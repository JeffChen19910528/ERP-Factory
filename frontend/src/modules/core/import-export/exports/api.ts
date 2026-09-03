import { http, type ApiResponse } from '../../../../api/http'
import type { ExportBatchDto, ExportFileFormat } from './types'

const BASE_URL = '/api/v1/core/exports'

export const exportsApi = {
  /** Synchronous run - returns the exported file as a Blob for small/interactive exports. */
  async run(entityKey: string, parameters: Record<string, string>, format: ExportFileFormat): Promise<Blob> {
    const response = await http.post(`${BASE_URL}/run`, { entityKey, parameters, format }, { responseType: 'blob' })
    return response.data as Blob
  },

  /** Queues the export via Hangfire and returns the batch id immediately for polling. */
  async runAsync(entityKey: string, parameters: Record<string, string>, format: ExportFileFormat): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/run-async`, { entityKey, parameters, format })
    return response.data.data
  },

  async getById(id: string): Promise<ExportBatchDto> {
    const response = await http.get<ApiResponse<ExportBatchDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  downloadUrl(id: string): string {
    return `${BASE_URL}/${id}/download`
  }
}

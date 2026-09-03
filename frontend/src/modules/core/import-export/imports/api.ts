import { http, type ApiResponse } from '../../../../api/http'
import type { ImportBatchDto, ImportFileFormat, ImportValidationReportDto } from './types'

const BASE_URL = '/api/v1/core/imports'

export const importsApi = {
  async upload(entityKey: string, format: ImportFileFormat, file: File): Promise<string> {
    const formData = new FormData()
    formData.append('EntityKey', entityKey)
    formData.append('Format', format)
    formData.append('File', file)

    const response = await http.post<ApiResponse<string>>(BASE_URL, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    })
    return response.data.data
  },

  async getById(id: string): Promise<ImportBatchDto> {
    const response = await http.get<ApiResponse<ImportBatchDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async validate(id: string): Promise<ImportValidationReportDto> {
    const response = await http.post<ApiResponse<ImportValidationReportDto>>(`${BASE_URL}/${id}/validate`)
    return response.data.data
  },

  async commit(id: string): Promise<ImportBatchDto> {
    const response = await http.post<ApiResponse<ImportBatchDto>>(`${BASE_URL}/${id}/commit`)
    return response.data.data
  },

  async rollback(id: string): Promise<ImportBatchDto> {
    const response = await http.post<ApiResponse<ImportBatchDto>>(`${BASE_URL}/${id}/rollback`)
    return response.data.data
  },

  errorReportUrl(id: string, format: 'Csv' | 'Excel' = 'Csv'): string {
    return `${BASE_URL}/${id}/error-report?format=${format}`
  }
}

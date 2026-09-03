import { http, type ApiResponse, type PagedResult } from '../../../../api/http'
import type { BarcodeTemplateDto, CreateBarcodeTemplateRequest } from './types'

const BASE_URL = '/api/v1/barcode/templates'

export const barcodeTemplatesApi = {
  async search(page = 1, pageSize = 20): Promise<PagedResult<BarcodeTemplateDto>> {
    const response = await http.get<ApiResponse<PagedResult<BarcodeTemplateDto>>>(BASE_URL, {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async getById(id: string): Promise<BarcodeTemplateDto> {
    const response = await http.get<ApiResponse<BarcodeTemplateDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateBarcodeTemplateRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async activate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/deactivate`)
  },

  async remove(id: string): Promise<void> {
    await http.delete(`${BASE_URL}/${id}`)
  }
}

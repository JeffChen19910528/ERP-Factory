import { http, type ApiResponse, type PagedResult } from '../../../../api/http'
import type { BarcodeDefinitionDto, CreateBarcodeDefinitionRequest } from './types'

const BASE_URL = '/api/v1/barcode/definitions'

export const barcodeDefinitionsApi = {
  async search(page = 1, pageSize = 20): Promise<PagedResult<BarcodeDefinitionDto>> {
    const response = await http.get<ApiResponse<PagedResult<BarcodeDefinitionDto>>>(BASE_URL, {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async create(request: CreateBarcodeDefinitionRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async setDefault(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/set-default`)
  },

  async clearDefault(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/clear-default`)
  },

  async remove(id: string): Promise<void> {
    await http.delete(`${BASE_URL}/${id}`)
  }
}

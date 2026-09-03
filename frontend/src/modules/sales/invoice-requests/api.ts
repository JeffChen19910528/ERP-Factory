import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateInvoiceRequestRequest, InvoiceRequestDto } from './types'

const BASE_URL = '/api/v1/sales/invoice-requests'

export const invoiceRequestsApi = {
  async search(page = 1, pageSize = 20, keyword?: string, status?: string, customerId?: string): Promise<PagedResult<InvoiceRequestDto>> {
    const response = await http.get<ApiResponse<PagedResult<InvoiceRequestDto>>>(BASE_URL, {
      params: { page, pageSize, keyword: keyword || undefined, status: status || undefined, customerId: customerId || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<InvoiceRequestDto> {
    const response = await http.get<ApiResponse<InvoiceRequestDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateInvoiceRequestRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/submit`)
  },

  async cancel(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/cancel`)
  }
}

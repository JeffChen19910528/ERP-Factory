import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateCustomerNoteRequest, CustomerNoteDto } from './types'

const BASE_URL = '/api/v1/finance/customer-notes'

export interface SearchCustomerNotesFilters {
  customerInvoiceId?: string | null
  noteType?: string | null
  status?: string | null
}

export const customerNotesApi = {
  async search(page = 1, pageSize = 20, filters: SearchCustomerNotesFilters = {}): Promise<PagedResult<CustomerNoteDto>> {
    const response = await http.get<ApiResponse<PagedResult<CustomerNoteDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        customerInvoiceId: filters.customerInvoiceId || undefined,
        noteType: filters.noteType || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CustomerNoteDto> {
    const response = await http.get<ApiResponse<CustomerNoteDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateCustomerNoteRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  }
}

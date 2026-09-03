import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateSupplierNoteRequest, SupplierNoteDto } from './types'

const BASE_URL = '/api/v1/finance/supplier-notes'

export interface SearchSupplierNotesFilters {
  supplierInvoiceId?: string | null
  noteType?: string | null
  status?: string | null
}

export const supplierNotesApi = {
  async search(page = 1, pageSize = 20, filters: SearchSupplierNotesFilters = {}): Promise<PagedResult<SupplierNoteDto>> {
    const response = await http.get<ApiResponse<PagedResult<SupplierNoteDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        supplierInvoiceId: filters.supplierInvoiceId || undefined,
        noteType: filters.noteType || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<SupplierNoteDto> {
    const response = await http.get<ApiResponse<SupplierNoteDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateSupplierNoteRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  }
}

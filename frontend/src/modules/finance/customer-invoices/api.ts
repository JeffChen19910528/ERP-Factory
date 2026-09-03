import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateCustomerInvoiceRequest, CustomerInvoiceDto, RecordCustomerInvoiceCollectionRequest } from './types'

const BASE_URL = '/api/v1/finance/customer-invoices'

export interface SearchCustomerInvoicesFilters {
  customerId?: string | null
  status?: string | null
  collectionStatus?: string | null
}

export const customerInvoicesApi = {
  async search(page = 1, pageSize = 20, filters: SearchCustomerInvoicesFilters = {}): Promise<PagedResult<CustomerInvoiceDto>> {
    const response = await http.get<ApiResponse<PagedResult<CustomerInvoiceDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        customerId: filters.customerId || undefined,
        status: filters.status || undefined,
        collectionStatus: filters.collectionStatus || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CustomerInvoiceDto> {
    const response = await http.get<ApiResponse<CustomerInvoiceDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateCustomerInvoiceRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async recordCollection(id: string, request: RecordCustomerInvoiceCollectionRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/record-collection`, request)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

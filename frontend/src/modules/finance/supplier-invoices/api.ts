import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateSupplierInvoiceRequest, RecordSupplierInvoicePaymentRequest, SupplierInvoiceDto } from './types'

const BASE_URL = '/api/v1/finance/supplier-invoices'

export interface SearchSupplierInvoicesFilters {
  supplierId?: string | null
  status?: string | null
  paymentStatus?: string | null
}

export const supplierInvoicesApi = {
  async search(page = 1, pageSize = 20, filters: SearchSupplierInvoicesFilters = {}): Promise<PagedResult<SupplierInvoiceDto>> {
    const response = await http.get<ApiResponse<PagedResult<SupplierInvoiceDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        supplierId: filters.supplierId || undefined,
        status: filters.status || undefined,
        paymentStatus: filters.paymentStatus || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<SupplierInvoiceDto> {
    const response = await http.get<ApiResponse<SupplierInvoiceDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateSupplierInvoiceRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async recordPayment(id: string, request: RecordSupplierInvoicePaymentRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/record-payment`, request)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  }
}

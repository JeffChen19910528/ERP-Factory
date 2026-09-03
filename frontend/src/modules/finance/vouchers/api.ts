import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateVoucherRequest, ReverseVoucherRequest, VoucherDto } from './types'

const BASE_URL = '/api/v1/finance/vouchers'

export interface SearchVouchersFilters {
  fiscalPeriodId?: string | null
  voucherType?: string | null
  status?: string | null
}

export const vouchersApi = {
  async search(page = 1, pageSize = 20, filters: SearchVouchersFilters = {}): Promise<PagedResult<VoucherDto>> {
    const response = await http.get<ApiResponse<PagedResult<VoucherDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        fiscalPeriodId: filters.fiscalPeriodId || undefined,
        voucherType: filters.voucherType || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<VoucherDto> {
    const response = await http.get<ApiResponse<VoucherDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateVoucherRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async reverse(id: string, request: ReverseVoucherRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/reverse`, request)
    return response.data.data
  }
}

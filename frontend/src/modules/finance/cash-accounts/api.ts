import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CashAccountDto, CashBalanceDto, CreateCashAccountRequest, UpdateCashAccountRequest } from './types'

const BASE_URL = '/api/v1/finance/cash-accounts'

export interface SearchCashAccountsFilters {
  cashAccountType?: string | null
  status?: string | null
}

export const cashAccountsApi = {
  async search(page = 1, pageSize = 20, filters: SearchCashAccountsFilters = {}): Promise<PagedResult<CashAccountDto>> {
    const response = await http.get<ApiResponse<PagedResult<CashAccountDto>>>(BASE_URL, {
      params: { page, pageSize, cashAccountType: filters.cashAccountType || undefined, status: filters.status || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CashAccountDto> {
    const response = await http.get<ApiResponse<CashAccountDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getBalance(id: string): Promise<CashBalanceDto> {
    const response = await http.get<ApiResponse<CashBalanceDto>>(`${BASE_URL}/${id}/balance`)
    return response.data.data
  },

  async create(request: CreateCashAccountRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateCashAccountRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async activate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/deactivate`)
  },

  async close(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/close`)
  }
}

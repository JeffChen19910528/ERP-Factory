import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { BankAccountDto, BankBalanceDto, CreateBankAccountRequest, UpdateBankAccountRequest } from './types'

const BASE_URL = '/api/v1/finance/bank-accounts'

export interface SearchBankAccountsFilters {
  status?: string | null
}

export const bankAccountsApi = {
  async search(page = 1, pageSize = 20, filters: SearchBankAccountsFilters = {}): Promise<PagedResult<BankAccountDto>> {
    const response = await http.get<ApiResponse<PagedResult<BankAccountDto>>>(BASE_URL, {
      params: { page, pageSize, status: filters.status || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<BankAccountDto> {
    const response = await http.get<ApiResponse<BankAccountDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getBalance(id: string): Promise<BankBalanceDto> {
    const response = await http.get<ApiResponse<BankBalanceDto>>(`${BASE_URL}/${id}/balance`)
    return response.data.data
  },

  async create(request: CreateBankAccountRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateBankAccountRequest): Promise<void> {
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

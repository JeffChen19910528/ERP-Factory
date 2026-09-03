import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  AccountCategory,
  AccountDto,
  AccountGroup,
  AccountStatus,
  AccountTreeNodeDto,
  AccountType,
  CreateAccountRequest,
  ReparentAccountRequest,
  UpdateAccountRequest
} from './types'

const BASE_URL = '/api/v1/finance/accounts'

export interface SearchAccountsFilters {
  parentAccountId?: string | null
  accountGroup?: AccountGroup | null
  accountCategory?: AccountCategory | null
  accountType?: AccountType | null
  status?: AccountStatus | null
}

export const accountsApi = {
  async search(page = 1, pageSize = 20, filters: SearchAccountsFilters = {}): Promise<PagedResult<AccountDto>> {
    const response = await http.get<ApiResponse<PagedResult<AccountDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        parentAccountId: filters.parentAccountId,
        accountGroup: filters.accountGroup,
        accountCategory: filters.accountCategory,
        accountType: filters.accountType,
        status: filters.status
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<AccountDto> {
    const response = await http.get<ApiResponse<AccountDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getTree(rootAccountId?: string | null): Promise<AccountTreeNodeDto[]> {
    const response = await http.get<ApiResponse<AccountTreeNodeDto[]>>(`${BASE_URL}/tree`, {
      params: { rootAccountId }
    })
    return response.data.data
  },

  async create(request: CreateAccountRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateAccountRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async reparent(id: string, request: ReparentAccountRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/reparent`, request)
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

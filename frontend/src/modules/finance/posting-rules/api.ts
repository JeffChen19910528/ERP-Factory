import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreatePostingRuleRequest, PostingRuleDto, UpdatePostingRuleRequest } from './types'

const BASE_URL = '/api/v1/finance/posting-rules'

export const postingRulesApi = {
  async search(page = 1, pageSize = 20, isActive?: boolean | null): Promise<PagedResult<PostingRuleDto>> {
    const response = await http.get<ApiResponse<PagedResult<PostingRuleDto>>>(BASE_URL, {
      params: { page, pageSize, isActive: isActive ?? undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PostingRuleDto> {
    const response = await http.get<ApiResponse<PostingRuleDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreatePostingRuleRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdatePostingRuleRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async deactivate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/deactivate`)
  }
}

import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreatePromotionRequest, PromotionDto, UpdatePromotionRequest } from './types'

const BASE_URL = '/api/v1/sales/promotions'

export const promotionsApi = {
  async search(
    page = 1,
    pageSize = 20,
    status?: string,
    code?: string,
    promotionType?: string
  ): Promise<PagedResult<PromotionDto>> {
    const response = await http.get<ApiResponse<PagedResult<PromotionDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        status: status || undefined,
        code: code || undefined,
        promotionType: promotionType || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PromotionDto> {
    const response = await http.get<ApiResponse<PromotionDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreatePromotionRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdatePromotionRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async activate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/deactivate`)
  },

  async expire(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/expire`)
  },

  async archive(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/archive`)
  },

  async createNewVersion(id: string): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/new-version`)
    return response.data.data
  }
}

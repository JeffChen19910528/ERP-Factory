import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { AssetCategoryDto, AssetCategoryStatus, CreateAssetCategoryRequest, UpdateAssetCategoryRequest } from './types'

const BASE_URL = '/api/v1/finance/asset-categories'

export interface SearchAssetCategoriesFilters {
  status?: AssetCategoryStatus | null
}

export const assetCategoriesApi = {
  async search(page = 1, pageSize = 20, filters: SearchAssetCategoriesFilters = {}): Promise<PagedResult<AssetCategoryDto>> {
    const response = await http.get<ApiResponse<PagedResult<AssetCategoryDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<AssetCategoryDto> {
    const response = await http.get<ApiResponse<AssetCategoryDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateAssetCategoryRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateAssetCategoryRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async activate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/deactivate`)
  }
}

import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  AcquireFixedAssetRequest,
  AddAdditionalCostRequest,
  CreateFixedAssetRequest,
  FixedAssetDto,
  FixedAssetHistoryDto,
  FixedAssetStatus,
  RevalueFixedAssetRequest,
  SubmitFixedAssetCapitalizationRequest,
  SubmitFixedAssetDisposalRequest,
  TransferFixedAssetRequest,
  UpdateFixedAssetRequest
} from './types'

const BASE_URL = '/api/v1/finance/fixed-assets'

export interface SearchFixedAssetsFilters {
  assetCategoryId?: string | null
  status?: FixedAssetStatus | null
  departmentId?: string | null
}

export const fixedAssetsApi = {
  async search(page = 1, pageSize = 20, filters: SearchFixedAssetsFilters = {}): Promise<PagedResult<FixedAssetDto>> {
    const response = await http.get<ApiResponse<PagedResult<FixedAssetDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        assetCategoryId: filters.assetCategoryId || undefined,
        status: filters.status || undefined,
        departmentId: filters.departmentId || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<FixedAssetDto> {
    const response = await http.get<ApiResponse<FixedAssetDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getHistory(id: string): Promise<FixedAssetHistoryDto> {
    const response = await http.get<ApiResponse<FixedAssetHistoryDto>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async create(request: CreateFixedAssetRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateFixedAssetRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async acquire(id: string, request: AcquireFixedAssetRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/acquire`, request)
  },

  async addAdditionalCost(id: string, request: AddAdditionalCostRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/add-additional-cost`, request)
  },

  async submitCapitalization(id: string, request: SubmitFixedAssetCapitalizationRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit-capitalization`, request)
  },

  async transfer(id: string, request: TransferFixedAssetRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/transfer`, request)
  },

  async revalue(id: string, request: RevalueFixedAssetRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/revalue`, request)
  },

  async submitDisposal(id: string, request: SubmitFixedAssetDisposalRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit-disposal`, request)
  }
}

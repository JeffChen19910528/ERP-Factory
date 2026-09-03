import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CreateDepreciationAdjustmentRequest,
  CreateDepreciationRunRequest,
  CreateDepreciationScheduleRequest,
  DepreciationHistoryDto,
  DepreciationMethodMetadataDto,
  DepreciationRunDto,
  DepreciationRunPreviewDto,
  DepreciationRunStatus,
  DepreciationScheduleDto,
  DepreciationScheduleStatus,
  PreviewDepreciationRunRequest,
  ReverseDepreciationPeriodRequest
} from './types'

const SCHEDULES_BASE_URL = '/api/v1/finance/depreciation-schedules'
const RUNS_BASE_URL = '/api/v1/finance/depreciation-runs'

export interface SearchDepreciationSchedulesFilters {
  fixedAssetId?: string | null
  assetCategoryId?: string | null
  status?: DepreciationScheduleStatus | null
}

export interface SearchDepreciationRunsFilters {
  status?: DepreciationRunStatus | null
  fiscalPeriodId?: string | null
}

export const depreciationSchedulesApi = {
  async search(page = 1, pageSize = 20, filters: SearchDepreciationSchedulesFilters = {}): Promise<PagedResult<DepreciationScheduleDto>> {
    const response = await http.get<ApiResponse<PagedResult<DepreciationScheduleDto>>>(SCHEDULES_BASE_URL, {
      params: {
        page,
        pageSize,
        fixedAssetId: filters.fixedAssetId || undefined,
        assetCategoryId: filters.assetCategoryId || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<DepreciationScheduleDto> {
    const response = await http.get<ApiResponse<DepreciationScheduleDto>>(`${SCHEDULES_BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateDepreciationScheduleRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(SCHEDULES_BASE_URL, request)
    return response.data.data
  },

  async suspend(id: string): Promise<void> {
    await http.post(`${SCHEDULES_BASE_URL}/${id}/suspend`)
  },

  async createAdjustment(id: string, request: CreateDepreciationAdjustmentRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${SCHEDULES_BASE_URL}/${id}/adjustments`, request)
    return response.data.data
  },

  async reversePeriod(id: string, periodId: string, request: ReverseDepreciationPeriodRequest): Promise<void> {
    await http.post(`${SCHEDULES_BASE_URL}/${id}/periods/${periodId}/reverse`, request)
  }
}

export const depreciationRunsApi = {
  async preview(request: PreviewDepreciationRunRequest): Promise<DepreciationRunPreviewDto> {
    const response = await http.post<ApiResponse<DepreciationRunPreviewDto>>(`${RUNS_BASE_URL}/preview`, request)
    return response.data.data
  },

  async create(request: CreateDepreciationRunRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(RUNS_BASE_URL, request)
    return response.data.data
  },

  async search(page = 1, pageSize = 20, filters: SearchDepreciationRunsFilters = {}): Promise<PagedResult<DepreciationRunDto>> {
    const response = await http.get<ApiResponse<PagedResult<DepreciationRunDto>>>(RUNS_BASE_URL, {
      params: {
        page,
        pageSize,
        status: filters.status || undefined,
        fiscalPeriodId: filters.fiscalPeriodId || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<DepreciationRunDto> {
    const response = await http.get<ApiResponse<DepreciationRunDto>>(`${RUNS_BASE_URL}/${id}`)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${RUNS_BASE_URL}/${id}/submit`)
  }
}

export const depreciationReferenceApi = {
  async getMethods(): Promise<DepreciationMethodMetadataDto[]> {
    const response = await http.get<ApiResponse<DepreciationMethodMetadataDto[]>>('/api/v1/finance/depreciation-methods')
    return response.data.data
  },

  async getHistory(fixedAssetId: string): Promise<DepreciationHistoryDto> {
    const response = await http.get<ApiResponse<DepreciationHistoryDto>>(`/api/v1/finance/fixed-assets/${fixedAssetId}/depreciation-history`)
    return response.data.data
  }
}

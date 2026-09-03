import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  AdjustTaxPostingRequest,
  CreateTaxAccountMappingRequest,
  CreateTaxSettlementRequest,
  PostTaxPostingRequest,
  PreviewTaxPostingRequest,
  ReverseTaxPostingRequest,
  ReverseTaxSettlementRequest,
  TaxAccountMappingDto,
  TaxDirection,
  TaxPeriodStatusDto,
  TaxPostingDto,
  TaxPostingPreviewDto,
  TaxPostingStatus,
  TaxSettlementDto,
  TaxSettlementPreviewDto,
  TaxSettlementStatusDto,
  UpdateTaxAccountMappingRequest
} from './types'

const MAPPINGS_BASE_URL = '/api/v1/finance/tax-account-mappings'
const POSTINGS_BASE_URL = '/api/v1/finance/tax-postings'
const SETTLEMENTS_BASE_URL = '/api/v1/finance/tax-settlements'

export interface SearchTaxAccountMappingsFilters {
  taxProfileId?: string | null
  isActive?: boolean | null
}

/** Thin client for TaxAccountMappingsController - Finance-owned configuration mapping a Tax Profile +
 * direction to a GL Account. Never a duplicate of Tax master data. */
export const taxAccountMappingsApi = {
  async create(request: CreateTaxAccountMappingRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(MAPPINGS_BASE_URL, request)
    return response.data.data
  },
  async search(page = 1, pageSize = 20, filters: SearchTaxAccountMappingsFilters = {}): Promise<PagedResult<TaxAccountMappingDto>> {
    const response = await http.get<ApiResponse<PagedResult<TaxAccountMappingDto>>>(MAPPINGS_BASE_URL, {
      params: { page, pageSize, taxProfileId: filters.taxProfileId || undefined, isActive: filters.isActive ?? undefined }
    })
    return response.data.data
  },
  async getById(id: string): Promise<TaxAccountMappingDto> {
    const response = await http.get<ApiResponse<TaxAccountMappingDto>>(`${MAPPINGS_BASE_URL}/${id}`)
    return response.data.data
  },
  async update(id: string, request: UpdateTaxAccountMappingRequest): Promise<void> {
    await http.put(`${MAPPINGS_BASE_URL}/${id}`, request)
  },
  async activate(id: string): Promise<void> {
    await http.patch(`${MAPPINGS_BASE_URL}/${id}/activate`)
  },
  async deactivate(id: string): Promise<void> {
    await http.patch(`${MAPPINGS_BASE_URL}/${id}/deactivate`)
  }
}

export interface SearchTaxPostingsFilters {
  status?: TaxPostingStatus | null
  direction?: TaxDirection | null
  fiscalPeriodId?: string | null
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
}

/** Thin client for TaxPostingsController - Preview/Post/Adjust/Reverse and the Tax Posting History (Search) /
 * Tax Period Status reads. */
export const taxPostingsApi = {
  async preview(request: PreviewTaxPostingRequest): Promise<TaxPostingPreviewDto> {
    const response = await http.post<ApiResponse<TaxPostingPreviewDto>>(`${POSTINGS_BASE_URL}/preview`, request)
    return response.data.data
  },
  async post(request: PostTaxPostingRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(POSTINGS_BASE_URL, request)
    return response.data.data
  },
  async search(page = 1, pageSize = 20, filters: SearchTaxPostingsFilters = {}): Promise<PagedResult<TaxPostingDto>> {
    const response = await http.get<ApiResponse<PagedResult<TaxPostingDto>>>(POSTINGS_BASE_URL, {
      params: {
        page,
        pageSize,
        status: filters.status || undefined,
        direction: filters.direction || undefined,
        fiscalPeriodId: filters.fiscalPeriodId || undefined,
        sourceReferenceType: filters.sourceReferenceType || undefined,
        sourceReferenceId: filters.sourceReferenceId || undefined
      }
    })
    return response.data.data
  },
  async getById(id: string): Promise<TaxPostingDto> {
    const response = await http.get<ApiResponse<TaxPostingDto>>(`${POSTINGS_BASE_URL}/${id}`)
    return response.data.data
  },
  async adjust(id: string, request: AdjustTaxPostingRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${POSTINGS_BASE_URL}/${id}/adjust`, request)
    return response.data.data
  },
  async reverse(id: string, request: ReverseTaxPostingRequest): Promise<void> {
    await http.post(`${POSTINGS_BASE_URL}/${id}/reverse`, request)
  },
  async getTaxPeriodStatus(fiscalPeriodId: string): Promise<TaxPeriodStatusDto> {
    const response = await http.get<ApiResponse<TaxPeriodStatusDto>>('/api/v1/finance/tax-period-status', { params: { fiscalPeriodId } })
    return response.data.data
  }
}

/** Thin client for TaxSettlementsController - the periodic net settlement of accumulated Input Tax against
 * Output Tax for one Tax Profile in one Fiscal Period. */
export const taxSettlementsApi = {
  async preview(fiscalPeriodId: string, taxProfileId: string): Promise<TaxSettlementPreviewDto> {
    const response = await http.post<ApiResponse<TaxSettlementPreviewDto>>(`${SETTLEMENTS_BASE_URL}/preview`, null, {
      params: { fiscalPeriodId, taxProfileId }
    })
    return response.data.data
  },
  async create(request: CreateTaxSettlementRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(SETTLEMENTS_BASE_URL, request)
    return response.data.data
  },
  async getById(id: string): Promise<TaxSettlementDto> {
    const response = await http.get<ApiResponse<TaxSettlementDto>>(`${SETTLEMENTS_BASE_URL}/${id}`)
    return response.data.data
  },
  async settle(id: string): Promise<void> {
    await http.post(`${SETTLEMENTS_BASE_URL}/${id}/settle`)
  },
  async reverse(id: string, request: ReverseTaxSettlementRequest): Promise<void> {
    await http.post(`${SETTLEMENTS_BASE_URL}/${id}/reverse`, request)
  },
  async getStatus(fiscalPeriodId: string, taxProfileId: string): Promise<TaxSettlementStatusDto> {
    const response = await http.get<ApiResponse<TaxSettlementStatusDto>>('/api/v1/finance/tax-settlement-status', {
      params: { fiscalPeriodId, taxProfileId }
    })
    return response.data.data
  }
}

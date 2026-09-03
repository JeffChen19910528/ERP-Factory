import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  ClosingReadinessDto,
  ClosingStatus,
  ClosingType,
  CreatePeriodClosingRequest,
  CreateYearEndClosingRequest,
  PeriodClosingDto,
  SubmitPeriodClosingRequest,
  YearEndClosingDto,
  YearEndClosingReadinessDto
} from './types'

const PERIOD_CLOSINGS_BASE_URL = '/api/v1/finance/period-closings'
const YEAR_END_CLOSINGS_BASE_URL = '/api/v1/finance/year-end-closings'

export interface SearchPeriodClosingsFilters {
  fiscalPeriodId?: string | null
  status?: ClosingStatus | null
}

export interface SearchYearEndClosingsFilters {
  fiscalYearId?: string | null
  status?: ClosingStatus | null
}

/**
 * Thin client for Financial Closing's Period-level orchestration (PeriodClosingsController). Approve/Reject
 * are never called here - Workflow's own generic endpoints (../../../api/workflow) own that, mirroring
 * every prior Phase 7 sprint's precedent exactly.
 */
export const periodClosingsApi = {
  async search(page = 1, pageSize = 20, filters: SearchPeriodClosingsFilters = {}): Promise<PagedResult<PeriodClosingDto>> {
    const response = await http.get<ApiResponse<PagedResult<PeriodClosingDto>>>(PERIOD_CLOSINGS_BASE_URL, {
      params: {
        page,
        pageSize,
        fiscalPeriodId: filters.fiscalPeriodId || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PeriodClosingDto> {
    const response = await http.get<ApiResponse<PeriodClosingDto>>(`${PERIOD_CLOSINGS_BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreatePeriodClosingRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(PERIOD_CLOSINGS_BASE_URL, request)
    return response.data.data
  },

  /**
   * Split into submit-close/submit-reopen (security review fix, 2026-08-28): Reopen is the more sensitive
   * action and is gated server-side by a distinct permission (Finance.PeriodClosing.SubmitReopen), mirroring
   * FiscalPeriod.Reopen's own already-established stricter permission relative to Close/Lock. Call the
   * endpoint matching the PeriodClosing row's own ClosingType - submitting through the wrong one is rejected
   * server-side (CLOSING_TYPE_ENDPOINT_MISMATCH) regardless of what the UI does.
   */
  async submitClose(id: string, request: SubmitPeriodClosingRequest = {}): Promise<void> {
    await http.post(`${PERIOD_CLOSINGS_BASE_URL}/${id}/submit-close`, request)
  },

  async submitReopen(id: string, request: SubmitPeriodClosingRequest = {}): Promise<void> {
    await http.post(`${PERIOD_CLOSINGS_BASE_URL}/${id}/submit-reopen`, request)
  },

  /** RunClosingReadinessQuery - a read-only preview, never persisted, scoped to this FiscalPeriod. */
  async getReadiness(fiscalPeriodId: string): Promise<ClosingReadinessDto> {
    const response = await http.get<ApiResponse<ClosingReadinessDto>>(`/api/v1/finance/fiscal-periods/${fiscalPeriodId}/closing-readiness`)
    return response.data.data
  }
}

/**
 * Thin client for Financial Closing's Year-level orchestration (YearEndClosingsController) - the structural
 * mirror of periodClosingsApi.
 */
export const yearEndClosingsApi = {
  async search(page = 1, pageSize = 20, filters: SearchYearEndClosingsFilters = {}): Promise<PagedResult<YearEndClosingDto>> {
    const response = await http.get<ApiResponse<PagedResult<YearEndClosingDto>>>(YEAR_END_CLOSINGS_BASE_URL, {
      params: {
        page,
        pageSize,
        fiscalYearId: filters.fiscalYearId || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<YearEndClosingDto> {
    const response = await http.get<ApiResponse<YearEndClosingDto>>(`${YEAR_END_CLOSINGS_BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateYearEndClosingRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(YEAR_END_CLOSINGS_BASE_URL, request)
    return response.data.data
  },

  /** Split into submit-close/submit-reopen - see periodClosingsApi.submitClose's own doc comment. */
  async submitClose(id: string): Promise<void> {
    await http.post(`${YEAR_END_CLOSINGS_BASE_URL}/${id}/submit-close`)
  },

  async submitReopen(id: string): Promise<void> {
    await http.post(`${YEAR_END_CLOSINGS_BASE_URL}/${id}/submit-reopen`)
  },

  /** RunYearEndClosingReadinessQuery - the single derived Year-level check, never persisted. */
  async getReadiness(fiscalYearId: string): Promise<YearEndClosingReadinessDto> {
    const response = await http.get<ApiResponse<YearEndClosingReadinessDto>>(`/api/v1/finance/fiscal-years/${fiscalYearId}/closing-readiness`)
    return response.data.data
  }
}

export type { ClosingType }

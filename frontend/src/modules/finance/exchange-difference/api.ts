import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CreateRevaluationRunRequest,
  ExchangeDifferenceType,
  ExchangeGainLossDto,
  ForeignCurrencyBalanceReportDto,
  PreviewRevaluationRunRequest,
  RevaluationPreviewDto,
  RevaluationRunDto,
  RevaluationRunStatus,
  RevaluationStatusDto,
  ReverseRevaluationRunRequest
} from './types'

const RUNS_BASE_URL = '/api/v1/finance/revaluation-runs'

export interface SearchRevaluationRunsFilters {
  status?: RevaluationRunStatus | null
  fiscalPeriodId?: string | null
  differenceType?: ExchangeDifferenceType | null
}

/**
 * Thin client for RevaluationRunsController (docs/specifications/usecases/finance/
 * ExchangeDifferenceManagement.md). Approve/Reject are never called here - Workflow's own generic endpoints
 * own that, mirroring every prior Phase 7 sprint's precedent exactly. There is no update or delete endpoint
 * anywhere in this feature.
 */
export const revaluationRunsApi = {
  async preview(request: PreviewRevaluationRunRequest): Promise<RevaluationPreviewDto> {
    const response = await http.post<ApiResponse<RevaluationPreviewDto>>(`${RUNS_BASE_URL}/preview`, request)
    return response.data.data
  },

  async create(request: CreateRevaluationRunRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(RUNS_BASE_URL, request)
    return response.data.data
  },

  async search(page = 1, pageSize = 20, filters: SearchRevaluationRunsFilters = {}): Promise<PagedResult<RevaluationRunDto>> {
    const response = await http.get<ApiResponse<PagedResult<RevaluationRunDto>>>(RUNS_BASE_URL, {
      params: {
        page,
        pageSize,
        status: filters.status || undefined,
        fiscalPeriodId: filters.fiscalPeriodId || undefined,
        differenceType: filters.differenceType || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<RevaluationRunDto> {
    const response = await http.get<ApiResponse<RevaluationRunDto>>(`${RUNS_BASE_URL}/${id}`)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${RUNS_BASE_URL}/${id}/submit`)
  },

  async reverse(id: string, request: ReverseRevaluationRunRequest): Promise<void> {
    await http.post(`${RUNS_BASE_URL}/${id}/reverse`, request)
  }
}

export const exchangeDifferenceReportsApi = {
  /** GetRevaluationStatusQuery - which foreign-currency Accounts are already revalued / still outstanding for
   * a Fiscal Period. */
  async getRevaluationStatus(fiscalPeriodId: string): Promise<RevaluationStatusDto> {
    const response = await http.get<ApiResponse<RevaluationStatusDto>>('/api/v1/finance/revaluation-status', {
      params: { fiscalPeriodId }
    })
    return response.data.data
  },

  /** GetForeignCurrencyBalancesQuery - current FC balances, carrying vs revalued, per-account exposure. Built
   * from the same preview computation the Revaluation Preview uses, so the two views can never disagree. */
  async getForeignCurrencyBalances(fiscalPeriodId: string, asOfDate: string, currencyId?: string | null): Promise<ForeignCurrencyBalanceReportDto> {
    const response = await http.get<ApiResponse<ForeignCurrencyBalanceReportDto>>('/api/v1/finance/foreign-currency-balances', {
      params: { fiscalPeriodId, asOfDate, currencyId: currencyId || undefined }
    })
    return response.data.data
  },

  /** GetExchangeGainLossQuery - realized/unrealized gain & loss totals for a Fiscal Period, computed from
   * Posted, not-Reversed RevaluationResult rows only. */
  async getExchangeGainLoss(fiscalPeriodId: string): Promise<ExchangeGainLossDto> {
    const response = await http.get<ApiResponse<ExchangeGainLossDto>>('/api/v1/finance/exchange-gain-loss', {
      params: { fiscalPeriodId }
    })
    return response.data.data
  }
}

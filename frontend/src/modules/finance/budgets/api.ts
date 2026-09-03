import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  AddBudgetLineRequest,
  AllocateBudgetLinesRequest,
  BudgetDefinitionDto,
  BudgetLineRequest,
  BudgetUtilizationDto,
  BudgetVarianceDto,
  BudgetVsActualDto,
  CreateBudgetDefinitionRequest
} from './types'

const BASE_URL = '/api/v1/finance/budget-definitions'

export interface SearchBudgetDefinitionsFilters {
  fiscalYearId?: string | null
  scenario?: string | null
  status?: string | null
}

/** Filters shared by Budget vs Actual / Utilization / Variance - all three are pure projections over the
 * exact same Budget/Actual pair, so they take the exact same query shape
 * (docs/specifications/usecases/finance/BudgetManagement.md, Business Rules 8-10). */
export interface BudgetAnalysisFilters {
  budgetVersionId?: string | null
  fiscalPeriodId?: string | null
  departmentId?: string | null
  category?: string | null
}

function analysisParams(filters: BudgetAnalysisFilters) {
  return {
    budgetVersionId: filters.budgetVersionId || undefined,
    fiscalPeriodId: filters.fiscalPeriodId || undefined,
    departmentId: filters.departmentId || undefined,
    category: filters.category || undefined
  }
}

export const budgetsApi = {
  async search(page = 1, pageSize = 20, filters: SearchBudgetDefinitionsFilters = {}): Promise<PagedResult<BudgetDefinitionDto>> {
    const response = await http.get<ApiResponse<PagedResult<BudgetDefinitionDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        fiscalYearId: filters.fiscalYearId || undefined,
        scenario: filters.scenario || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<BudgetDefinitionDto> {
    const response = await http.get<ApiResponse<BudgetDefinitionDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateBudgetDefinitionRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async addLine(id: string, line: BudgetLineRequest): Promise<void> {
    const request: AddBudgetLineRequest = { line }
    await http.post(`${BASE_URL}/${id}/lines`, request)
  },

  /** Bulk add/replace of the current Draft Version's Lines in one call - an Application-layer convenience
   * over the same per-Line invariants AddBudgetLine applies, not a separate concept (Business Rule 4). */
  async allocateLines(id: string, lines: BudgetLineRequest[]): Promise<void> {
    const request: AllocateBudgetLinesRequest = { lines }
    await http.put(`${BASE_URL}/${id}/lines`, request)
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async freeze(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/freeze`)
  },

  async revise(id: string): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/revise`)
    return response.data.data
  },

  async budgetVsActual(id: string, filters: BudgetAnalysisFilters = {}): Promise<BudgetVsActualDto> {
    const response = await http.get<ApiResponse<BudgetVsActualDto>>(`${BASE_URL}/${id}/budget-vs-actual`, {
      params: analysisParams(filters)
    })
    return response.data.data
  },

  async utilization(id: string, filters: BudgetAnalysisFilters = {}): Promise<BudgetUtilizationDto> {
    const response = await http.get<ApiResponse<BudgetUtilizationDto>>(`${BASE_URL}/${id}/utilization`, {
      params: analysisParams(filters)
    })
    return response.data.data
  },

  async variance(id: string, filters: BudgetAnalysisFilters = {}): Promise<BudgetVarianceDto> {
    const response = await http.get<ApiResponse<BudgetVarianceDto>>(`${BASE_URL}/${id}/variance`, {
      params: analysisParams(filters)
    })
    return response.data.data
  }
}

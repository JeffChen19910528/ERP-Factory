import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { FiscalYearDto, OpenFiscalYearRequest } from './types'

const BASE_URL = '/api/v1/finance/fiscal-years'

export const fiscalYearsApi = {
  async search(page = 1, pageSize = 20, keyword?: string | null): Promise<PagedResult<FiscalYearDto>> {
    const response = await http.get<ApiResponse<PagedResult<FiscalYearDto>>>(BASE_URL, {
      params: { page, pageSize, keyword: keyword || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<FiscalYearDto> {
    const response = await http.get<ApiResponse<FiscalYearDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async open(request: OpenFiscalYearRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async prepareClosing(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/prepare-closing`)
  },

  async closePeriod(fiscalYearId: string, periodId: string): Promise<void> {
    await http.post(`${BASE_URL}/${fiscalYearId}/periods/${periodId}/close`)
  },

  async lockPeriod(fiscalYearId: string, periodId: string): Promise<void> {
    await http.post(`${BASE_URL}/${fiscalYearId}/periods/${periodId}/lock`)
  },

  async reopenPeriod(fiscalYearId: string, periodId: string): Promise<void> {
    await http.post(`${BASE_URL}/${fiscalYearId}/periods/${periodId}/reopen`)
  }
}

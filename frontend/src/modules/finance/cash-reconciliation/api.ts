import { http, type ApiResponse } from '../../../api/http'
import type { CashReconciliationDto, CloseCashPeriodRequest, CreateCashReconciliationRequest } from './types'

const BASE_URL = '/api/v1/finance/cash-reconciliations'
const CLOSING_URL = '/api/v1/finance/cash-closings'

export const cashReconciliationApi = {
  async getById(id: string): Promise<CashReconciliationDto> {
    const response = await http.get<ApiResponse<CashReconciliationDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateCashReconciliationRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async toggleLine(id: string, cashTransactionId: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/lines/${cashTransactionId}/toggle`)
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  },

  async closeCashPeriod(request: CloseCashPeriodRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(CLOSING_URL, request)
    return response.data.data
  }
}

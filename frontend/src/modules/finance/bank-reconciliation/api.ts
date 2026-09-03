import { http, type ApiResponse } from '../../../api/http'
import type {
  BankReconciliationDto,
  CloseBankPeriodRequest,
  CreateBankReconciliationAdjustmentRequest,
  CreateBankReconciliationRequest,
  MatchBankReconciliationLineRequest
} from './types'

const BASE_URL = '/api/v1/finance/bank-reconciliations'
const CLOSING_URL = '/api/v1/finance/bank-closings'

export const bankReconciliationApi = {
  async getById(id: string): Promise<BankReconciliationDto> {
    const response = await http.get<ApiResponse<BankReconciliationDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateBankReconciliationRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async matchLine(id: string, bankStatementLineId: string, request: MatchBankReconciliationLineRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/lines/${bankStatementLineId}/match`, request)
  },

  async adjustLine(id: string, bankStatementLineId: string, request: CreateBankReconciliationAdjustmentRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/lines/${bankStatementLineId}/adjust`, request)
    return response.data.data
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  },

  async closeBankPeriod(request: CloseBankPeriodRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(CLOSING_URL, request)
    return response.data.data
  }
}

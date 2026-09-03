import { http, type ApiResponse } from '../../../api/http'
import type { BalanceSheetDto, CashFlowStatementDto, LedgerBalanceDto, TrialBalanceDto } from './types'

const BASE_URL = '/api/v1/finance'

export const ledgerBalancesApi = {
  async getLedgerBalances(accountId?: string | null, fiscalPeriodId?: string | null): Promise<LedgerBalanceDto[]> {
    const response = await http.get<ApiResponse<LedgerBalanceDto[]>>(`${BASE_URL}/ledger-balances`, {
      params: { accountId: accountId || undefined, fiscalPeriodId: fiscalPeriodId || undefined }
    })
    return response.data.data
  },

  async getTrialBalance(fiscalPeriodId: string): Promise<TrialBalanceDto> {
    const response = await http.get<ApiResponse<TrialBalanceDto>>(`${BASE_URL}/trial-balance`, {
      params: { fiscalPeriodId }
    })
    return response.data.data
  },

  /** Financial Reports sprint - Asset/Liability/Equity as-of-Period snapshot. */
  async getBalanceSheet(fiscalPeriodId: string): Promise<BalanceSheetDto> {
    const response = await http.get<ApiResponse<BalanceSheetDto>>(`${BASE_URL}/balance-sheet`, {
      params: { fiscalPeriodId }
    })
    return response.data.data
  },

  /** Financial Reports sprint - Indirect Method Cash Flow Statement. */
  async getCashFlowStatement(fiscalPeriodId: string): Promise<CashFlowStatementDto> {
    const response = await http.get<ApiResponse<CashFlowStatementDto>>(`${BASE_URL}/cash-flow-statement`, {
      params: { fiscalPeriodId }
    })
    return response.data.data
  }
}

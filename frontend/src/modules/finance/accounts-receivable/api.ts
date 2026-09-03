import { http, type ApiResponse } from '../../../api/http'
import type { AccountsReceivableAgingDto, CustomerStatementDto } from './types'

const BASE_URL = '/api/v1/finance/accounts-receivable'

export const accountsReceivableApi = {
  async getAging(asOfDate: string): Promise<AccountsReceivableAgingDto> {
    const response = await http.get<ApiResponse<AccountsReceivableAgingDto>>(`${BASE_URL}/aging`, { params: { asOfDate } })
    return response.data.data
  },

  async getCustomerStatement(customerId: string, dateFrom: string, dateTo: string): Promise<CustomerStatementDto> {
    const response = await http.get<ApiResponse<CustomerStatementDto>>(`${BASE_URL}/customer-statement`, {
      params: { customerId, dateFrom, dateTo }
    })
    return response.data.data
  }
}

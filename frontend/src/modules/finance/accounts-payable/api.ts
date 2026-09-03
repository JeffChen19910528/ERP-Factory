import { http, type ApiResponse } from '../../../api/http'
import type { AccountsPayableAgingDto, VendorStatementDto } from './types'

const BASE_URL = '/api/v1/finance/accounts-payable'

export const accountsPayableApi = {
  async getAging(asOfDate: string): Promise<AccountsPayableAgingDto> {
    const response = await http.get<ApiResponse<AccountsPayableAgingDto>>(`${BASE_URL}/aging`, { params: { asOfDate } })
    return response.data.data
  },

  async getVendorStatement(supplierId: string, dateFrom: string, dateTo: string): Promise<VendorStatementDto> {
    const response = await http.get<ApiResponse<VendorStatementDto>>(`${BASE_URL}/vendor-statement`, {
      params: { supplierId, dateFrom, dateTo }
    })
    return response.data.data
  }
}

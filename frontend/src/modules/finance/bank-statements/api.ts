import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { BankStatementDto, ImportBankStatementFields, ImportBankStatementResultDto } from './types'

const BASE_URL = '/api/v1/finance/bank-statements'

export interface SearchBankStatementsFilters {
  bankAccountId?: string | null
}

export const bankStatementsApi = {
  async search(page = 1, pageSize = 20, filters: SearchBankStatementsFilters = {}): Promise<PagedResult<BankStatementDto>> {
    const response = await http.get<ApiResponse<PagedResult<BankStatementDto>>>(BASE_URL, {
      params: { page, pageSize, bankAccountId: filters.bankAccountId || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<BankStatementDto> {
    const response = await http.get<ApiResponse<BankStatementDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async import(fields: ImportBankStatementFields, file: File): Promise<ImportBankStatementResultDto> {
    const formData = new FormData()
    formData.append('bankAccountId', fields.bankAccountId)
    formData.append('statementDate', fields.statementDate)
    formData.append('periodStartDate', fields.periodStartDate)
    formData.append('periodEndDate', fields.periodEndDate)
    formData.append('openingBalance', String(fields.openingBalance))
    formData.append('closingBalance', String(fields.closingBalance))
    formData.append('file', file)

    const response = await http.post<ApiResponse<ImportBankStatementResultDto>>(`${BASE_URL}/import`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    })
    return response.data.data
  }
}

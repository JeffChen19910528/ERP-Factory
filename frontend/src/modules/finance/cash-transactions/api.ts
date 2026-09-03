import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CashRegisterDto,
  CashTransactionDto,
  CreateCashAdjustmentRequest,
  CreateCashPaymentRequest,
  CreateCashReceiptRequest,
  CreateCashTransferRequest,
  ReverseCashTransactionRequest
} from './types'

const BASE_URL = '/api/v1/finance/cash-transactions'

export interface SearchCashTransactionsFilters {
  cashAccountId?: string | null
  transactionType?: string | null
  status?: string | null
}

export const cashTransactionsApi = {
  async search(page = 1, pageSize = 20, filters: SearchCashTransactionsFilters = {}): Promise<PagedResult<CashTransactionDto>> {
    const response = await http.get<ApiResponse<PagedResult<CashTransactionDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        cashAccountId: filters.cashAccountId || undefined,
        transactionType: filters.transactionType || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CashTransactionDto> {
    const response = await http.get<ApiResponse<CashTransactionDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async register(cashAccountId?: string | null): Promise<CashRegisterDto> {
    const response = await http.get<ApiResponse<CashRegisterDto>>(`${BASE_URL}/register`, {
      params: { cashAccountId: cashAccountId || undefined }
    })
    return response.data.data
  },

  async createReceipt(request: CreateCashReceiptRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/receipts`, request)
    return response.data.data
  },

  async createPayment(request: CreateCashPaymentRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/payments`, request)
    return response.data.data
  },

  async createTransfer(request: CreateCashTransferRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/transfers`, request)
    return response.data.data
  },

  async createAdjustment(request: CreateCashAdjustmentRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/adjustments`, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async reverse(id: string, request: ReverseCashTransactionRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/reverse`, request)
    return response.data.data
  }
}

import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  BankRegisterDto,
  BankTransactionDto,
  CreateBankDepositRequest,
  CreateBankFeeRequest,
  CreateBankInterestRequest,
  CreateBankTransferRequest,
  CreateBankWithdrawalRequest,
  ReverseBankTransactionRequest
} from './types'

const BASE_URL = '/api/v1/finance/bank-transactions'

export interface SearchBankTransactionsFilters {
  bankAccountId?: string | null
  transactionType?: string | null
  status?: string | null
}

export interface BankRegisterFilters {
  bankAccountId?: string | null
  dateFrom?: string | null
  dateTo?: string | null
  transactionType?: string | null
}

export const bankTransactionsApi = {
  async search(page = 1, pageSize = 20, filters: SearchBankTransactionsFilters = {}): Promise<PagedResult<BankTransactionDto>> {
    const response = await http.get<ApiResponse<PagedResult<BankTransactionDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        bankAccountId: filters.bankAccountId || undefined,
        transactionType: filters.transactionType || undefined,
        status: filters.status || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<BankTransactionDto> {
    const response = await http.get<ApiResponse<BankTransactionDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async register(filters: BankRegisterFilters = {}): Promise<BankRegisterDto> {
    const response = await http.get<ApiResponse<BankRegisterDto>>(`${BASE_URL}/register`, {
      params: {
        bankAccountId: filters.bankAccountId || undefined,
        dateFrom: filters.dateFrom || undefined,
        dateTo: filters.dateTo || undefined,
        transactionType: filters.transactionType || undefined
      }
    })
    return response.data.data
  },

  async createDeposit(request: CreateBankDepositRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/deposits`, request)
    return response.data.data
  },

  async createWithdrawal(request: CreateBankWithdrawalRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/withdrawals`, request)
    return response.data.data
  },

  async createTransfer(request: CreateBankTransferRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/transfers`, request)
    return response.data.data
  },

  async createFee(request: CreateBankFeeRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/fees`, request)
    return response.data.data
  },

  async createInterest(request: CreateBankInterestRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/interest`, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async reverse(id: string, request: ReverseBankTransactionRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/reverse`, request)
    return response.data.data
  }
}

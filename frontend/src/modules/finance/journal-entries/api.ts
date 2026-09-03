import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CreateJournalEntryRequest,
  GeneralLedgerDetailDto,
  JournalEntryDto,
  JournalRegisterDto,
  ReverseJournalEntryRequest
} from './types'

const BASE_URL = '/api/v1/finance/journal-entries'

export interface SearchJournalEntriesFilters {
  fiscalPeriodId?: string | null
  status?: string | null
  journalType?: string | null
}

export interface JournalRegisterFilters {
  fiscalPeriodId?: string | null
  dateFrom?: string | null
  dateTo?: string | null
  journalType?: string | null
  status?: string | null
  accountId?: string | null
}

export const journalEntriesApi = {
  async search(page = 1, pageSize = 20, filters: SearchJournalEntriesFilters = {}): Promise<PagedResult<JournalEntryDto>> {
    const response = await http.get<ApiResponse<PagedResult<JournalEntryDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        fiscalPeriodId: filters.fiscalPeriodId || undefined,
        status: filters.status || undefined,
        journalType: filters.journalType || undefined
      }
    })
    return response.data.data
  },

  async getRegister(filters: JournalRegisterFilters = {}): Promise<JournalRegisterDto> {
    const response = await http.get<ApiResponse<JournalRegisterDto>>(`${BASE_URL}/register`, {
      params: {
        fiscalPeriodId: filters.fiscalPeriodId || undefined,
        dateFrom: filters.dateFrom || undefined,
        dateTo: filters.dateTo || undefined,
        journalType: filters.journalType || undefined,
        status: filters.status || undefined,
        accountId: filters.accountId || undefined
      }
    })
    return response.data.data
  },

  /** Financial Reports sprint - one Account's own transaction-level detail across one Fiscal Period. */
  async getGeneralLedgerDetail(accountId: string, fiscalPeriodId: string): Promise<GeneralLedgerDetailDto> {
    const response = await http.get<ApiResponse<GeneralLedgerDetailDto>>(`${BASE_URL}/general-ledger-detail`, {
      params: { accountId, fiscalPeriodId }
    })
    return response.data.data
  },

  async getById(id: string): Promise<JournalEntryDto> {
    const response = await http.get<ApiResponse<JournalEntryDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateJournalEntryRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async post(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/post`)
  },

  async reverse(id: string, request: ReverseJournalEntryRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/reverse`, request)
    return response.data.data
  }
}

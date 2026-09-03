import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  BatchAvailabilityDto,
  BatchDto,
  BatchReservationDto,
  CreateBatchRequest,
  InventoryTransactionDto,
  UpdateBatchDetailsRequest
} from './types'

const BASE_URL = '/api/v1/inventory/batches'

export const batchesApi = {
  async search(page = 1, pageSize = 20, productId?: string, status?: string): Promise<PagedResult<BatchDto>> {
    const response = await http.get<ApiResponse<PagedResult<BatchDto>>>(BASE_URL, {
      params: { page, pageSize, productId, status }
    })
    return response.data.data
  },

  async getById(id: string): Promise<BatchDto> {
    const response = await http.get<ApiResponse<BatchDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getAvailability(id: string): Promise<BatchAvailabilityDto> {
    const response = await http.get<ApiResponse<BatchAvailabilityDto>>(`${BASE_URL}/${id}/availability`)
    return response.data.data
  },

  async getHistory(id: string): Promise<InventoryTransactionDto[]> {
    const response = await http.get<ApiResponse<InventoryTransactionDto[]>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async getReservations(id: string): Promise<BatchReservationDto[]> {
    const response = await http.get<ApiResponse<BatchReservationDto[]>>(`${BASE_URL}/${id}/reservations`)
    return response.data.data
  },

  async create(request: CreateBatchRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async updateDetails(id: string, request: UpdateBatchDetailsRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async quarantine(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/quarantine`)
  },

  async release(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/release`)
  },

  async recall(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/recall`)
  },

  async expire(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/expire`)
  },

  async close(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/close`)
  }
}

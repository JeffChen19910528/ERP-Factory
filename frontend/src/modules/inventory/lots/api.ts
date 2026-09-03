import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CreateLotRequest,
  InventoryTransactionDto,
  LotAvailabilityDto,
  LotDto,
  LotReservationDto,
  UpdateLotDetailsRequest
} from './types'

const BASE_URL = '/api/v1/inventory/lots'

export const lotsApi = {
  async search(page = 1, pageSize = 20, productId?: string, status?: string): Promise<PagedResult<LotDto>> {
    const response = await http.get<ApiResponse<PagedResult<LotDto>>>(BASE_URL, {
      params: { page, pageSize, productId, status }
    })
    return response.data.data
  },

  async getById(id: string): Promise<LotDto> {
    const response = await http.get<ApiResponse<LotDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getAvailability(id: string): Promise<LotAvailabilityDto> {
    const response = await http.get<ApiResponse<LotAvailabilityDto>>(`${BASE_URL}/${id}/availability`)
    return response.data.data
  },

  async getHistory(id: string): Promise<InventoryTransactionDto[]> {
    const response = await http.get<ApiResponse<InventoryTransactionDto[]>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async getReservations(id: string): Promise<LotReservationDto[]> {
    const response = await http.get<ApiResponse<LotReservationDto[]>>(`${BASE_URL}/${id}/reservations`)
    return response.data.data
  },

  async create(request: CreateLotRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async updateDetails(id: string, request: UpdateLotDetailsRequest): Promise<void> {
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

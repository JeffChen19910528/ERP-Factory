import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  ConfirmDeliveryRequest,
  CreateShipmentRequest,
  ShipmentDashboardDto,
  ShipmentDto,
  ShipmentHistoryEntryDto,
  ShipOrderRequest
} from './types'

const BASE_URL = '/api/v1/sales/shipments'

export const shipmentsApi = {
  async search(page = 1, pageSize = 20, status?: string | null): Promise<PagedResult<ShipmentDto>> {
    const response = await http.get<ApiResponse<PagedResult<ShipmentDto>>>(BASE_URL, {
      params: { page, pageSize, status: status || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<ShipmentDto> {
    const response = await http.get<ApiResponse<ShipmentDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getHistory(id: string): Promise<ShipmentHistoryEntryDto[]> {
    const response = await http.get<ApiResponse<ShipmentHistoryEntryDto[]>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async getDashboard(): Promise<ShipmentDashboardDto> {
    const response = await http.get<ApiResponse<ShipmentDashboardDto>>(`${BASE_URL}/dashboard`)
    return response.data.data
  },

  async create(request: CreateShipmentRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async generatePickList(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/pick-list`)
  },

  async confirmPicking(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/confirm-picking`)
  },

  async confirmPacking(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/confirm-packing`)
  },

  async ship(id: string, request: ShipOrderRequest): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/ship`, request)
  },

  async confirmDelivery(id: string, request: ConfirmDeliveryRequest): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/confirm-delivery`, request)
  },

  async cancel(id: string, reason?: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/cancel`, { reason })
  }
}

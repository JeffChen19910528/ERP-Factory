import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  InventoryDashboardDto,
  InventoryReservationDto,
  ReservationHistoryEntryDto,
  ReservationStatusDto,
  ReserveInventoryRequest,
  StockItemDto
} from './types'

const BASE_URL = '/api/v1/inventory/reservations'

export const reservationsApi = {
  async search(page = 1, pageSize = 20, status?: string | null): Promise<PagedResult<InventoryReservationDto>> {
    const response = await http.get<ApiResponse<PagedResult<InventoryReservationDto>>>(BASE_URL, {
      params: { page, pageSize, status: status || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<InventoryReservationDto> {
    const response = await http.get<ApiResponse<InventoryReservationDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getStatus(id: string): Promise<ReservationStatusDto> {
    const response = await http.get<ApiResponse<ReservationStatusDto>>(`${BASE_URL}/${id}/status`)
    return response.data.data
  },

  async getStatusBySource(sourceModule: string, sourceEntityId: string): Promise<ReservationStatusDto> {
    const response = await http.get<ApiResponse<ReservationStatusDto>>(`${BASE_URL}/by-source`, {
      params: { sourceModule, sourceEntityId }
    })
    return response.data.data
  },

  async getHistory(id: string): Promise<ReservationHistoryEntryDto[]> {
    const response = await http.get<ApiResponse<ReservationHistoryEntryDto[]>>(`${BASE_URL}/${id}/history`)
    return response.data.data
  },

  async reserve(request: ReserveInventoryRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async release(id: string, reason?: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/release`, { reason })
  },

  async cancel(id: string, reason?: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/cancel`, { reason })
  },

  /** Administrative, allocation-level rollback - see backend RollbackAllocationCommand's doc comment. */
  async rollbackAllocation(id: string, allocationId: string, reason: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/rollback`, { allocationId, reason })
  }
}

export const inventoryStockApi = {
  async getProductStock(productId: string, warehouseId?: string): Promise<StockItemDto[]> {
    const response = await http.get<ApiResponse<StockItemDto[]>>(`/api/v1/inventory/stock/products/${productId}`, {
      params: { warehouseId: warehouseId || undefined }
    })
    return response.data.data
  },

  async getDashboard(): Promise<InventoryDashboardDto> {
    const response = await http.get<ApiResponse<InventoryDashboardDto>>('/api/v1/inventory/dashboard')
    return response.data.data
  }
}

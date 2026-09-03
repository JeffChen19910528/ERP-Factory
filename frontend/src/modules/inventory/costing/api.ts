import { http, type ApiResponse } from '../../../api/http'
import type {
  ChangeCostingMethodRequest,
  CostAdjustmentDto,
  CostingPolicyDto,
  CostLayerDto,
  CreateCostAdjustmentRequest,
  CreateCostingPolicyRequest,
  InventoryValuationDto,
  InventoryValueHistoryEntryDto,
  UpdateStandardCostRequest
} from './types'

const BASE_URL = '/api/v1/inventory/costing'

export const costingApi = {
  async getPolicyById(id: string): Promise<CostingPolicyDto> {
    const response = await http.get<ApiResponse<CostingPolicyDto>>(`${BASE_URL}/policies/${id}`)
    return response.data.data
  },

  async getPolicyByProductWarehouse(productId: string, warehouseId: string): Promise<CostingPolicyDto> {
    const response = await http.get<ApiResponse<CostingPolicyDto>>(`${BASE_URL}/policies`, {
      params: { productId, warehouseId }
    })
    return response.data.data
  },

  async createPolicy(request: CreateCostingPolicyRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/policies`, request)
    return response.data.data
  },

  async changeMethod(id: string, request: ChangeCostingMethodRequest): Promise<void> {
    await http.put(`${BASE_URL}/policies/${id}/method`, request)
  },

  async updateStandardCost(id: string, request: UpdateStandardCostRequest): Promise<void> {
    await http.put(`${BASE_URL}/policies/${id}/standard-cost`, request)
  },

  async recalculate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/policies/${id}/recalculate`)
  },

  async getValuation(productId: string, warehouseId: string): Promise<InventoryValuationDto> {
    const response = await http.get<ApiResponse<InventoryValuationDto>>(`${BASE_URL}/valuation`, {
      params: { productId, warehouseId }
    })
    return response.data.data
  },

  async getLayers(productId: string, warehouseId: string): Promise<CostLayerDto[]> {
    const response = await http.get<ApiResponse<CostLayerDto[]>>(`${BASE_URL}/layers`, {
      params: { productId, warehouseId }
    })
    return response.data.data
  },

  async getValueHistory(productId: string, warehouseId: string): Promise<InventoryValueHistoryEntryDto[]> {
    const response = await http.get<ApiResponse<InventoryValueHistoryEntryDto[]>>(`${BASE_URL}/value-history`, {
      params: { productId, warehouseId }
    })
    return response.data.data
  },

  async searchAdjustments(productId: string, warehouseId: string): Promise<CostAdjustmentDto[]> {
    const response = await http.get<ApiResponse<CostAdjustmentDto[]>>(`${BASE_URL}/adjustments`, {
      params: { productId, warehouseId }
    })
    return response.data.data
  },

  async createAdjustment(request: CreateCostAdjustmentRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/adjustments`, request)
    return response.data.data
  }
}

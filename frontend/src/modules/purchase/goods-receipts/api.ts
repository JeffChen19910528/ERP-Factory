import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CreateGoodsReceiptRequest,
  GoodsReceiptDto,
  RecordGoodsReceiptInspectionRequest,
  RemainingPurchaseOrderLineDto
} from './types'

const BASE_URL = '/api/v1/purchase/goods-receipts'

export const goodsReceiptsApi = {
  async search(page = 1, pageSize = 20, purchaseOrderId?: string): Promise<PagedResult<GoodsReceiptDto>> {
    const response = await http.get<ApiResponse<PagedResult<GoodsReceiptDto>>>(BASE_URL, {
      params: { page, pageSize, purchaseOrderId }
    })
    return response.data.data
  },

  async getById(id: string): Promise<GoodsReceiptDto> {
    const response = await http.get<ApiResponse<GoodsReceiptDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateGoodsReceiptRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async recordInspection(id: string, request: RecordGoodsReceiptInspectionRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/inspection`, request)
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  },

  async getRemainingLines(purchaseOrderId: string): Promise<RemainingPurchaseOrderLineDto[]> {
    const response = await http.get<ApiResponse<RemainingPurchaseOrderLineDto[]>>(
      `/api/v1/purchase/purchase-orders/${purchaseOrderId}/remaining-lines`
    )
    return response.data.data
  }
}

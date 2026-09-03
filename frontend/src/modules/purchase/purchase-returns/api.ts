import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreatePurchaseReturnRequest, PurchaseReturnDto, RemainingGoodsReceiptLineDto } from './types'

const BASE_URL = '/api/v1/purchase/purchase-returns'

export const purchaseReturnsApi = {
  async search(page = 1, pageSize = 20, goodsReceiptId?: string): Promise<PagedResult<PurchaseReturnDto>> {
    const response = await http.get<ApiResponse<PagedResult<PurchaseReturnDto>>>(BASE_URL, {
      params: { page, pageSize, goodsReceiptId }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PurchaseReturnDto> {
    const response = await http.get<ApiResponse<PurchaseReturnDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreatePurchaseReturnRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async complete(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/complete`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  },

  async getRemainingReturnLines(goodsReceiptId: string): Promise<RemainingGoodsReceiptLineDto[]> {
    const response = await http.get<ApiResponse<RemainingGoodsReceiptLineDto[]>>(
      `/api/v1/purchase/goods-receipts/${goodsReceiptId}/remaining-return-lines`
    )
    return response.data.data
  }
}

import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CreateManualPurchaseOrderRequest,
  CreatePurchaseOrderFromSupplierQuotationRequest,
  OutstandingSupplierQuotationLineDto,
  PurchaseOrderDto,
  RevisePurchaseOrderRequest
} from './types'

const BASE_URL = '/api/v1/purchase/purchase-orders'

export const purchaseOrdersApi = {
  async search(page = 1, pageSize = 20, supplierId?: string, sourceSupplierQuotationId?: string): Promise<PagedResult<PurchaseOrderDto>> {
    const response = await http.get<ApiResponse<PagedResult<PurchaseOrderDto>>>(BASE_URL, {
      params: { page, pageSize, supplierId, sourceSupplierQuotationId }
    })
    return response.data.data
  },

  async getById(id: string): Promise<PurchaseOrderDto> {
    const response = await http.get<ApiResponse<PurchaseOrderDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async createFromSupplierQuotation(request: CreatePurchaseOrderFromSupplierQuotationRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async createManual(request: CreateManualPurchaseOrderRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/manual`, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  },

  async revise(id: string, request: RevisePurchaseOrderRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/revise`, request)
    return response.data.data
  },

  async getOutstandingLines(supplierQuotationId: string): Promise<OutstandingSupplierQuotationLineDto[]> {
    const response = await http.get<ApiResponse<OutstandingSupplierQuotationLineDto[]>>(
      `/api/v1/purchase/supplier-quotations/${supplierQuotationId}/outstanding-lines`
    )
    return response.data.data
  }
}

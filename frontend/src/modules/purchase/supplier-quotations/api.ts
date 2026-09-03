import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type {
  CreateSupplierQuotationRequest,
  ReviseSupplierQuotationRequest,
  SupplierQuotationComparisonResultDto,
  SupplierQuotationDto
} from './types'

const BASE_URL = '/api/v1/purchase/supplier-quotations'

export const supplierQuotationsApi = {
  async search(page = 1, pageSize = 20, rfqId?: string, supplierId?: string): Promise<PagedResult<SupplierQuotationDto>> {
    const response = await http.get<ApiResponse<PagedResult<SupplierQuotationDto>>>(BASE_URL, {
      params: { page, pageSize, rfqId, supplierId }
    })
    return response.data.data
  },

  async getById(id: string): Promise<SupplierQuotationDto> {
    const response = await http.get<ApiResponse<SupplierQuotationDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateSupplierQuotationRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async submit(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/submit`)
  },

  async cancel(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/cancel`)
  },

  async revise(id: string, request: ReviseSupplierQuotationRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/revise`, request)
    return response.data.data
  },

  async compare(rfqId: string, priceWeight?: number, deliveryLeadTimeWeight?: number): Promise<SupplierQuotationComparisonResultDto> {
    const response = await http.get<ApiResponse<SupplierQuotationComparisonResultDto>>(
      `/api/v1/purchase/rfqs/${rfqId}/supplier-quotations/comparison`,
      { params: { priceWeight, deliveryLeadTimeWeight } }
    )
    return response.data.data
  }
}

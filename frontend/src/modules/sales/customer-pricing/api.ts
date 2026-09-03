import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { CreateCustomerPriceRequest, CustomerPriceDto, UpdateCustomerPriceRequest } from './types'

const BASE_URL = '/api/v1/sales/customer-prices'

export const customerPricesApi = {
  async search(
    page = 1,
    pageSize = 20,
    keyword?: string,
    status?: string,
    customerId?: string,
    productId?: string
  ): Promise<PagedResult<CustomerPriceDto>> {
    const response = await http.get<ApiResponse<PagedResult<CustomerPriceDto>>>(BASE_URL, {
      params: {
        page,
        pageSize,
        keyword: keyword || undefined,
        status: status || undefined,
        customerId: customerId || undefined,
        productId: productId || undefined
      }
    })
    return response.data.data
  },

  async getById(id: string): Promise<CustomerPriceDto> {
    const response = await http.get<ApiResponse<CustomerPriceDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateCustomerPriceRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateCustomerPriceRequest): Promise<void> {
    await http.put(`${BASE_URL}/${id}`, request)
  },

  async activate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/deactivate`)
  },

  async archive(id: string): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/archive`)
  }
}

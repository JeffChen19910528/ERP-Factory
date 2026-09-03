import { http, type ApiResponse, type PagedResult } from '../../../../api/http'
import type { AssignDeviceRequest, DeviceOnlineStatusDto, RegisterDeviceRequest, RfDeviceDto } from './types'

const BASE_URL = '/api/v1/rf-devices'

export const rfDevicesApi = {
  async search(page = 1, pageSize = 20): Promise<PagedResult<RfDeviceDto>> {
    const response = await http.get<ApiResponse<PagedResult<RfDeviceDto>>>(BASE_URL, {
      params: { page, pageSize }
    })
    return response.data.data
  },

  async getById(id: string): Promise<RfDeviceDto> {
    const response = await http.get<ApiResponse<RfDeviceDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async getOnlineStatus(id: string): Promise<DeviceOnlineStatusDto> {
    const response = await http.get<ApiResponse<DeviceOnlineStatusDto>>(`${BASE_URL}/${id}/online-status`)
    return response.data.data
  },

  async register(request: RegisterDeviceRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async activate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/activate`)
  },

  async deactivate(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/deactivate`)
  },

  async retire(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/retire`)
  },

  async assign(id: string, request: AssignDeviceRequest): Promise<void> {
    await http.post(`${BASE_URL}/${id}/assign`, request)
  },

  async unassign(id: string): Promise<void> {
    await http.post(`${BASE_URL}/${id}/unassign`)
  }
}

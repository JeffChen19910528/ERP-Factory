import { http, type ApiResponse, type PagedResult } from '../../../../api/http'
import type {
  AddDashboardWidgetRequest,
  CreateDashboardDefinitionRequest,
  DashboardDataDto,
  DashboardDefinitionDto,
  DrillDownTargetDto,
  UpdateDashboardDefinitionRequest
} from './types'

const BASE_URL = '/api/v1/core/dashboards'

export const dashboardDefinitionsApi = {
  async search(page = 1, pageSize = 20, category?: string, status?: string): Promise<PagedResult<DashboardDefinitionDto>> {
    const response = await http.get<ApiResponse<PagedResult<DashboardDefinitionDto>>>(BASE_URL, {
      params: { page, pageSize, category: category || undefined, status: status || undefined }
    })
    return response.data.data
  },

  async getById(id: string): Promise<DashboardDefinitionDto> {
    const response = await http.get<ApiResponse<DashboardDefinitionDto>>(`${BASE_URL}/${id}`)
    return response.data.data
  },

  async create(request: CreateDashboardDefinitionRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(BASE_URL, request)
    return response.data.data
  },

  async update(id: string, request: UpdateDashboardDefinitionRequest): Promise<void> {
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
  },

  async addWidget(id: string, request: AddDashboardWidgetRequest): Promise<string> {
    const response = await http.post<ApiResponse<string>>(`${BASE_URL}/${id}/widgets`, request)
    return response.data.data
  },

  async removeWidget(id: string, widgetId: string): Promise<void> {
    await http.delete(`${BASE_URL}/${id}/widgets/${widgetId}`)
  },

  async repositionWidget(id: string, widgetId: string, row: number, column: number, width: number, height: number): Promise<void> {
    await http.patch(`${BASE_URL}/${id}/widgets/${widgetId}/reposition`, { row, column, width, height })
  },

  async getData(id: string): Promise<DashboardDataDto> {
    const response = await http.get<ApiResponse<DashboardDataDto>>(`${BASE_URL}/${id}/data`)
    return response.data.data
  },

  async getWidgetDrillDownTarget(id: string, widgetId: string): Promise<DrillDownTargetDto> {
    const response = await http.get<ApiResponse<DrillDownTargetDto>>(`${BASE_URL}/${id}/widgets/${widgetId}/drilldown`)
    return response.data.data
  }
}

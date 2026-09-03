import { http, type ApiResponse, type PagedResult } from '../../../api/http'
import type { AttachmentDto, AttachmentVersionDto } from './types'

const BASE_URL = '/api/v1/core/attachments'

/**
 * Generic, platform-wide file attachment client. Any module's views (RFQ, Purchase Order, Sales Order,
 * Customer, Supplier, and future ones) embed AttachmentPanel.vue against this api instead of building
 * their own upload/download plumbing - see AttachmentPanel.vue's own doc comment.
 */
export const attachmentsApi = {
  async upload(entityType: string, entityId: string, file: File, description?: string): Promise<string> {
    const formData = new FormData()
    formData.append('EntityType', entityType)
    formData.append('EntityId', entityId)
    if (description) {
      formData.append('Description', description)
    }
    formData.append('File', file)

    const response = await http.post<ApiResponse<string>>(BASE_URL, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    })
    return response.data.data
  },

  async uploadVersion(attachmentId: string, file: File): Promise<number> {
    const formData = new FormData()
    formData.append('File', file)

    const response = await http.post<ApiResponse<number>>(`${BASE_URL}/${attachmentId}/versions`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    })
    return response.data.data
  },

  async listByEntity(entityType: string, entityId: string, page = 1, pageSize = 20): Promise<PagedResult<AttachmentDto>> {
    const response = await http.get<ApiResponse<PagedResult<AttachmentDto>>>(BASE_URL, {
      params: { entityType, entityId, page, pageSize }
    })
    return response.data.data
  },

  async listVersions(attachmentId: string): Promise<AttachmentVersionDto[]> {
    const response = await http.get<ApiResponse<AttachmentVersionDto[]>>(`${BASE_URL}/${attachmentId}/versions`)
    return response.data.data
  },

  async remove(attachmentId: string): Promise<void> {
    await http.delete(`${BASE_URL}/${attachmentId}`)
  },

  async download(attachmentId: string, version?: number): Promise<Blob> {
    const response = await http.get(`${BASE_URL}/${attachmentId}/download`, {
      params: version ? { version } : undefined,
      responseType: 'blob'
    })
    return response.data
  }
}

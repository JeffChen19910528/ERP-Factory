/** Mirrors ERP.Modules.Attachment.Application.Attachments.Dtos (backend is the source of truth). */
export interface AttachmentVersionDto {
  versionNumber: number
  fileName: string
  contentType: string
  sizeBytes: number
  contentHash: string
  uploadedBy: string
  uploadedAt: string
}

export interface AttachmentDto {
  id: string
  entityType: string
  entityId: string
  fileName: string
  description: string | null
  currentVersionNumber: number
  sizeBytes: number
  contentType: string
  createdBy: string
  createdAt: string
  versions: AttachmentVersionDto[]
}

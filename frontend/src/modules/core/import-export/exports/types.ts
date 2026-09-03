/** Mirrors ERP.Modules.ImportExport.Application.ExportBatches (backend is the source of truth). */
export type ExportFileFormat = 'Csv' | 'Excel'

export interface ExportBatchDto {
  id: string
  entityKey: string
  status: string
  format: ExportFileFormat
  requestedBy: string
  requestedByName: string
  requestedAt: string
  completedAt: string | null
  isAsync: boolean
  errorMessage: string | null
}

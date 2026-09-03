/** Mirrors ERP.Modules.ImportExport.Application.ImportBatches (backend is the source of truth). */
export type ImportFileFormat = 'Csv' | 'Excel'

export type ImportBatchStatus = 'Uploaded' | 'Validated' | 'Committed' | 'Failed' | 'RolledBack'

export interface ImportBatchRowDto {
  rowNumber: number
  operation: 'Created' | 'Updated' | 'Failed' | 'Skipped'
  entityId: string | null
  errorMessage: string | null
  isRolledBack: boolean
  rollbackErrorMessage: string | null
}

export interface ImportBatchDto {
  id: string
  entityKey: string
  originalFileName: string
  format: ImportFileFormat
  status: ImportBatchStatus
  requestedBy: string
  requestedByName: string
  uploadedAt: string
  validatedAt: string | null
  totalRowCount: number
  validRowCount: number
  invalidRowCount: number
  committedAt: string | null
  committedRowCount: number
  failedRowCount: number
  rolledBackAt: string | null
  errorMessage: string | null
  rows: ImportBatchRowDto[]
}

export interface ImportRowValidationResultDto {
  rowNumber: number
  fieldErrors: string[]
  isDuplicateWithinFile: boolean
  isDuplicateWithExisting: boolean
  isValid: boolean
}

export interface ImportValidationReportDto {
  totalRowCount: number
  validRowCount: number
  invalidRowCount: number
  rows: ImportRowValidationResultDto[]
}

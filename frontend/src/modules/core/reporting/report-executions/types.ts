/** Mirrors ERP.Modules.Reporting.Application.ReportExecutions.Dtos (backend is the source of truth). */
export type ReportOutputFormat = 'Csv' | 'Excel' | 'Pdf'

export interface ReportExecutionParameterDto {
  name: string
  value: string
}

export interface ReportExecutionDto {
  id: string
  reportDefinitionId: string
  requestedBy: string
  requestedByName: string
  requestedAt: string
  startedAt: string | null
  completedAt: string | null
  status: string
  outputFormat: ReportOutputFormat
  isScheduled: boolean
  resultFileReference: string | null
  errorMessage: string | null
  parameters: ReportExecutionParameterDto[]
}

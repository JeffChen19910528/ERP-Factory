/** Mirrors ERP.Modules.Reporting.Application.ReportSchedules.Dtos (backend is the source of truth). */
import type { ReportOutputFormat } from '../report-executions/types'

export interface ReportScheduleParameterDto {
  name: string
  value: string
}

export interface ReportScheduleDto {
  id: string
  reportDefinitionId: string
  name: string
  cronExpression: string
  outputFormat: ReportOutputFormat
  recipientEmail: string
  status: string
  parameters: ReportScheduleParameterDto[]
}

export interface CreateReportScheduleRequest {
  reportDefinitionId: string
  name: string
  cronExpression: string
  parameters: Record<string, string>
  outputFormat: ReportOutputFormat
  recipientEmail: string
}

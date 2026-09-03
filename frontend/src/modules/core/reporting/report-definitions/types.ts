/** Mirrors ERP.Modules.Reporting.Application.ReportDefinitions.Dtos (backend is the source of truth). */
export type ReportParameterType = 'String' | 'Number' | 'Date' | 'Boolean'

export interface ReportTemplateColumn {
  fieldName: string
  displayLabel: string
  order: number
  format: string | null
}

export interface ReportTemplate {
  columns: ReportTemplateColumn[]
  groupByFields: string[]
  sortByField: string | null
  sortDescending: boolean
}

export interface ReportParameterInput {
  name: string
  dataType: ReportParameterType
  required: boolean
  defaultValue: string | null
}

export interface ReportParameterDto {
  id: string
  name: string
  dataType: ReportParameterType
  required: boolean
  defaultValue: string | null
}

export interface ReportDefinitionDto {
  id: string
  code: string
  name: string
  description: string | null
  providerKey: string
  template: ReportTemplate
  status: string
  parameters: ReportParameterDto[]
}

export interface CreateReportDefinitionRequest {
  code: string
  name: string
  description: string | null
  providerKey: string
  template: ReportTemplate
  parameters: ReportParameterInput[]
}

export interface UpdateReportDefinitionRequest {
  name: string
  description: string | null
  providerKey: string
  template: ReportTemplate
  parameters: ReportParameterInput[]
}

/** Mirrors ERP.Modules.Dashboard.Application.DashboardDefinitions/DashboardData Dtos (backend is the source of truth). */
export type WidgetType = 'KpiCard' | 'Chart' | 'Table'
export type ChartType = 'Line' | 'Bar' | 'Pie' | 'Donut'
export type KpiAggregation = 'Sum' | 'Count' | 'Average' | 'Min' | 'Max'
export type DrillDownTargetType = 'None' | 'ReportDefinition' | 'DashboardDefinition'

export interface WidgetParameterValue {
  name: string
  value: string
}

export interface WidgetSeriesColumn {
  columnName: string
  seriesLabel: string
  order: number
}

export interface DashboardWidgetDto {
  id: string
  widgetType: WidgetType
  title: string
  providerKey: string
  valueColumn: string | null
  aggregation: KpiAggregation | null
  comparePriorPeriod: boolean
  chartType: ChartType | null
  labelColumn: string | null
  row: number
  column: number
  width: number
  height: number
  refreshIntervalSeconds: number | null
  drillDownTargetType: DrillDownTargetType
  drillDownTargetId: string | null
  parameterValues: WidgetParameterValue[]
  seriesColumns: WidgetSeriesColumn[]
}

export interface DashboardLayoutDto {
  columnCount: number
  rowHeightPx: number
  gapPx: number
}

export interface DashboardDefinitionDto {
  id: string
  code: string
  name: string
  category: string
  description: string | null
  layout: DashboardLayoutDto
  requiredPermission: string | null
  status: string
  widgets: DashboardWidgetDto[]
}

export interface CreateDashboardDefinitionRequest {
  code: string
  name: string
  category: string
  description: string | null
  columnCount: number | null
  rowHeightPx: number | null
  gapPx: number | null
  requiredPermission: string | null
}

export interface UpdateDashboardDefinitionRequest {
  name: string
  category: string
  description: string | null
  columnCount: number | null
  rowHeightPx: number | null
  gapPx: number | null
  requiredPermission: string | null
}

export interface AddDashboardWidgetRequest {
  widgetType: WidgetType
  title: string
  providerKey: string
  valueColumn: string | null
  aggregation: KpiAggregation | null
  comparePriorPeriod: boolean
  chartType: ChartType | null
  labelColumn: string | null
  row: number
  column: number
  width: number
  height: number
  refreshIntervalSeconds: number | null
  drillDownTargetType: DrillDownTargetType
  drillDownTargetId: string | null
  parameterValues: WidgetParameterValue[]
  seriesColumns: WidgetSeriesColumn[]
}

// --- Runtime rendering payload (GetDashboardDataQuery) ---

export interface KpiWidgetData {
  value: number
  priorPeriodValue: number | null
  deltaPercentage: number | null
}

export interface ChartSeries {
  name: string
  values: (number | null)[]
}

export interface ChartWidgetData {
  labels: string[]
  series: ChartSeries[]
}

export interface TableWidgetData {
  columns: string[]
  rows: Record<string, unknown>[]
}

export interface WidgetDataDto {
  widgetId: string
  widgetType: WidgetType
  title: string
  row: number
  column: number
  width: number
  height: number
  refreshIntervalSeconds: number | null
  drillDownTargetType: DrillDownTargetType
  drillDownTargetId: string | null
  kpi: KpiWidgetData | null
  chart: ChartWidgetData | null
  table: TableWidgetData | null
  errorMessage: string | null
}

export interface DashboardDataDto {
  dashboardDefinitionId: string
  code: string
  name: string
  evaluatedAt: string
  widgets: WidgetDataDto[]
}

export interface DrillDownTargetDto {
  targetType: DrillDownTargetType
  targetId: string | null
}

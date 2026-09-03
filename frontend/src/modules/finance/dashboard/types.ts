import type { AddDashboardWidgetRequest, ChartType, KpiAggregation, WidgetType } from '../../core/dashboard/dashboard-definitions/types'

/**
 * Financial Dashboard sprint. This module owns zero rendering/CRUD logic of its own - it is a thin,
 * Finance-flavoured skin over the Core Dashboard Framework (../../core/dashboard/dashboard-definitions,
 * ../../core/dashboard/components/DashboardRenderer.vue), exactly like ExchangeDifferenceDashboardView and
 * ClosingDashboardView are thin skins over their own Finance reports. Nothing here computes financial data;
 * every number is fetched from GetDashboardDataQuery (via dashboardDefinitionsApi.getData) and rendered by
 * DashboardRenderer.vue.
 *
 * ProviderKey / column names mirror the 11 IReportDataProvider implementations registered under
 * src/Modules/Finance/ERP.Modules.Finance.Application/Dashboard/Providers (backend is the source of truth -
 * verified by reading each provider's GetSchemaAsync directly, not guessed).
 */

/** The single well-known DashboardDefinition.Code this view looks for. CreateDashboardDefinitionCommand
 * only constrains Code to NotEmpty + MaximumLength(50) (no format/regex), so this is a naming convention,
 * not a backend rule. */
export const FINANCE_OVERVIEW_DASHBOARD_CODE = 'Finance.Overview'
export const FINANCE_OVERVIEW_DASHBOARD_NAME = 'Finance Overview'
export const FINANCE_OVERVIEW_DASHBOARD_CATEGORY = 'Finance'

/** Gates DashboardDefinition.RequiredPermission on the created definition itself (checked by
 * GetDashboardDataQuery); see FinancePermissionCodes.FinanceDashboardRead's doc comment on the backend. */
export const FINANCE_DASHBOARD_READ_PERMISSION = 'Finance.Dashboard.Read'

export type FinanceDashboardProviderKey =
  | 'Finance.CashBalance'
  | 'Finance.BankBalance'
  | 'Finance.AccountsReceivableAging'
  | 'Finance.AccountsPayableAging'
  | 'Finance.IncomeStatementSummary'
  | 'Finance.BudgetVsActual'
  | 'Finance.FixedAssetSummary'
  | 'Finance.ExchangeGainLoss'
  | 'Finance.TaxPosition'
  | 'Finance.ClosingStatus'
  | 'Finance.RecentActivity'

/** Presentation-only navigation target for a widget's "View Details" link. This is deliberately NOT wired
 * through DashboardWidget.DrillDownTargetType/DrillDownTargetId - that enum only supports
 * None/ReportDefinition/DashboardDefinition on the backend (DrillDownTargetType), so it has no way to point
 * at an arbitrary Finance route. Each target below was verified to exist in src/router/index.ts before
 * being mapped. */
export const PROVIDER_DRILLDOWN_ROUTES: Record<FinanceDashboardProviderKey, string> = {
  'Finance.CashBalance': 'finance-cash-accounts',
  'Finance.BankBalance': 'finance-bank-accounts',
  'Finance.AccountsReceivableAging': 'finance-customer-invoices',
  'Finance.AccountsPayableAging': 'finance-supplier-invoices',
  'Finance.IncomeStatementSummary': 'finance-trial-balance',
  'Finance.BudgetVsActual': 'finance-budgets',
  'Finance.FixedAssetSummary': 'finance-fixed-assets',
  'Finance.ExchangeGainLoss': 'finance-exchange-difference-dashboard',
  'Finance.TaxPosition': 'finance-tax-postings',
  'Finance.ClosingStatus': 'finance-closing-dashboard',
  'Finance.RecentActivity': 'finance-vouchers'
}

/** Static widget-authoring template used only by the one-time "Set Up Finance Dashboard" provisioning flow
 * (FinancialDashboardView.vue). `parameterValues` is a factory rather than a fixed array because 4 of the 11
 * providers declare a required `fiscalPeriodId` parameter (BudgetVsActual, ExchangeGainLoss, TaxPosition,
 * IncomeStatementSummary - confirmed against each provider's GetSchemaAsync) that must be supplied with a
 * real Fiscal Period id at setup time; the other 7 take no parameters or only an optional `asOfDate` that
 * defaults sensibly to today on the backend, so none is supplied here. */
export interface FinanceDashboardWidgetTemplate {
  widgetType: WidgetType
  title: string
  providerKey: FinanceDashboardProviderKey
  valueColumn: string | null
  aggregation: KpiAggregation | null
  chartType: ChartType | null
  labelColumn: string | null
  row: number
  column: number
  width: number
  height: number
  seriesColumns: { columnName: string; seriesLabel: string; order: number }[]
  requiresFiscalPeriod: boolean
}

export const FINANCE_OVERVIEW_WIDGET_TEMPLATES: FinanceDashboardWidgetTemplate[] = [
  {
    widgetType: 'KpiCard', title: 'Cash Balance', providerKey: 'Finance.CashBalance',
    valueColumn: 'CurrentBalance', aggregation: 'Sum', chartType: null, labelColumn: null,
    row: 0, column: 0, width: 2, height: 2, seriesColumns: [], requiresFiscalPeriod: false
  },
  {
    widgetType: 'KpiCard', title: 'Bank Balance', providerKey: 'Finance.BankBalance',
    valueColumn: 'CurrentBalance', aggregation: 'Sum', chartType: null, labelColumn: null,
    row: 0, column: 2, width: 2, height: 2, seriesColumns: [], requiresFiscalPeriod: false
  },
  {
    widgetType: 'KpiCard', title: 'Fixed Asset Net Book Value', providerKey: 'Finance.FixedAssetSummary',
    valueColumn: 'NetBookValue', aggregation: 'Sum', chartType: null, labelColumn: null,
    row: 0, column: 4, width: 2, height: 2, seriesColumns: [], requiresFiscalPeriod: false
  },
  {
    widgetType: 'KpiCard', title: 'Net Tax Position', providerKey: 'Finance.TaxPosition',
    valueColumn: 'NetTax', aggregation: 'Sum', chartType: null, labelColumn: null,
    row: 0, column: 6, width: 2, height: 2, seriesColumns: [], requiresFiscalPeriod: true
  },
  {
    widgetType: 'KpiCard', title: 'Net Income (Period)', providerKey: 'Finance.IncomeStatementSummary',
    valueColumn: 'Amount', aggregation: 'Sum', chartType: null, labelColumn: null,
    row: 0, column: 8, width: 2, height: 2, seriesColumns: [], requiresFiscalPeriod: true
  },
  {
    widgetType: 'Chart', title: 'Exchange Gain / Loss by Currency', providerKey: 'Finance.ExchangeGainLoss',
    valueColumn: null, aggregation: null, chartType: 'Bar', labelColumn: 'CurrencyId',
    row: 2, column: 0, width: 6, height: 3,
    seriesColumns: [
      { columnName: 'RealizedGain', seriesLabel: 'Realized Gain', order: 0 },
      { columnName: 'RealizedLoss', seriesLabel: 'Realized Loss', order: 1 },
      { columnName: 'UnrealizedGain', seriesLabel: 'Unrealized Gain', order: 2 },
      { columnName: 'UnrealizedLoss', seriesLabel: 'Unrealized Loss', order: 3 }
    ],
    requiresFiscalPeriod: true
  },
  {
    widgetType: 'Table', title: 'Closing Status', providerKey: 'Finance.ClosingStatus',
    valueColumn: null, aggregation: null, chartType: null, labelColumn: null,
    row: 2, column: 6, width: 6, height: 3, seriesColumns: [], requiresFiscalPeriod: false
  },
  {
    widgetType: 'Table', title: 'Accounts Receivable Aging', providerKey: 'Finance.AccountsReceivableAging',
    valueColumn: null, aggregation: null, chartType: null, labelColumn: null,
    row: 5, column: 0, width: 6, height: 4, seriesColumns: [], requiresFiscalPeriod: false
  },
  {
    widgetType: 'Table', title: 'Accounts Payable Aging', providerKey: 'Finance.AccountsPayableAging',
    valueColumn: null, aggregation: null, chartType: null, labelColumn: null,
    row: 5, column: 6, width: 6, height: 4, seriesColumns: [], requiresFiscalPeriod: false
  },
  {
    widgetType: 'Table', title: 'Budget vs Actual', providerKey: 'Finance.BudgetVsActual',
    valueColumn: null, aggregation: null, chartType: null, labelColumn: null,
    row: 9, column: 0, width: 6, height: 4, seriesColumns: [], requiresFiscalPeriod: true
  },
  {
    widgetType: 'Table', title: 'Recent Activity', providerKey: 'Finance.RecentActivity',
    valueColumn: null, aggregation: null, chartType: null, labelColumn: null,
    row: 9, column: 6, width: 6, height: 4, seriesColumns: [], requiresFiscalPeriod: false
  }
]

/** Builds the AddDashboardWidgetRequest for one template, given the Fiscal Period id to use for every
 * widget whose provider declares a required `fiscalPeriodId` parameter. DrillDownTargetType is always
 * 'None' - see PROVIDER_DRILLDOWN_ROUTES's own doc comment for why. */
export function buildAddWidgetRequest(template: FinanceDashboardWidgetTemplate, fiscalPeriodId: string): AddDashboardWidgetRequest {
  return {
    widgetType: template.widgetType,
    title: template.title,
    providerKey: template.providerKey,
    valueColumn: template.valueColumn,
    aggregation: template.aggregation,
    comparePriorPeriod: false,
    chartType: template.chartType,
    labelColumn: template.labelColumn,
    row: template.row,
    column: template.column,
    width: template.width,
    height: template.height,
    refreshIntervalSeconds: null,
    drillDownTargetType: 'None',
    drillDownTargetId: null,
    parameterValues: template.requiresFiscalPeriod ? [{ name: 'fiscalPeriodId', value: fiscalPeriodId }] : [],
    seriesColumns: template.seriesColumns
  }
}

/** The ProviderKeys whose ParameterValues carry `fiscalPeriodId` - used by FinancialDashboardView's
 * "Reconfigure Period" action to know which already-provisioned widgets to update when the user picks a
 * different Fiscal Period. See that view's own doc comment for why this exists instead of a per-request
 * parameter override (GetDashboardDataQuery takes no parameters - confirmed on the backend). */
export const FISCAL_PERIOD_PARAMETERIZED_PROVIDER_KEYS: ReadonlySet<FinanceDashboardProviderKey> = new Set([
  'Finance.BudgetVsActual',
  'Finance.ExchangeGainLoss',
  'Finance.TaxPosition',
  'Finance.IncomeStatementSummary'
])

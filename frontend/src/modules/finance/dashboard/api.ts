import { http } from '../../../api/http'
import { dashboardDefinitionsApi } from '../../core/dashboard/dashboard-definitions/api'
import type {
  ChartType,
  DashboardDataDto,
  DashboardDefinitionDto,
  DrillDownTargetType,
  KpiAggregation,
  WidgetParameterValue,
  WidgetSeriesColumn,
  WidgetType
} from '../../core/dashboard/dashboard-definitions/types'
import {
  FINANCE_OVERVIEW_DASHBOARD_CATEGORY,
  FINANCE_OVERVIEW_DASHBOARD_CODE,
  FINANCE_OVERVIEW_DASHBOARD_NAME,
  FINANCE_OVERVIEW_WIDGET_TEMPLATES,
  buildAddWidgetRequest
} from './types'

const DASHBOARDS_BASE_URL = '/api/v1/core/dashboards'

/** Mirrors ERP.Modules.Dashboard.Api.Contracts.UpdateDashboardWidgetRequest exactly (verified by reading
 * DashboardWidgetRequests.cs directly). The Core Dashboard Framework's own dashboard-definitions/api.ts does
 * not expose an updateWidget client function yet (only add/remove/reposition), and per this task's hard
 * constraints that framework module is never modified - so this one Finance-local function calls the
 * existing PUT /widgets/{widgetId} endpoint directly, the same way every other Finance api.ts file talks to
 * `http` for endpoints its own module owns. */
interface UpdateDashboardWidgetRequest {
  widgetType: WidgetType
  title: string
  providerKey: string
  valueColumn: string | null
  aggregation: KpiAggregation | null
  comparePriorPeriod: boolean
  chartType: ChartType | null
  labelColumn: string | null
  refreshIntervalSeconds: number | null
  drillDownTargetType: DrillDownTargetType
  drillDownTargetId: string | null
  parameterValues: WidgetParameterValue[]
  seriesColumns: WidgetSeriesColumn[]
}

async function updateWidget(dashboardId: string, widgetId: string, request: UpdateDashboardWidgetRequest): Promise<void> {
  await http.put(`${DASHBOARDS_BASE_URL}/${dashboardId}/widgets/${widgetId}`, request)
}

/**
 * Finance's own thin skin over the Core Dashboard Framework (see types.ts's own doc comment). Every CRUD /
 * data-fetch call is delegated straight to dashboardDefinitionsApi (../../core/dashboard/dashboard-definitions/api)
 * - nothing here talks to a Finance-owned endpoint except the one-off updateWidget above, which exists only
 * because the framework's own client doesn't expose it yet.
 */
export const financeDashboardApi = {
  /** Looks up the well-known "Finance.Overview" DashboardDefinition by Code. Returns null when it has never
   * been provisioned - the view then offers the "Set Up Finance Dashboard" flow (permission-gated). Search
   * is paged; a Code lookup only ever needs page 1 with a small page size since Codes are unique per tenant
   * (CreateDashboardDefinitionCommandHandler.CodeExistsAsync). */
  async findOverviewDefinition(): Promise<DashboardDefinitionDto | null> {
    const result = await dashboardDefinitionsApi.search(1, 50, FINANCE_OVERVIEW_DASHBOARD_CATEGORY)
    return result.items.find((d) => d.code === FINANCE_OVERVIEW_DASHBOARD_CODE) ?? null
  },

  /** Provisions the Finance Overview dashboard end-to-end: Create -> AddWidget x 11 -> Activate. Returns the
   * new DashboardDefinition's id. Any failure partway through leaves a Draft definition with a subset of
   * widgets behind (the backend has no cross-request transaction spanning these calls) - callers should
   * treat that as recoverable by re-running setup against the existing Draft rather than as data loss;
   * FinancialDashboardView surfaces the error and lets the user retry. */
  async setupOverviewDashboard(fiscalPeriodId: string): Promise<string> {
    const dashboardId = await dashboardDefinitionsApi.create({
      code: FINANCE_OVERVIEW_DASHBOARD_CODE,
      name: FINANCE_OVERVIEW_DASHBOARD_NAME,
      category: FINANCE_OVERVIEW_DASHBOARD_CATEGORY,
      description: 'Company-wide Finance summary: cash & bank position, receivables/payables aging, budget performance, fixed assets, exchange gain/loss, tax position, closing status and recent activity.',
      columnCount: 12,
      rowHeightPx: null,
      gapPx: null,
      requiredPermission: null
    })

    for (const template of FINANCE_OVERVIEW_WIDGET_TEMPLATES) {
      await dashboardDefinitionsApi.addWidget(dashboardId, buildAddWidgetRequest(template, fiscalPeriodId))
    }

    await dashboardDefinitionsApi.activate(dashboardId)

    return dashboardId
  },

  /** "Reconfigure Period" - the 4 widgets whose provider requires a `fiscalPeriodId` parameter
   * (BudgetVsActual, ExchangeGainLoss, TaxPosition, IncomeStatementSummary) have that value fixed on the
   * DashboardWidget entity at authoring time, not supplied per-request: GetDashboardDataQuery takes only a
   * DashboardDefinitionId (confirmed by reading GetDashboardDataQuery.cs), so there is no request-time
   * parameter override to hook into. Changing the reporting period for those widgets means updating each
   * widget's stored ParameterValues via UpdateDashboardWidgetCommand (PUT .../widgets/{widgetId}), which is
   * what this does - one PUT per already-provisioned parameterized widget, using its own current
   * configuration for every field except ParameterValues. */
  async reconfigureFiscalPeriod(definition: DashboardDefinitionDto, providerKeys: ReadonlySet<string>, fiscalPeriodId: string): Promise<void> {
    const targets = definition.widgets.filter((w) => providerKeys.has(w.providerKey))

    for (const widget of targets) {
      await updateWidget(definition.id, widget.id, {
        widgetType: widget.widgetType,
        title: widget.title,
        providerKey: widget.providerKey,
        valueColumn: widget.valueColumn,
        aggregation: widget.aggregation,
        comparePriorPeriod: widget.comparePriorPeriod,
        chartType: widget.chartType,
        labelColumn: widget.labelColumn,
        refreshIntervalSeconds: widget.refreshIntervalSeconds,
        drillDownTargetType: widget.drillDownTargetType,
        drillDownTargetId: widget.drillDownTargetId,
        parameterValues: [{ name: 'fiscalPeriodId', value: fiscalPeriodId }],
        seriesColumns: widget.seriesColumns
      })
    }
  },

  async getData(dashboardId: string): Promise<DashboardDataDto> {
    return dashboardDefinitionsApi.getData(dashboardId)
  }
}

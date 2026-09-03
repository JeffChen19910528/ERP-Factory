# Dashboard Framework (`ERP.Modules.Dashboard`)

Platform/Core module, schema `dashboard`. Part of Phase 3.2 - Platform Foundation Wave 1, the second of
three shared engines (Reporting Engine, Dashboard Framework, Import/Export Framework) built once, generically,
instead of a one-off dashboard per business module.

## Purpose

A **Dashboard Definition** is an administratively-configured, reusable collection of **Widgets** (KPI
cards, charts, tables) arranged on a grid. This is platform infrastructure, not a business feature - no
module-specific dashboard (Sales/Inventory/etc.) was built or migrated in this pass. The two demonstration
widgets proving the framework end-to-end are sourced from **Audit Log** and **Reporting Engine's own
execution history** - both platform/Core capabilities, not business modules.

## Reusing Reporting Engine's provider registry (not duplicating it)

Reporting Engine already solved "how does a module let an admin build a report/dashboard against its data
without Reporting/Dashboard ever referencing that module's code": `IReportDataProvider` (a stable
`ProviderKey`, a declared `ReportProviderSchema` of columns/parameters, and a `GetDataAsync` returning a
generic `ReportDataResult`), resolved by `IReportDataProviderRegistry`, which aggregates every
`IReportDataProvider` any module's own DI extension registers.

The Dashboard Framework reuses this **verbatim**, via a **direct project reference** from
`ERP.Modules.Dashboard.Application` to `ERP.Modules.Reporting.Application` (not HTTP): both are Core
modules living in the same Host process, and module-boundary-standard.md's "Core modules ... may be
referenced by all modules" is the same reasoning Reporting Engine itself used for its own direct reference
to `Audit.Application`. Reporting's own files are never modified.

A `DashboardWidget`'s `ProviderKey` points at the exact same registered provider a `ReportDefinition` could
use - **register one provider, get both a report and a dashboard widget for free.** `ReportParameterSchemaValidator`
(Reporting's own) validates a widget's runtime parameter values against the provider's schema; no second,
duplicate validator was built.

Two providers back the demonstration dashboard:

- `Core.AuditLog` (`AuditLogReportDataProvider`) - Reporting Engine's own existing provider, untouched.
- `Core.ReportExecutionHistory` (`ReportExecutionHistoryReportDataProvider`, new, lives in
  `Dashboard.Application`) - sources Reporting Engine's own execution history by dispatching Reporting's
  existing `SearchExecutionHistoryQuery` through the shared in-process `ISender`, mirroring
  `AuditLogReportDataProvider`'s own technique exactly. Registered into the *same* `IReportDataProviderRegistry`
  Reporting's `AddReportingApplication()` builds - Dashboard's own `AddDashboardApplication()` deliberately
  does **not** re-register `IReportDataProviderRegistry` itself (that would shadow Reporting's registration
  and silently lose every provider registered by any other module); it only adds its own
  `IReportDataProvider` implementation to the same DI container. This works regardless of module
  registration order in `Program.cs`, since the registry resolves its `IEnumerable<IReportDataProvider>`
  lazily on first use, long after every module's own `AddXModule()` call has run.

## Domain model

- **`DashboardDefinition`** (aggregate root, Tenant-owned) - `Code`/`Name`/`Category`/`Description`, a
  `DashboardLayout` (grid-wide config: column count / row height / gap, JSON column - the same "JSON
  allowed for Configuration/Metadata" exception `ReportTemplate` used), an optional `RequiredPermission`,
  `Status` (`Draft -> Active <-> Inactive -> Archived`), owned collection of `DashboardWidget`.
- **`DashboardWidget`** (owned entity, not a separate aggregate - a widget has no independent lifecycle or
  identity outside its dashboard, the same reasoning `ReportParameter` uses under `ReportDefinition`):
  `WidgetType` (KpiCard/Chart/Table), `Title`, `ProviderKey` + owned `ParameterValues`, and per-type
  configuration:
  - **KpiCard**: `ValueColumn`, `Aggregation` (`KpiAggregation`: Sum/Count/Average/Min/Max),
    `ComparePriorPeriod`.
  - **Chart**: `ChartType` (Line/Bar/Pie/Donut), `LabelColumn`, owned `SeriesColumns` (which provider
    columns plot as value series, with a display label and order - a chart may plot more than one series).
  - Grid position (`Row`/`Column`/`Width`/`Height`), `RefreshIntervalSeconds` (nullable, frontend
    auto-refresh hint), and a `DrillDownTarget` (`DrillDownTargetType`: None/ReportDefinition/DashboardDefinition
    + `DrillDownTargetId`) - **data, not per-widget navigation code**; the frontend resolves what to
    navigate to from this data.

**Design decision - one dashboard-wide layout, not a second per-widget position store:** the brief
describes both a `DashboardLayout` JSON blob "with grid position/size per widget" *and* per-widget
Position/Size fields. Storing the same position twice (once in a JSON blob keyed by widget id, once on the
widget row) is a consistency hazard with no offsetting benefit. This module keeps `DashboardLayout` to
dashboard-wide grid configuration only (column count / row height / gap - genuinely JSON/Configuration data
with no natural per-row home) and Position/Size live as normalized columns on `DashboardWidget`, the same
entity `RepositionDashboardWidgetCommand` mutates. This still satisfies "Dashboard Layouts" as a
requirement; a second, alternate named layout (e.g. "Compact") was judged speculative for this pass and was
not built - swapping `DashboardLayout` for a small owned collection of named layouts would be a
backward-compatible follow-up.

**Design decision - `RequiredPermission` on `DashboardDefinition`, not per-widget:** a dashboard's
visibility is a single admin decision at build time (the same reasoning Reporting Engine's own README
would apply to a `ReportDefinition`); per-widget permission would let a single dashboard partially render
for different viewers, which is not a requirement this pass needed and would meaningfully complicate the
render pipeline (partial payload shapes, "some widgets hidden" UX) for no requested benefit.

**Design decision - widget mutation is not restricted to Draft:** unlike the *header* fields
(`Update` requires Draft, matching Reporting/RuleEngine's precedent), `AddWidget`/`UpdateWidget`/
`RemoveWidget`/`RepositionWidget` are allowed in any non-Archived status. Dashboards commonly need widget
tweaks (repositioning, adding one more KPI) while Active in real usage, and the brief's own command list
does not restrict widget commands to Draft the way it explicitly does for the definition's own `Update`.

## Runtime evaluation (`GetDashboardDataQuery`)

Given a `DashboardDefinition` id: loads the definition (must be `Active`), checks the caller's
`ICurrentUserContext.HasPermission` against `RequiredPermission` if set (`UnauthorizedAccessException` ->
HTTP 403 via the shared `ExceptionHandlingMiddleware`, beyond the base `Dashboard.Definition.Read` CRUD
policy every endpoint already requires), then for every widget: resolves its `IReportDataProvider` via the
registry, calls `GetDataAsync`, and shapes the generic `ReportDataResult` per `WidgetType` using
`IDashboardEvaluationService` (pure, no I/O):

- **KpiCard**: `EvaluateKpi` collapses the tabular result to one scalar per `KpiAggregation` (Sum/Count/
  Average/Min/Max over `ValueColumn`, non-null values only; Count counts rows regardless of column).
  Providers themselves never pre-aggregate - they stay generic tabular data sources, exactly as Reporting
  Engine's own design requires.
- **Chart**: `ShapeChart` maps `LabelColumn` to a label axis and each declared `SeriesColumn` to a value
  series.
- **Table**: `ShapeTable` passes the provider's columns/rows through as-is.

A single widget's provider failure (misconfigured `ProviderKey`, provider exception) is caught and
surfaced as that widget's own `ErrorMessage` - it never fails the whole dashboard render.

**Prior-period comparison** (`ComparePriorPeriod` on a KpiCard) is convention-based: when the widget's
parameter values declare a `fromDate`/`toDate` pair (the same convention both demonstration providers use),
the immediately preceding period of equal length is re-queried and aggregated the same way. A provider using
different parameter names simply renders without a prior-period delta, never an error - documented as a
convention, not a universal mechanism.

`GetWidgetDrillDownTargetQuery` echoes a widget's declared `DrillDownTarget` back to the caller; resolving
the target's own current existence/permission is the frontend's responsibility when it separately fetches
that target.

## API

- `DashboardDefinitionsController` (`/api/v1/core/dashboards`) - CRUD + activate/deactivate/archive +
  widget add/update/remove/reposition.
- `DashboardDataController` (`/api/v1/core/dashboards/{id}/data`, `.../widgets/{widgetId}/drilldown`) - the
  runtime rendering surface, permission-checked per above.

Permissions: `Dashboard.Definition.Read/Create/Update/Activate/Deactivate/Archive`, `Dashboard.Widget.Manage`
(one permission for all four widget mutation commands - they always travel together administratively, the
same reasoning collapsing Add/Update/Remove/Reposition into one policy rather than four).

## Frontend

`frontend/src/modules/core/dashboard/` - `components/DashboardRenderer.vue` (the reusable rendering
component: any current or future module's dashboard is this same component fed a different
`DashboardDataDto`), `dashboard-definitions/` (List/Create/Detail admin pages, the Detail page doubling as
the widget editor and the live-render view). Widget parameter values / chart series columns are edited as
raw JSON in the admin form, the same precedent Reporting's own `ReportDefinitionCreateView` established for
its template/parameters, rather than a bespoke drag-and-drop builder.

**Chart rendering uses a small dependency-free inline-SVG bar renderer**, not a charting library - none is
installed in this repo's `package.json` (`chart.js`/PrimeVue `Chart` are not referenced anywhere in
`frontend/`). Swapping in a real charting library once one is adopted is a documented, low-risk follow-up;
it only touches `DashboardRenderer.vue`.

## Integration with Permission / Workflow / Audit / Notification

- **Permission**: every mutating command is permission-gated per above; `RequiredPermission` is an
  additional, data-driven visibility gate checked at render time (see above) - a Dashboard's visibility is
  itself a business/security decision, not just CRUD-gated like every other module's aggregate.
- **Audit**: every `DashboardDefinition`/`DashboardWidget` mutating command is `IAuditableCommand`, handled
  by the shared `AuditBehavior` pipeline exactly like every other module - no direct call into Audit.
- **Workflow**: not applicable. A dashboard has no approval step or long-running process to route through
  an approval chain - it is configuration, not a business document.
- **Notification**: not applicable. Unlike a scheduled report (which has an async completion event worth
  notifying about), a dashboard's `GetDashboardDataQuery` is a synchronous read with no completion event to
  announce.

## Known gaps

- **Existing per-module ad hoc dashboards were not migrated** onto this framework (Sales' Approval/
  Shipment/Sales-Return dashboards, Inventory's dashboard) - explicitly out of scope for this pass per the
  task brief; they continue to work exactly as before. Migrating them is future work.
- **Import/Export Framework** (the third Phase 3.2 capability) was not built in this pass.
- Prior-period comparison is convention-based (`fromDate`/`toDate` parameter names), not universal.
- The frontend's chart rendering is a minimal inline-SVG bar renderer pending a real charting library
  being adopted anywhere in this repo.
- No alternate named layout ("Compact" vs "Detailed") was built - a single flexible grid layout was judged
  sufficient; see the Domain model design-decision note above.
- The widget editor is a JSON-textarea admin form (matching Reporting's own precedent), not a drag-and-drop
  grid builder.
- No background auto-refresh scheduler consumes `RefreshIntervalSeconds` - it is currently a hint the
  frontend could poll on, not yet wired to any client-side timer or server-side push mechanism.

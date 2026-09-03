# Reporting Module

Owns the platform's **Reporting Engine** — Phase 3.2 (Platform Foundation Wave 1)'s first shared
capability. Per docs/standards/definition-of-done.md and CLAUDE.md, this is infrastructure any current or
future module plugs into; it does not implement any business-specific report. The single demonstration
report shipped with this pass queries **Audit Log** (`ERP.Modules.Audit`), itself a Core/platform
capability, never Sales/Inventory/RuleEngine/etc.

## Why a provider-registry, not raw SQL or dynamic expressions

A `ReportDefinition` never stores SQL or an expression string. docs/standards/security-standard.md's SQL
injection section — and this module's own even-stricter reading of it, since report definitions may be
authored by tenant admins, not just developers — forbids `System.Linq.Dynamic`, Roslyn scripting, or any
form of "evaluate this admin-entered string." Instead:

- **`IReportDataProvider`** (`ERP.Modules.Reporting.Application.Providers`) is the plugin seam: a stable
  `ProviderKey` (e.g. `"Core.AuditLog"`), `GetSchemaAsync()` declaring the columns it can return and the
  parameters it accepts, and `GetDataAsync(tenantId, parameters)` returning the generic `ReportDataResult`
  (column names + typed cell values per row). Nothing about the interface lets a caller construct a query —
  implementations query through their own module's existing repositories/query handlers.
- **`IReportDataProviderRegistry`** resolves registered providers by key via plain DI
  (`IEnumerable<IReportDataProvider>`). A future module (Sales, Finance, ...) registers its own provider
  from its own `AddXModule` extension (e.g. `services.AddScoped<IReportDataProvider, SalesOrderLinesReportDataProvider>()`
  inside `AddSalesModule`) — **Reporting never references that module**; the registry only ever sees the
  interface. This is the extensibility mechanism the task required: "any current or future module can plug
  into" the engine without Reporting Engine's own code changing.
- This module implements **exactly one** provider itself — `AuditLogReportDataProvider` — solely to prove
  the pattern end-to-end, per the explicit scope boundary in the task brief.

## AuditLogReportDataProvider's module-boundary reasoning

`AuditLogReportDataProvider` (in `ERP.Modules.Reporting.Application.AuditLogProvider`) takes a direct
project reference to `ERP.Modules.Audit.Application` and dispatches Audit's existing
`SearchAuditLogsQuery` through the same in-process MediatR `ISender` every command/query handler in this
monorepo already uses — it never touches Audit's `DbContext`, repository, or tables directly.
docs/standards/module-boundary-standard.md lists Audit as a Core module "referenced by all modules," and
Reporting is itself a new Core module; a direct Application-layer reference between two Core modules
sharing one deployment is narrower and simpler than routing through HTTP the way Sales calls Master
Data's cross-bounded-context read APis. The HTTP pattern is reserved for calls that may cross a
deployment boundary; two Core modules in the same Host process do not need that indirection. This
provider only ever calls Audit's own validated, paginated, permission-agnostic-at-this-layer read query —
exactly as if it were another consumer of `AuditLogsController`.

## Aggregates

- **`ReportDefinition`** (Tenant-owned, mirrors RuleEngine's `RuleDefinition` shape): `Code` (unique per
  tenant), `Name`, `Description`, `ProviderKey`, an owned `ReportParameter` collection (`Name`/`DataType`/
  `Required`/`DefaultValue` — validated at Create/Update against the provider's declared parameter schema
  via `ReportParameterSchemaValidator`, never trusted blindly), and a `ReportTemplate` value object
  (`Columns` with display label/order/format string, optional `GroupByFields`, `SortByField`/
  `SortDescending`) persisted as a single JSON column (`TemplateJson`) per database-standard.md's
  "JSON allowed only for Configuration/Metadata" exception — pure layout metadata, never SQL. Standard
  `Draft -> Active <-> Inactive -> Archived` lifecycle; `Activate()` requires at least one template column.
- **`ReportExecution`** (separate Tenant-owned aggregate, not an entity under `ReportDefinition`): one
  record per run — `ReportDefinitionId`, resolved parameter values (owned collection), `RequestedBy`/
  `RequestedByName`/`RequestedAt`, `Status` (`Pending -> Running -> Completed`/`Failed`), `OutputFormat`,
  `IsScheduled` (true for both Hangfire-queued async runs and `ReportSchedule`-triggered runs; false only
  for the synchronous `RunReportCommand` path), `NotificationRecipient`, `ResultFileReference`,
  `ErrorMessage`. Modeled as its own aggregate — like Workflow's `WorkflowInstance` vs
  `WorkflowDefinition` — because execution history accumulates independently of definition edits, is
  queried/paginated on its own, and is written by a different actor (a background job) than the
  definition's author.
- **`ReportSchedule`** (Tenant-owned): `ReportDefinitionId`, `Name`, `CronExpression`, fixed parameter
  values (owned collection), `OutputFormat`, `RecipientEmail`, `Status` (`Active`/`Paused`). Registered as
  a Hangfire recurring job (`IRecurringJobManager.AddOrUpdate<IReportScheduleRunner>`) keyed by
  `reporting-schedule-{id}` at Create/Update time — **reuses the scheduler already wired into**
  `src/Host/ERP.WebHost/Program.cs` (Hangfire SQL Server storage, `AddHangfireServer()`); this module does
  not stand up a second scheduler.

## Application layer

- Commands: `CreateReportDefinition`, `UpdateReportDefinition` (Draft only), `ActivateReportDefinition`,
  `DeactivateReportDefinition`, `ArchiveReportDefinition`; `RunReportCommand` (synchronous — creates the
  `ReportExecution`, runs it to completion in the same request, returns the exported bytes directly, never
  notifies); `RunReportAsyncCommand` (creates a Pending `ReportExecution`, enqueues
  `IBackgroundJobClient.Enqueue<IReportExecutionJob>`, returns immediately, notifies on completion/failure);
  `CreateReportSchedule`/`UpdateReportSchedule`/`DeleteReportSchedule` (register/re-register/remove the
  Hangfire recurring job in the same handler). Queries: `GetReportDefinitionById`/
  `SearchReportDefinitions`, `GetExecutionStatus`/`GetExecutionResult`/`SearchExecutionHistory`,
  `GetReportScheduleById`/`SearchReportSchedules`. All mutating commands are `IAuditableCommand`, picked up
  by the shared `AuditBehavior` pipeline automatically (satisfies "`AuditEntryRequested` on every
  ReportDefinition mutation and every ReportExecution run").
- `IReportExecutionRunner`/`ReportExecutionRunner`: the one shared execution core both the synchronous
  command handler and the Hangfire job (`IReportExecutionJob`/`ReportExecutionJob`) call — resolves the
  provider, validates runtime parameter values against its schema, calls `GetDataAsync`, renders through
  the requested `IReportExporter`, persists via `IReportResultStorage`, transitions the execution's status.
- `IReportScheduleRunner`/`ReportScheduleRunner`: the Hangfire-invoked entry point for a fired
  `ReportSchedule` — loads the schedule, creates a `ReportExecution` with its fixed parameters, delegates
  to `IReportExecutionRunner`.
- Notification: `ReportExecutionCompletedNotificationHandler`/`ReportExecutionFailedNotificationHandler`
  publish `NotificationRequested` only when `IsScheduled == true` (background/scheduled runs) — a
  synchronous `RunReportCommand` caller already has the bytes and is never notified, per the task's
  "only if the run was scheduled/background, not an interactive synchronous request."
- Workflow: **not integrated, deliberately**. A report definition or its execution has no approval
  concept — nothing here is a business transaction requiring sign-off. Forcing a Workflow integration
  would be manufacturing a requirement that does not exist.

## Export pipeline

One `IReportExporter` per `ReportOutputFormat`, all consuming the same `ReportDataResult` + `ReportTemplate`
via the shared `ReportTemplateProjection` helper (column selection/order/label/format/sort/group) so no
per-format business logic exists:

- **CSV** — plain `StringBuilder` with RFC 4180 quoting. No library needed.
- **Excel** — **ClosedXML** (MIT licensed). Chosen over EPPlus, whose 5.x+ releases require a paid
  commercial license for for-profit use (Polyform Noncommercial) — unacceptable for a platform sold to
  "medium and large enterprises" per CLAUDE.md.
- **PDF** — **PdfSharpCore** (MIT licensed), **not QuestPDF**. QuestPDF's actively maintained releases use
  a dual Community/Commercial license that requires a paid commercial license once an adopting company's
  annual revenue exceeds a fixed threshold — a real risk for some of this platform's own target customers.
  PdfSharpCore has no such revenue-gated clause. The trade-off: PdfSharpCore's rendering here is a
  deliberately simple fixed-width paginated grid (bold header row repeated per page), not QuestPDF's richer
  fluent layout API — acceptable given the "no per-format business logic" design goal.
  **Known dependency gap**: PdfSharpCore pulls in `SixLabors.ImageSharp` 1.0.4 transitively, which NuGet
  flags with several known (mostly image-decoding-path) advisories. This module never decodes
  attacker-supplied images through that path (only text/table rendering), so exposure is low, but pinning
  a patched `SixLabors.ImageSharp` version (or replacing PdfSharpCore) is a follow-up.

Result bytes are persisted via `IReportResultStorage` → `FileSystemReportResultStorage` (local/shared
filesystem under `Reporting:Storage:RootPath`, default `App_Data/reporting-results`). **Known gap**: on a
multi-instance deployment this requires a shared volume; object storage (Azure Blob/S3) is the production
follow-up, not built in this pass.

## Infrastructure

`ReportingDbContext` (schema `reporting`), owned-collection configurations for `ReportParameter`/
`ReportExecutionParameter`/`ReportScheduleParameter` (matching RuleEngine's owned-collection pattern), a
`ReportTemplateValueConverter` mapping `ReportTemplate` to/from its JSON column, repositories, unit of
work, `InitialCreate` migration.

## Api

`ReportDefinitionsController` (CRUD + activate/deactivate/archive), `ReportExecutionsController`
(search/status/download + `run`/`run-async`), `ReportSchedulesController` (CRUD) — every action
permission-gated: `Reporting.Definition.Read/Create/Update/Activate/Deactivate/Archive`,
`Reporting.Execution.Read/Run`, `Reporting.Schedule.Read/Create/Update/Delete`. Verified by
`ReportingPermissionTests`' reflection-based check that no action is left ungated.

## Frontend

`frontend/src/modules/core/reporting/` — `report-definitions` (list/create/detail, with a raw-JSON
template/parameter editor — a richer visual builder is a documented follow-up, not this pass),
`report-executions` (execution history list with status tags and download links), `report-schedules`
(list/create). Routed under `/core/reporting/*` in `frontend/src/router/index.ts`. Follows the same
Vue 3 + PrimeVue + Axios `api.ts`/`types.ts` conventions as Sales' recent features (e.g. `promotions`).
i18n keys were not added for this pass (labels are inline literals) — a documented simplification, not an
oversight; every other module's admin UI uses `frontend/src/i18n/en.ts`.

## How a future module registers its own provider

```csharp
// e.g. inside Sales' AddSalesModule(...):
services.AddScoped<IReportDataProvider, SalesOrderLinesReportDataProvider>();
```

That's the entire integration surface. `IReportDataProviderRegistry` picks it up automatically via DI;
Reporting Engine's code never changes, and no reference from Reporting to Sales is ever created.

## Known deviations / deferred items

- **Dashboard Framework and Import/Export Framework are separate, unbuilt passes** (Phase 3.2's other two
  capabilities) — not in scope here.
- **No approval workflow** — see "Workflow: not integrated" above.
- **Filesystem-based result storage**, not object storage — see Export pipeline's known gap above.
- **PdfSharpCore's transitive `SixLabors.ImageSharp` 1.0.4 dependency** carries known NuGet advisories
  (image-decoding paths this module never exercises) — flagged for a future dependency bump.
- **No rich template/parameter builder UI** — the frontend editor accepts raw JSON for `Template.Columns`
  and `Parameters`; a drag-and-drop builder is future work.
- **CRON validation is structural only** (5 or 6 whitespace-separated fields) — it does not fully validate
  field ranges; Hangfire itself will reject a truly malformed expression when the recurring job is
  registered.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/provider references; provider validation and execution
  orchestration live in the Application layer; Domain aggregates only store already-validated data.
- **Database**: `reporting` schema; unique index on `(TenantId, Code)` for `ReportDefinition`; indexes on
  `(TenantId, ProviderKey, Status)`, `(TenantId, ReportDefinitionId, RequestedAt)`,
  `(TenantId, Status)`, `(TenantId, ReportDefinitionId)`. Soft delete via query filter; `RowVersion`
  nullable at the DB level for the same cross-provider (SQLite test) reason documented in other modules.
- **Security**: no dynamic SQL/expression evaluation anywhere in the module (provider-registry pattern);
  every endpoint requires an explicit `[Authorize(Policy = "Reporting.*")]`, verified by
  `ReportingPermissionTests`.
- **Audit**: every mutating command is `IAuditableCommand`; one domain event per aggregate transition.
- **Notification**: `NotificationRequested` on background/scheduled execution completion or failure only.
- **Testing**: 42 unit tests (full lifecycle for all 3 aggregates, `ReportParameterSchemaValidator`
  Create/Update-time and runtime-value validation, `ReportTemplateProjection` column/sort/format behavior,
  `ReportTemplate` JSON round-trip) + 31 integration tests (SQLite-backed repository round-trip and
  concurrency, `AuditLogReportDataProvider` returning mapped/filtered data from a mocked Audit query
  boundary, all three exporters producing well-formed non-empty output — CSV content checked exactly,
  Excel reopened via ClosedXML, PDF reopened via `PdfReader` and page-counted — an end-to-end
  `IReportExecutionRunner` test proving definition → provider → template render → exported CSV bytes →
  storage round-trip for both the success and provider-failure paths, and the permission-policy reflection
  tests) = 73 new tests, all passing; solution total 623 → 696, zero regressions.
- Migration: `InitialCreate` generated (`ReportDefinition`, `ReportParameter`, `ReportExecution`,
  `ReportExecutionParameter`, `ReportSchedule`, `ReportScheduleParameter` tables under the `reporting`
  schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

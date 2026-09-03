# ImportExport Module

Owns the platform's **Import/Export Framework** — Phase 3.2 (Platform Foundation Wave 1)'s third and last
shared capability (Reporting Engine and Dashboard Framework are already complete). This is platform
infrastructure, not a business feature: no module-specific import/export (no "Customer Import", no
"Product Import") was built. The demonstration targets proving the framework end-to-end are both
Core/platform concepts, never a business module.

## Demonstration target choice and reasoning

The task brief asked for an Export demo against **Audit Log** (read-only, no risky import-side mutation of
platform-critical data) and, separately, the *least business-specific, most inherently bulk-loadable* Core
concept for the harder Import half, since Audit Log itself is append-only/immutable and inherently
unsuitable as an import target.

- **Export**: reuses Reporting Engine's own `Core.AuditLog` `IReportDataProvider` (see "Export reuses
  Reporting Engine's registry, not a second one" below) — no new export-side provider class was written at
  all; any provider already registered with Reporting Engine's `IReportDataProviderRegistry` is exportable
  for free, `Core.AuditLog` included.
- **Import**: **bulk Role-to-Permission assignment** (`RolePermissionAssignmentImportProvider`, entity key
  `Core.RolePermissionAssignment`). Both `Role` and `PermissionDefinition` are Core/platform concepts
  (module-boundary-standard.md), never Sales/Inventory/Customer/Product. An administrator wiring up a new
  Role against dozens of already-registered permission codes is exactly the kind of repetitive,
  spreadsheet-shaped task this framework exists for, and it is safe: every row's action is a single
  `GrantPermissionCommand` call — no destructive mutation, no schema-owning entity created, and (see
  "Rollback scope" below) it is the one target where full rollback is honestly achievable in this pass.

## Export reuses Reporting Engine's registry, not a second one

The task brief explicitly invited this: *"exportable entities simply be report data providers reused for a
different purpose."* `ExportBatchRunner` (`ERP.Modules.ImportExport.Application.ExportBatches.Services`)
takes a direct project reference to `ERP.Modules.Reporting.Application` and calls
`IReportDataProviderRegistry`/`IReportExporterRegistry` directly — the exact same Core-to-Core reference
reasoning Dashboard Framework already established for reusing Reporting's registries. No
`IExportableEntityProvider` interface was invented; `IReportDataProvider`'s `GetSchemaAsync`/`GetDataAsync`
already return the generic tabular shape (`ReportProviderSchema`/`ReportDataResult`) a bulk export needs. A
flat, unlabeled `ReportTemplate` is synthesized on the fly from the provider's own declared schema so the
existing `CsvReportExporter`/`ExcelReportExporter` can be reused completely unchanged.

**PDF is intentionally excluded** (`ExportFileFormat` only has `Csv`/`Excel`) even though Reporting Engine
has a PDF exporter available: a bulk tabular data dump of arbitrary row count has no pagination/layout
benefit the way a formatted, page-oriented business report does — offering it would be pure surface area
with no real value.

## Import: the new, harder half

- **`IImportableEntityProvider`** (`ERP.Modules.ImportExport.Application.Providers`) — the plugin seam any
  current or future module implements from its own `AddXModule` extension, without ImportExport ever
  referencing that module (mirrors `IImportDataProvider`/`IReportDataProvider`'s registry pattern exactly):
  `EntityKey`, `Columns` (name/type/required), `NaturalKeyColumns` (duplicate-key detection), `ValidateAsync`
  (per-row business validation, no persistence), `ExistsAsync` (against-existing-data duplicate check),
  `CommitRowAsync` (persists exactly one row — the only place mutation happens), `RollbackCreatedAsync`
  (reverses one previously-created row by its opaque `EntityId`).
- **`IImportableEntityProviderRegistry`** resolves providers by `EntityKey` via plain DI, identical in shape
  to Reporting Engine's own registry.
- **Pipeline**: `UploadImportFileCommand` (stores the file, security-standard.md's File Upload Security
  controls — see below) → `ValidateImportCommand` (parses via `IFileParser`, rejects a wrong column schema
  or malformed file outright before any row-level validation, computes within-file duplicates from
  `NaturalKeyColumns`, delegates against-existing-data duplicates and field validation to the provider,
  produces the `ImportValidationReport`) → `CommitImportCommand` (only callable once `Status == Validated`;
  iterates every *valid* row, calling `CommitRowAsync` once per row so one row's failure never corrupts or
  blocks rows before/after it — "record exactly how many succeeded", not an all-or-nothing batch) →
  `RollbackImportBatchCommand` (reverses every row `Commit` recorded as `Created`).
- **Duplicate detection** happens entirely in `ValidateImportCommand`, never silently at commit time:
  within-file (grouped by `NaturalKeyColumns`) and against-existing-data (via the provider's `ExistsAsync`)
  are both flagged in the `ImportValidationReport`, and duplicate rows are excluded from `Commit`.
- **Error Report**: `GetErrorReportQuery` projects the same `ImportValidationReport` data (failed/duplicate
  rows only) through Reporting Engine's own exporters (Csv/Excel) — no separate export mechanism.

## Rollback scope — be precise

**Rollback is fully supported for creates. It is not attempted for updates, and this pass never needed to
implement update-rollback because the one demonstration provider never updates.**

`RolePermissionAssignmentImportProvider.CommitRowAsync` only ever *creates* a brand-new `RolePermission`
grant (`GrantPermissionCommand`) — there is no "update an existing grant" case for this entity at all, so
`RollbackCreatedAsync` (`RevokePermissionCommand`) is a complete, lossless reversal for every row this
provider commits. This is why the demo's own rollback is honestly "full" — but the *framework* itself only
guarantees this for `ImportRowOperation.Created` rows in general: `ImportBatch.RollBack()` explicitly only
reverses rows recorded as `Created`; rows a future provider records as `Updated` are left untouched, because
this pass captures no before-update snapshot to restore. A future provider whose `CommitRowAsync` can update
existing data must either capture its own pre-update snapshot (and reverse it itself inside
`RollbackCreatedAsync`... which would need a rename/extension to cover that case) or document
update-rollback as unsupported for its entity, exactly as this module does for the general case.

Rollback is also **partial-safe**: if an individual row's reversal call throws, `ImportBatch` records that
row's `RollbackErrorMessage` and the batch still transitions to `RolledBack` reflecting exactly how many
rows were actually reversed (`ImportBatchRolledBack.RolledBackRowCount`), never silently claiming a full
rollback that did not happen.

## A real EF Core pitfall found and fixed along the way

`ImportBatch.Commit()` is unusual among this platform's aggregates: it adds brand-new `ImportBatchRow`
owned entities to an aggregate that was already persisted (with zero rows) and reloaded in the same
request — Reporting/Dashboard's own owned collections are always populated once, before their aggregate's
*first* save, so this ambiguity never arises there. This hits a documented EF Core caveat: when a dependent
entity reached only through navigation fix-up (never through an explicit `Add()`) already has a
non-default client-assigned key, EF Core cannot tell whether it is new or pre-existing and defaults to
treating it as an update — producing an `UPDATE` for a ledger row that does not exist yet, surfaced as a
spurious `DbUpdateConcurrencyException` ("0 rows affected"). `ImportBatchRepository.Update()` fixes this by
recording, per loaded aggregate instance, exactly which row ids already existed at load time, and forcing
`EntityState.Added` only for rows absent from that snapshot — rows a command like
`RollbackImportBatchCommand` legitimately mutates in place (`IsRolledBack`) are left as EF's own change
detection correctly computes them (`Modified`), never forced.

## File Upload Security (security-standard.md)

Every uploaded file is treated as untrusted input:

- **Allowed Types by declared metadata, not client-supplied Content-Type**: `LocalImportExportFileStorage`
  checks the file's extension against the declared `ImportFileFormat` (`.csv`/`.xlsx`), never trusting the
  browser's MIME type header.
- **File Size Limit — configurable**: `ImportExportStorageOptions.MaxUploadSizeBytes` (default 20 MB).
- **Renamed**: stored on disk as `upload.csv`/`upload.xlsx`, never the client-supplied original file name.
- **Stored Outside Web Root**: `ImportExportStorageOptions.RootPath` defaults under `App_Data/`, the same
  pattern Reporting Engine's `FileSystemReportResultStorage` already uses (and the same documented
  multi-instance-deployment gap — a shared volume or object storage is required beyond a single instance).
- **Virus Scan — documented gap, not solved in this pass**: `IFileVirusScanner` is the hook point
  `UploadImportFileCommand` always calls; the shipped `NoOpFileVirusScanner` always reports clean and is
  explicitly documented as *not* a real control. No AV engine (e.g. ClamAV) is wired in yet — wiring a real
  scanner later is a one-line DI registration change with zero Application-layer changes required.

## Workflow integration — deliberately not added

The task brief invited an optional per-provider `RequiresApproval` flag gating Commit behind
`IWorkflowService`. This was judged out of proportion for this pass: the one demonstration import target
(bulk permission grants) is already gated by `ImportExport.Import.Commit`, a dedicated permission distinct
from Upload/Validate/Rollback, and Permission's own `GrantPermissionCommand` already enforces that only
catalog-registered permissions can be granted. Adding a generic approval gate here, with no second provider
to prove it against, would be manufacturing a requirement rather than meeting a demonstrated one. A future
provider importing genuinely high-risk data (e.g. bulk GL journal entries) is where this flag would earn
its complexity — left as a documented, straightforward extension point (`IImportableEntityProvider` would
gain a `RequiresApproval` property and `CommitImportCommandHandler` would branch to
`IWorkflowService.StartAsync` instead of calling `CommitRowAsync` directly), not built speculatively now.

## Audit integration

`UploadImportFileCommand`, `CommitImportCommand`, and `RollbackImportBatchCommand` all implement
`IAuditableCommand`, picked up automatically by the shared `AuditBehavior` pipeline — exactly the bulk
data-mutating events audit trails exist for, per the task brief. `ValidateImportCommand`/export commands are
not audited (no persistence mutation of the target entity happens during validation or export).

## Notification integration

`ImportBatchCommitted`/`ImportBatchRolledBack` always notify the batch's own requester (Import in this pass
is always synchronous — no Hangfire-queued commit path was built, a documented simplification, see "Known
gaps"). `ExportBatchCompleted`/`ExportBatchFailed` notify only for async/Hangfire-queued export runs,
mirroring Reporting Engine's own `ReportExecutionCompletedNotificationHandler` exactly — a synchronous
`RunExportCommand` caller already has the bytes and is never notified.

## Aggregates

- **`ImportBatch`** (Tenant-owned) — `EntityKey`, `FileReference`/`OriginalFileName`/`Format`, `Status`
  (`Uploaded → Validated → Committed/Failed → RolledBack`), validation summary counts,
  `ValidationReportJson` (JSON column, database-standard.md's Configuration/Metadata exception), commit
  summary counts, and the owned `ImportBatchRow` ledger (`RowNumber`/`Operation`/`EntityId`/`ErrorMessage`/
  `IsRolledBack`/`RollbackErrorMessage`) rollback reads from.
- **`ExportBatch`** (Tenant-owned) — mirrors `ReportExecution`'s shape exactly: one record per export run,
  `EntityKey`, owned `ExportBatchParameter` collection, `Status`
  (`Pending → Running → Completed/Failed`), `IsAsync`/`NotificationRecipient`, `ResultFileReference`.

## Infrastructure

`ImportExportDbContext` (schema `importexport`), `CsvFileParser` (plain RFC 4180 reader, no library —
mirrors `CsvReportExporter`'s own reasoning), `ExcelFileParser` (ClosedXML, same licensing choice as
Reporting Engine's `ExcelReportExporter`), `LocalImportExportFileStorage`, `NoOpFileVirusScanner`,
repositories, unit of work, `InitialCreate` migration.

## Api

`ImportsController` (`/api/v1/core/imports` — upload, get, validate, get validation report, get error
report, commit, rollback) and `ExportsController` (`/api/v1/core/exports` — get, download, run, run-async),
gated by `ImportExport.Import.Upload/Validate/Commit/Rollback/Read` and
`ImportExport.Export.Run/Read`. Verified by `ImportExportPermissionTests`' reflection-based check.

## Frontend

`frontend/src/modules/core/import-export/` — `imports/views/ImportWizardView.vue` (the reusable
Upload → Validation Report → Confirm Commit → Result wizard, with an error-report download link and a
Rollback action, entirely `EntityKey`-driven so any future provider reuses it unchanged) and
`exports/views/ExportRunView.vue` (pick `EntityKey` + filter parameters → download). Routed under
`/core/import-export/*`.

## How a future module plugs in

```csharp
// Import - e.g. inside a future Purchase module's AddPurchaseModule(...):
services.AddScoped<IImportableEntityProvider, SupplierContactImportProvider>();

// Export - nothing to register at all if the module already has an IReportDataProvider for Reporting Engine.
```

`IImportableEntityProviderRegistry` picks up the new provider automatically via DI; ImportExport's own code
never changes, and no reference from ImportExport to the new module is ever created.

## Known gaps

- **Import Commit is always synchronous** — unlike Export (`RunExportAsyncCommand`/Hangfire), there is no
  `CommitImportAsyncCommand`. For a very large valid-row-count this could be a long-running request; queuing
  Commit through Hangfire (mirroring `RunReportAsyncCommand`/`ReportExecutionJob`) is a straightforward
  follow-up, not built in this pass.
- **Virus scanning is a documented no-op** (`NoOpFileVirusScanner`) — see "File Upload Security" above.
- **Update-rollback is not implemented** for the general case — see "Rollback scope" above.
- **Filesystem-based storage**, not object storage — same multi-instance-deployment gap as Reporting
  Engine's own `FileSystemReportResultStorage`.
- **No approval workflow gate** — see "Workflow integration" above.
- **No rich column-mapping UI** — the Import wizard assumes the uploaded file's header row already matches
  the target provider's declared column names exactly; a drag-and-drop column-mapping step is future work.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/provider references; provider validation/commit
  orchestration lives entirely in the Application layer; Domain aggregates only ever store already-validated
  data and opaque provider-defined identifiers.
- **Database**: `importexport` schema; indexes on `(TenantId, EntityKey, UploadedAt)`/`(TenantId, Status)`
  for `ImportBatch` and the equivalent for `ExportBatch`. Soft delete query filter kept for consistency
  (neither aggregate ever calls it — both are append-only in spirit, like `ReportExecution`/`AuditLog`).
  `RowVersion` nullable at the DB level for the same cross-provider (SQLite test) reason documented in every
  other module.
- **Security**: no dynamic SQL/expression evaluation anywhere; File Upload Security controls enforced in
  `LocalImportExportFileStorage`; every endpoint requires an explicit `[Authorize(Policy = "ImportExport.*")]`,
  verified by `ImportExportPermissionTests`.
- **Audit**: Upload/Commit/Rollback are all `IAuditableCommand`; one domain event per aggregate transition.
- **Notification**: see "Notification integration" above.
- **Testing**: 26 unit tests (`ImportBatch`/`ExportBatch` full lifecycle including every invalid-transition
  path, `CsvFileParser` RFC 4180 correctness including quoted/embedded-comma fields and malformed-file
  rejection) + 20 integration tests (SQLite-backed repository round-trip proving the rollback ledger
  survives a save/reload cycle, a RowVersion concurrency test, a true end-to-end test — upload a real CSV
  file against the real `RolePermissionAssignmentImportProvider` → validate (including within-file and
  against-existing duplicate detection) → commit (real per-row Grant calls through a faked Permission
  `ISender` boundary) → verify the grants exist → rollback (real per-row Revoke calls) → verify they are
  gone —, a wrong-column-schema rejection test, a malformed-file rejection test, an `ExportBatchRunner`
  end-to-end test proving Reporting Engine's exporters are reused unchanged, and the permission-policy
  reflection tests) = 46 new tests, all passing; solution total 750 → 796, zero regressions.
- Migration: `InitialCreate` generated (`ImportBatch`, `ImportBatchRow`, `ExportBatch`,
  `ExportBatchParameter` tables under the `importexport` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

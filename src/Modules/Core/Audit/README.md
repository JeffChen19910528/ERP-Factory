# Audit Module

Owns `AuditLog` (docs/standards/module-boundary-standard.md: "Audit — Owner: Audit"). Records are immutable and never soft-deleted.

## Implemented

- **AuditLog**: a single `Record()` factory method, no `Update`/`Delete` — the aggregate has no mutation surface at all (docs/standards/security-standard.md: "Audit records are immutable"). `IAuditLogRepository` is deliberately narrower than the generic `IRepository<T,TId>` used elsewhere: only `GetByIdAsync` + `Add`, because there is nothing else a caller should ever legitimately do to an audit record.
- **Cross-module write path**: every other module's `IAuditableCommand` implementations cause `ERP.BuildingBlocks.Application.Behaviors.AuditBehavior` (registered in each module's own MediatR pipeline) to publish `AuditEntryRequested` after the command succeeds. Only `AuditEntryRequestedHandler` here subscribes and persists it — no module ever writes to `AuditLog` directly (docs/standards/module-boundary-standard.md). This is the same pattern used by the Notification module's `NotificationRequested`.
- **Read API**: `GET /api/v1/core/audit-logs` (paged, filterable by ModuleName/EntityName/EntityId) and `GET /api/v1/core/audit-logs/{id}`. No write endpoints exist — audit entries can only be created through the event pipeline, never through a direct API call, by design.

## Known deviations / deferred items

- **No UI for the audit trail** (viewer/report/export) yet — Frontend, Dashboard, Reports are out of scope for this pass.
- **"Audit cannot be disabled"** (docs/architecture.md) is enforced structurally (there is no admin toggle to turn it off) rather than by an explicit runtime guard — since `AuditBehavior` is wired unconditionally into every module's pipeline, there's currently no code path that could disable it even accidentally.
- Every other Phase 1 module's README documents which of its commands are `IAuditableCommand` — cross-check those to confirm coverage; commands added to a module later must remember to implement `IAuditableCommand` themselves (Audit has no way to detect an un-audited command was added elsewhere).

## Self-review (Definition of Done)

- Architecture: Domain has zero infrastructure references. `AuditUnitOfWork` skips the generic domain-event-dispatch loop the other five modules use, since `AuditLog` deliberately raises none — it is the terminal record of an action, not a source of further reaction.
- Database: `audit` schema, composite index on `(TenantId, ModuleName, EntityName, EntityId)` for the search endpoint, index on `OccurredAt` for chronological queries. No soft-delete query filter (there is nothing to filter — rows are never marked deleted).
- Security: every endpoint requires `[Authorize(Policy = "Audit.Read")]`; there is no write policy because there is no write endpoint.
- Testing: 6 + 1 = 7 tests — Domain validation rules + the event-handler's persistence behavior (Moq) + a SQLite-backed repository round-trip. All pass.
- Migration: `InitialCreate` generated (AuditLog table under the `audit` schema).
- No TODO/FIXME/stub left in source.

# Attachment Module

Owns the platform's **Attachment Foundation** — the shared, minimum file-attachment capability
`PROGRESS.md`'s Phase 3.4 named ("Attachment / Document Storage") and Phase 4 (Purchase) named as a
prerequisite for RFQ/Purchase Order documents. Built standalone, ahead of both, per explicit instruction:
the minimum shared infrastructure RFQ, Purchase Order, and future ERP modules need — not a Purchase-specific
upload feature, and not a full Document Management System.

## Scope — what this module is and is not

**In scope**: attachment metadata, a file-storage abstraction, an attachment↔entity reference, upload,
download, delete (soft), version metadata, permission integration, audit logging.

**Explicitly out of scope** (per the task brief): OCR, document approval, full document management,
document workflow, electronic signatures. No module-specific attachment system was built — Purchase, Sales,
Customer, and Supplier all consume this one module through its public API/DTOs, never their own copy.

## EntityType — a plain string discriminator, not an enum

`Attachment.EntityType` (e.g. `"Purchase.Rfq"`, `"Purchase.PurchaseOrder"`, `"Sales.SalesOrder"`,
`"MasterData.Customer"`, `"MasterData.Supplier"`) is a plain string paired with `EntityId` (a `Guid`),
mirroring the plain-`Guid` cross-aggregate reference convention already used platform-wide (e.g.
`SalesOrder.CustomerId`). This was a deliberate choice over an enum: an enum would force every module that
wants to attach files to first get a code change merged into *this* module, which is exactly the
per-module-copy problem the task brief asked to avoid. Any module can start using Attachment today by
picking a stable `"<Module>.<Aggregate>"` string — no change to this module required, no reference from
Attachment to that module ever created (module-boundary-standard.md).

## Aggregates

- **`AttachmentFile`** (Company-owned — named `AttachmentFile`, not `Attachment`, because a type named
  identically to its own root namespace segment (`ERP.Modules.Attachment`) creates ambiguous-reference
  compile errors anywhere both the namespace and the type are in scope) — `EntityType`/`EntityId`,
  `FileName` (current), `Description`, `CurrentVersionNumber`, and the owned `AttachmentVersion` collection.
  Company-owned (not merely Tenant-owned, unlike ImportExport/Reporting/Dashboard's own platform-only
  aggregates) because the entities it attaches to (RFQ, PO, SalesOrder, Customer, Supplier) are themselves
  Company-owned.
- **`AttachmentVersion`** (owned child entity, own table) — one immutable record per uploaded version:
  `VersionNumber` (1-based, monotonically increasing), `StorageReference` (opaque key into
  `IAttachmentFileStorage`), `FileName`, `ContentType`, `SizeBytes`, `ContentHash` (SHA-256 hex),
  `UploadedBy`/`UploadedAt`. Never mutated after creation, never overwritten by a later upload — satisfies
  the platform's "Version" file-storage requirement (`docs/architecture.md`'s File Storage section).

## Hash Verification — the one control ImportExport/Reporting don't implement

`docs/architecture.md`'s File Storage section lists Version/Preview/Permission/Virus Scan/Hash
Verification as the target bar. Every uploaded byte's SHA-256 is hashed at upload time and stored on its
`AttachmentVersion`; `DownloadAttachmentQuery` **recomputes the hash on every read** and throws
`AttachmentIntegrityException` if the stored content no longer matches — proven by
`AttachmentPipelineEndToEndTests.Download_Should_ThrowIntegrityException_When_StoredContentTampered`, which
tampers with the file on disk between upload and download. Neither ImportExport nor Reporting's own local
file storage does this today.

## File Upload Security (security-standard.md)

Every uploaded file is treated as untrusted input, mirroring ImportExport's own `LocalImportExportFileStorage`:

- **Allowed Types by extension allow-list** (`AttachmentStorageOptions.AllowedExtensions`), never the
  client-supplied `Content-Type` header alone.
- **File Size Limit — configurable**: `AttachmentStorageOptions.MaxUploadSizeBytes` (default 50 MB).
- **Renamed**: stored on disk as `content<ext>`, never the client-supplied original file name.
- **Stored Outside Web Root**: `AttachmentStorageOptions.RootPath` defaults under `App_Data/attachment-files`
  — same documented multi-instance-deployment gap as ImportExport/Reporting (a shared volume or real object
  storage is required beyond a single Host instance; not solved in this pass).
- **Versioned storage path**: `{tenantId}/{companyId}/{attachmentId}/{versionNumber}/content<ext>` — a new
  version's content is never written over a prior version's file.
- **Virus Scan — documented gap, not solved in this pass**: `IAttachmentVirusScanner` is the hook point
  Upload/UploadNewVersion always call; the shipped `NoOpAttachmentVirusScanner` always reports clean and is
  explicitly documented as *not* a real control. Wiring a real scanner (e.g. ClamAV) later is a one-line DI
  registration change with zero Application-layer changes required.

## Permission integration

`AttachmentsController` requires one of `Attachment.File.Upload`/`Download`/`Read`/`Delete` per action via
`[Authorize(Policy = "...")]`, resolved dynamically by the platform's existing
`PermissionPolicyProvider`/`PermissionAuthorizationHandler` — no separate Permission-catalog
pre-registration step is required for enforcement (confirmed: ImportExport's own `ImportsController` never
calls `RegisterPermissionCommand` either). Verified by `AttachmentPermissionTests`' reflection-based check,
mirroring `ImportExportPermissionTests` exactly.

## Audit integration

`UploadAttachmentCommand`, `UploadNewVersionCommand`, and `DeleteAttachmentCommand` all implement
`IAuditableCommand`, picked up automatically by the shared `AuditBehavior` pipeline. `DownloadAttachmentQuery`
and the list/version queries are not audited — the platform's `AuditBehavior` only fires for `ICommand`s
(mutations), matching ImportExport's own Validate/Read exclusion. A file-access audit trail (who downloaded
what, when) is a documented future enhancement, not built in this pass — it would require extending the
audit pipeline to queries platform-wide, out of proportion for this module alone.

## Soft delete — never hard-deleted

`DeleteAttachmentCommand` calls `AttachmentFile.Delete()`, which only sets the inherited
`DeletedAt`/`DeletedBy` (CLAUDE.md: "Never hard delete business data"). The underlying physical file is left
on disk; a retention/purge job for orphaned files is a documented future follow-up, not part of this pass.

## Infrastructure

`AttachmentDbContext` (schema `attachment`), `LocalAttachmentFileStorage`, `NoOpAttachmentVirusScanner`,
`AttachmentRepository` (handles the same EF Core client-assigned-key ambiguity for its owned
`AttachmentVersion` collection that `ImportBatchRepository` documents for `ImportBatchRow` — a version added
to an already-tracked aggregate must be forced to `EntityState.Added`, or EF Core mistakes it for an update
to a non-existent row), `AttachmentUnitOfWork`, `InitialCreate` migration.

## Api

`AttachmentsController` (`/api/v1/core/attachments`):

| Verb | Route | Policy |
| --- | --- | --- |
| POST | `/` | `Attachment.File.Upload` |
| POST | `/{id}/versions` | `Attachment.File.Upload` |
| GET | `/{id}/download?version=` | `Attachment.File.Download` |
| GET | `?entityType=&entityId=` | `Attachment.File.Read` |
| GET | `/{id}/versions` | `Attachment.File.Read` |
| DELETE | `/{id}` | `Attachment.File.Delete` |

## Frontend

`frontend/src/modules/core/attachments/` — `api.ts` (multipart upload/version, blob download, list, delete;
mirrors ImportExport's own `imports/api.ts` multipart pattern), `types.ts`, and
`components/AttachmentPanel.vue` — a reusable, embeddable, permission-aware widget taking `entityType`/
`entityId` props. This is the first shared upload widget in this frontend; future RFQ/Purchase
Order/SalesOrder/Customer/Supplier detail views embed it directly (`<AttachmentPanel entityType="Purchase.Rfq"
:entityId="rfq.id" />`) instead of building their own upload plumbing. No standalone route was added — there
is nothing to embed it into yet, since Purchase's own views don't exist (this pass is Attachment Foundation
only).

## How a future module plugs in

```csharp
// Nothing to register. Any module calls the Attachment API directly with its own EntityType string:
await attachmentsApi.upload("Purchase.Rfq", rfq.Id, file);
await attachmentsApi.listByEntity("Purchase.Rfq", rfq.Id);
```

```vue
<!-- Inside a future RFQ detail view: -->
<AttachmentPanel entityType="Purchase.Rfq" :entityId="rfq.id" />
```

No reference from Attachment to Purchase (or any other consuming module) is ever created — proven by
`AttachmentPipelineEndToEndTests` and `AttachmentRepositoryTests`' own `[Theory]` cases exercising
`Purchase.Rfq`, `Purchase.PurchaseOrder`, `Sales.SalesOrder`, `MasterData.Customer`, and
`MasterData.Supplier` as EntityType values before any of those aggregates exist as real code.

## Known gaps

- **Filesystem-based storage**, not real object storage — same multi-instance-deployment gap as
  ImportExport/Reporting's own local storage. `docs/architecture.md`'s File Storage section's "object
  storage" target is not met in this pass.
- **Virus scanning is a documented no-op** (`NoOpAttachmentVirusScanner`) — see "File Upload Security" above.
- **No Preview** — `docs/architecture.md`'s File Storage section also asks for Preview; not built (out of
  the stated minimum scope).
- **Physical file purge on delete is not implemented** — soft-deleted attachments' files remain on disk; a
  retention job is future work.
- **No download audit trail** — see "Audit integration" above.
- **This module is not yet added to `docs/standards/module-boundary-standard.md`'s Core-module list** in
  this file alone — see the standards doc itself, updated alongside this module.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/storage references; hashing, storage, and virus-scan
  orchestration live entirely in the Application layer; Domain aggregates only ever store already-computed
  hashes and opaque storage references.
- **Database**: `attachment` schema; index on `(TenantId, CompanyId, EntityType, EntityId)` for the list
  query; unique index on `(AttachmentId, VersionNumber)` for `AttachmentVersion`. Soft-delete query filter
  applied (unlike ImportExport/Reporting's append-only aggregates, Attachment's own Delete is a real,
  reachable operation). `RowVersion` nullable at the DB level for the same cross-provider (SQLite test)
  reason documented in every other module.
- **Security**: File Upload Security controls enforced in `LocalAttachmentFileStorage`; every endpoint
  requires an explicit `[Authorize(Policy = "Attachment.File.*")]`, verified by `AttachmentPermissionTests`.
- **Audit**: Upload/AddVersion/Delete are all `IAuditableCommand`; one domain event per aggregate transition.
- **Testing**: 16 unit tests (`AttachmentFile` guard clauses, version increment, delete idempotency, and an
  `[Theory]` proving every consuming module's `EntityType` string is accepted) + 21 integration tests
  (SQLite-backed repository round-trip proving the version history survives a save/reload cycle, a
  RowVersion concurrency test, a soft-delete exclusion test, a true end-to-end pipeline test — upload → new
  version → download both versions → delete — against real `LocalAttachmentFileStorage`, parameterized over
  all five consuming EntityTypes, a hash-tampering integrity-failure test, and the permission-policy
  reflection tests) = 37 new tests, all passing.
- Migration: `InitialCreate` generated (`Attachment`, `AttachmentVersion` tables under the `attachment`
  schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

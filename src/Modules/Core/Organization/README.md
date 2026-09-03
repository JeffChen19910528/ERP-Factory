# Organization Module

Owns `Company` (docs/specifications/core/Company.md) and `Department`.

## Implemented

- **Company**: full status lifecycle `Draft → PendingApproval → Active ⇄ Suspended → Inactive → Archived` (Archived is terminal, exactly as specified). Commands: Create, Update, SubmitForApproval, Activate, Suspend, Deactivate, Archive. Child entities: `CompanyAddress` (multiple, one primary), `CompanySetting` (key/value, upsert semantics). Unique constraints on Code, BusinessNumber, TaxNumber.
- **Department**: unlimited-depth hierarchy via `ParentDepartmentId` (self-referencing scalar, not a navigation — see below), owned by a single Company. Commands: Create, Update, Reparent (rejects self-parenting), Activate, Deactivate, Archive.
- Both aggregates: soft delete, audit columns, optimistic concurrency (RowVersion).

## Known deviations / deferred items

- **Currency/Language/Country/Timezone existence validation deferred.** Company.md requires these to "must exist," but those reference-data modules are Phase 2 (Master Data) scope, not part of this Phase 1 pass. The four ids are stored and trusted at the Application layer for now — add the existence check once those modules exist.
- **Workflow engine integration deferred.** Company.md's creation workflow ("Create → Validation → Approval → Generate Default Settings → Generate Roles → Generate Permissions → Generate Number Sequences → Generate Default Workflow → Complete") is not wired to the generic Workflow module — `SubmitForApproval`/`Activate` are direct state transitions today. Once the Workflow module's engine is composed into the Host, replace these with WorkflowInstance-driven transitions.
- **Department has no dedicated specification file** (same class of gap as Tenant/Role) — modeled at the shape `docs/product/MODULES.md` / `Company.md`'s "Referenced By" list requires. `ManagerId` references an Employee, which does not exist until Master Data (Phase 2); stored as a plain, unvalidated Guid for now.
- Not yet implemented: `CompanyContact`, `CompanyTaxProfile`, `CompanyBankAccount`, `CompanyLogo`, `CompanyNumberSequence` child entities from Company.md's full aggregate list; Branch/Warehouse (listed alongside Department in docs/product/MODULES.md's Core Organization group); Frontend pages, Dashboard, Reports, Import/Export.
- **Department hierarchy is a plain scalar FK, not an EF navigation.** Avoids EF Core needing to resolve a self-referencing one-to-many relationship graph for a feature (ancestor/descendant traversal) nothing yet consumes; add `HasOne/WithMany` once a use case (e.g. an org chart page) needs to load the tree in one query.

## Self-review (Definition of Done)

- Architecture: Domain has zero infrastructure references; Currency/Language/Country/Timezone are stored as opaque ids, keeping Organization from taking a hard dependency on unbuilt modules.
- Database: `organization` schema, unique indexes on `Company.Code/BusinessNumber/TaxNumber` and `Department(CompanyId, Code)`. Soft delete via query filter; RowVersion nullable at the DB level for the same cross-provider reason documented in the Identity module.
- Security: every endpoint requires `[Authorize(Policy = "Organization.*")]`.
- Testing: 14 + 5 = 19 tests — Domain business rules (status transitions, address/setting upsert, self-parenting rejection) and SQLite-backed repository round-trips (owned collections, uniqueness, soft-delete query filter). All pass.
- Migration: `InitialCreate` generated (Company, CompanyAddress, CompanySetting, Department tables under the `organization` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

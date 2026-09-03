# Purchase Module

Owns Phase 4's Purchase business scope. This module now contains **Purchase Request**, **RFQ** (Request For
Quotation), **Supplier Quotation**, **Purchase Order**, **Goods Receipt**, and **Purchase Return** as sibling
aggregates — Phase 4's entire transactional core (`Purchase Request → RFQ → Supplier Quotation → Purchase
Order → Goods Receipt → Purchase Return`) is now complete, following the exact precedent Sales set for
Quotation/SalesOrder/ShipmentRequest/SalesReturn living in one module.

## Why this mirrors Quotation, not SalesOrder

Sales already solved every architectural question this feature raises. Purchase Request uses the
**simple/single-source-of-truth Workflow pattern** (`Quotation`/`SalesReturn`/`InvoiceRequest`), not the
richer Sales-owned `SalesOrderApproval` pattern. The richer pattern exists only because `SalesOrder` needed
parallel/delegation/escalation semantics Workflow's linear engine can't express (see Sales' own README) —
nothing in Purchase Request's requirements calls for that complexity. `PurchaseRequest.Submit()` starts a
`WorkflowInstance` via `IWorkflowService`, stores the returned id, and `PurchaseRequestWorkflowOutcomeHandler
: INotificationHandler<ApprovalOutcomeAnnounced>` is the **only** place `Approve()`/`Reject()` are called —
there is no public Approve/Reject API endpoint (see `PurchaseRequestsController`'s own doc comment).

## Aggregate

**`PurchaseRequest`** (Company-owned) — `Code` (unique per company), `DepartmentId` (validated against
Organization), `RequestedBy`/`RequestedByName` (captured at Create, used as the Notification recipient),
`Priority` (enum: Low/Medium/High/Urgent), `RequiredDate`, `CostCenter`/`BudgetReference` (both free-form
strings — no Cost Center or Budget master-data module exists yet per `docs/product/MODULES.md`, so no
FK/HTTP validation is possible; same category of gap already accepted for Organization's own
`Department.ManagerId`), `Remark`, `Status` (Draft/Submitted/Approved/Rejected/Cancelled — mirrors
`QuotationStatus` minus Converted/Expired, which only apply once RFQ/PO exist to convert into),
`WorkflowInstanceId`. Owned `PurchaseRequestLine` collection: `ProductId` (validated), `Description`,
`Quantity`, `WarehouseId` (validated — the requesting/delivery warehouse), `Remark`. No pricing fields — a
Purchase Request only records what is needed and how much, never a price (that is RFQ/Supplier Quotation's
job).

Guard clauses mirror `Quotation` exactly: `Create` requires a non-empty Code, a Department, and a
`RequiredDate` not in the past; `AddLine`/lines only mutate while `Draft`; `Submit` requires at least one
line; `Cancel` is blocked once `Rejected` or already `Cancelled`.

## Cross-module validation

Three new local ports (Purchase's own copies, per the established no-shared-library convention —
`module-boundary-standard.md`), each backed by an HTTP call to the owning module's own public REST API:

- `IDepartmentValidationService` → `GET /api/v1/core/departments/{id}` (Organization). **New** - Sales
  itself accepts `DepartmentId` unvalidated on `SalesOrder`/`Quotation`; Purchase Request is the first
  consumer to close that gap for Department specifically.
- `IProductValidationService` → `GET /api/v1/master/products/{id}` (Product), checking `IsPurchasable`
  (`Product.CanBePurchased()`'s own definition) rather than Sales' `IsSaleable`.
- `IWarehouseValidationService` → `GET /api/v1/master/warehouses/{id}` (Warehouse).

## Workflow integration

`IWorkflowService.StartApprovalAsync("PurchaseRequestApproval", "Purchase.PurchaseRequest", ...)` — the
`WorkflowDefinitionId` for `PurchaseRequestApproval` is read from configuration key
`Workflow:Definitions:PurchaseRequestApproval`, set once an administrator creates the matching
`WorkflowDefinition` through the Workflow module's own management API (workflows are configured data, never
hardcoded — CLAUDE.md's Workflow Rules). Unlike Sales' own `IWorkflowService`, Purchase's copy only needs
`StartApprovalAsync` — there is no Purchase-owned approval aggregate needing a best-effort `ApproveAsync`/
`RejectAsync` sync call back to Workflow, since Workflow's own decision *is* the source of truth here.

## Notification integration

`PurchaseRequestApprovedNotificationHandler`/`PurchaseRequestRejectedNotificationHandler` notify the
original requester (`RequestedByName`, captured on the aggregate at Create) once
`PurchaseRequestWorkflowOutcomeHandler` has applied the Workflow module's decision — same shape as
ImportExport's own `ImportBatchCommittedNotificationHandler`. Notifying an approver on Submit is a
documented gap: no approver-identity/contact resolution exists yet (Organization's own `Department.ManagerId`
is itself an unvalidated `Guid` with no contact information attached).

## Attachment Foundation integration

`PurchaseRequest`'s `EntityType` for the Attachment module is `"Purchase.PurchaseRequest"` — no code
dependency from Purchase to Attachment beyond the generic REST calls any consuming module makes. The
Attachment module's own test suite (`AttachmentPipelineEndToEndTests`, `AttachmentRepositoryTests`) was
extended with a `"Purchase.PurchaseRequest"` `[Theory]` case alongside its existing `Purchase.Rfq`/
`Purchase.PurchaseOrder` cases, proving the association contract before RFQ/PO exist. The frontend's
`PurchaseRequestDetailView.vue` embeds `AttachmentPanel.vue` directly — the first real usage of that
component since it was built.

## Permissions

`Purchase.PurchaseRequest.Create`/`Read`/`Submit`/`Cancel` — per-action granularity (matching ImportExport's
own convention), not a generic CRUD-style `Update` (matching Sales' `Quotation` convention). No `Approve`/
`Reject` permission — that decision is gated by Workflow's own permission model on its `PATCH
/api/v1/core/workflow/{id}/approve|reject` endpoints. Verified by `PurchaseRequestPermissionTests`'
reflection-based check.

## Infrastructure

`PurchaseDbContext` (schema `purchase`), `PurchaseRequestRepository` (no client-assigned-key owned-collection
workaround needed — unlike `ImportBatch`/`AttachmentFile`, `PurchaseRequestLine`s are only ever added at
Create, before the aggregate's first save, matching `QuotationRepository`'s own simpler baseline case),
`PurchaseRequestSearchReadStore`, `PurchaseUnitOfWork`, `InitialCreate` migration.

## Api

`PurchaseRequestsController` (`/api/v1/purchase/purchase-requests` — search, get, create, submit, cancel).

## Frontend

`frontend/src/modules/purchase/purchase-requests/` — `api.ts`, `types.ts`, `views/PurchaseRequestListView.vue`
/`PurchaseRequestCreateView.vue`/`PurchaseRequestDetailView.vue`, mirroring
`frontend/src/modules/sales/quotations/` exactly, including reusing the existing `workflowApi` client for
Approve/Reject (no Purchase-specific approve/reject endpoint). Routed under `/purchase/purchase-requests/*`.

## Known gaps

- **CostCenter/BudgetReference are free-form, unvalidated fields** — no owning module exists yet.
- **No approver notification on Submit** — see "Notification integration" above.
- **No download/read audit trail** — inherited from the shared `AuditBehavior` pipeline's own scope (only
  fires on commands/mutations, not queries) — same gap already documented in Attachment's own README.
- **No Import/Export, Dashboard, or Reports** for Purchase Request — explicitly out of scope per the
  Phase 3.3/4 roadmap revision (`PROGRESS.md`).

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/HTTP references; cross-module existence/state validation
  lives entirely in the Application layer; the aggregate only ever stores already-validated ids.
- **Database**: `purchase` schema; unique index on `(CompanyId, Code)`; indexes on `TenantId`/`DepartmentId`/
  `Status`/`WorkflowInstanceId`. Soft-delete query filter applied.
- **Security**: every endpoint requires an explicit `[Authorize(Policy = "Purchase.PurchaseRequest.*")]`,
  verified by `PurchaseRequestPermissionTests`.
- **Audit**: Create/Submit/Cancel are all `IAuditableCommand`; one domain event per aggregate transition.
- **Workflow**: Submit starts a real `WorkflowInstance`; Approve/Reject only ever applied by
  `PurchaseRequestWorkflowOutcomeHandler` reacting to `ApprovalOutcomeAnnounced`, never from a controller
  action directly.
- **Testing**: 15 unit tests (`PurchaseRequest` guard clauses, full lifecycle including every
  invalid-transition path) + 12 integration tests (SQLite-backed repository round-trip, a RowVersion
  concurrency test, the permission-policy reflection tests, and a true end-to-end pipeline test — Create →
  Submit → the Workflow module announces a final Approved outcome → the requester is notified — plus a
  non-final-approval-is-ignored test) = 27 new Purchase tests, plus 2 new Attachment `[Theory]` cases
  proving the `Purchase.PurchaseRequest` EntityType, all passing, zero regressions elsewhere.
- Migration: `InitialCreate` generated (`PurchaseRequest`, `PurchaseRequestLine` tables under the `purchase`
  schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

---

# RFQ (Request For Quotation)

A formal request for price/terms offers from one or more Suppliers, sourced from one or more already-Approved
Purchase Requests. Never carries a price and never creates a purchase commitment - that begins with Supplier
Quotation/Purchase Order, both still out of scope. Full business analysis and architecture design live in
`docs/specifications/usecases/purchase/RFQ.md` (read that first for the complete rule set - this section is
an implementation summary, not the source of truth).

## Aggregate

**`Rfq`** (Company-owned) - `Code` (unique per Company, generated in-module - see "Numbering" below),
`PreviousRfqId` (nullable, set only on a Revision), `ExpirationDate`, `Remark`, `Status`
(Draft/Sent/Closed/Expired/Cancelled). Owned collections, all populated only at Create (or Revision replay)
except Suppliers: `Lines` (`ProductId`/`Description`/`Quantity`/`WarehouseId` - no price, same reasoning as
`PurchaseRequestLine`), `SourceRequests` (one row per contributing `PurchaseRequestId`, a plain Guid - never
a cross-aggregate navigation), `Suppliers` (`SupplierId`/`InvitedAt` - the only collection mutable after
Create, via `InviteSupplier`/`RemoveSupplier`, Draft-only).

Lines are **derived, not hand-typed**: `RfqLineDerivation.Derive` (Application layer, a pure computation,
not a domain invariant) unions every source Purchase Requests' lines by `(ProductId, WarehouseId)`, summing
Quantity. The aggregate itself only guards the result (`Create` requires ≥1 line, rejects duplicate
Product/Warehouse pairs, requires ≥1 source Purchase Request, requires `ExpirationDate` in the future).

## Numbering - corrected during Architecture pass

`PRODUCT.md`/`ROADMAP.md`/`MODULES.md` list a platform Document Number module under Phase 1, but
`PROGRESS.md`'s actual completed-module checklist never included it, and it was never built. Per
`MODULES.md`'s own "never invent a new module" rule and this task's explicit integration list (which does
not name Document Number), RFQ generates its own `Code` in-module: `IRfqNumberGenerator`/`RfqNumberGenerator`
(Infrastructure) increments a company-scoped `RfqNumberSequence` row inside a Serializable-isolation
transaction, producing `RFQ-{CompanySequence:D6}`. If a real Document Number module is built later, this
port can be re-implemented as an HTTP call with zero change to `Rfq`'s own Domain layer.

## Status lifecycle and lazy Expiration

`Draft -> Sent -> Closed` or `Expired`; `Draft`/`Sent -> Cancelled`. No background sweep exists for
Expiration in this pass: `Rfq.ApplyExpirationIfDue(today, actorId)` is called by every command handler
before its own guard check, so a Sent RFQ past its `ExpirationDate` self-heals to `Expired` the moment any
mutation is attempted against it. Read paths (`GetRfqByIdQuery`/`SearchRfqsQuery`) project the same
effective value without mutating anything (`RfqEffectiveStatusCalculator`, CQRS's "queries never modify
state" rule) - the stored `Status` column and the read-time projection can therefore diverge briefly for a
day-old Sent RFQ nobody has touched yet, resolving on the next command.

## Revision

Modeled as **Application-layer orchestration**, not a Domain-level "copy constructor" factory
(`ReviseRfqCommandHandler`): loads the previous `Rfq`, calls `previous.MarkSupersededByRevision(actorId)`
(guards not-Draft, transitions to Cancelled, idempotent if already Cancelled), computes the new
`RFQ-###-R{n}` code (`RfqRevisionCodeGenerator`), then calls the ordinary `Rfq.Create` factory and replays
the previous version's lines/source-requests/suppliers through the same public methods Create-time
population already uses - no second, parallel construction path inside the aggregate. `NewExpirationDate` is
a required input, not copied from the previous version, since a superseded RFQ (Sent/Closed/Expired) may
already have an ExpirationDate in the past, which `Create`'s own "must be in the future" guard would reject.

## Cross-module validation

`ISupplierValidationService`/`HttpSupplierValidationService` (new, mirrors `IProductValidationService`
exactly) - `GET /api/v1/master/suppliers/{id}`, checking `Status == Active`, also returning `Name` so the
Send notification can address the Supplier without a second round-trip. Product/Warehouse are **not**
re-validated a second time on RFQ lines - the source Purchase Request already validated them at its own
Create, and RFQ only re-validates that each source Purchase Request is itself `Approved` and belongs to the
same Company.

## Workflow

RFQ status transitions are **direct, permission-gated commands, not Workflow-module approval integration** -
unlike Purchase Request's Submit, sending/closing/cancelling/revising an RFQ is the Purchase Officer's own
unilateral procurement action with no multi-party approval chain to model (same category of decision
Commission's README documents for its own Approve/Reject/Settle/Void).

## Notification integration

`RfqSentNotificationHandler` notifies each invited Supplier once Sent, addressed by `Name` (resolved via
`ISupplierValidationService`, falling back to the raw `SupplierId` if unavailable). Supplier contact
resolution beyond a display name is a documented gap - no supplier-facing portal/response channel exists yet,
same category of gap as Purchase Request's own "no approver contact resolution."

## Attachment Foundation integration

`EntityType = "Purchase.Rfq"` - already reserved and proven in Attachment's own test suite ahead of this
feature (`AttachmentPipelineEndToEndTests`/`AttachmentRepositoryTests`' `[Theory]` cases). The frontend's
`RfqDetailView.vue` embeds `AttachmentPanel.vue` directly.

## Permissions

`Purchase.Rfq.Create`/`Read`/`Invite`/`Send`/`Close`/`Cancel`/`Revise` - per-action granularity; `Invite`
covers both inviting and removing a Supplier (same action, same Draft-only guard). Verified by
`RfqPermissionTests`' reflection-based check.

## Infrastructure

`RfqConfiguration` (`purchase` schema, owned `RfqLine`/`RfqSourceRequest`/`RfqSupplierInvitation` tables),
`RfqRepository` (applies the same client-assigned-key fix Attachment's own `AttachmentRepository` documents
for `AttachmentVersion` - `Suppliers` is the one owned collection mutated post-load via `Update`, so newly
invited suppliers must be explicitly marked `EntityState.Added` or EF Core mistakes them for an update to a
non-existent row; `Lines`/`SourceRequests` need no such handling, populated only once at Create, matching
`PurchaseRequestLine`'s own simpler baseline case), `RfqSearchReadStore`, `RfqNumberSequence`/
`RfqNumberGenerator`, `AddRfq` migration.

## Api

`RfqsController` (`/api/v1/purchase/rfqs` - search, get, create, invite/remove supplier, send, close,
cancel, revise).

## Frontend

`frontend/src/modules/purchase/rfqs/` - `api.ts`, `types.ts`,
`views/RfqListView.vue`/`RfqCreateView.vue`/`RfqDetailView.vue`, mirroring the Purchase Request frontend's
own shape. Routed under `/purchase/rfqs/*`; nav links for both Purchase Requests and RFQs were added to
`DefaultLayout.vue` (neither had one before this pass).

## Security review finding and fix (this pass)

A review of the new handlers found that `GetRfqByIdQuery` and every mutating RFQ command loaded the
aggregate by id alone, with no check that it belonged to the caller's Company - an IDOR risk: a user
authenticated against Company B could read or act on Company A's RFQ simply by knowing its Guid. (The same
load-by-id-only pattern exists on Purchase Request's own handlers today - an inherited platform gap, out of
this task's scope to fix, but not one this new feature should repeat.) Fixed via `RfqCompanyGuard
.EnsureBelongsToCompany`, called immediately after every `GetByIdAsync` in every RFQ query/command handler,
throwing `EntityNotFoundException` (not a Forbidden-style error) to avoid revealing that a record exists in
another Company at all. Locked in by two new regression tests in `RfqPipelineEndToEndTests`
(`GetById_Should_Throw_NotFound_When_RfqBelongsToAnotherCompany`,
`Send_Should_Throw_NotFound_When_RfqBelongsToAnotherCompany`).

## Known gaps

- **No background Expiration sweep** - see "Status lifecycle and lazy Expiration" above.
- **RfqNumberGenerator's Serializable isolation is not fully guaranteed under SQLite** (the test provider) -
  acceptable for this pass's single-process test scope, not a guarantee under real concurrent SQLite load;
  SQL Server (the real deployment target) enforces it properly.
- **No supplier-facing response channel** - an RFQ tracks invitations as records only; suppliers cannot log
  in and respond through this system yet (Supplier Quotation, out of scope, will need to solve this).
- **The cross-company IDOR gap this pass fixed for RFQ still exists on Purchase Request's own handlers** -
  not fixed here since the task scope was RFQ only; flagged for a future pass.
- **No Import/Export, Dashboard, or Reports** for RFQ - explicitly out of scope per the Phase 4 roadmap
  revision (`PROGRESS.md`), same reasoning as Purchase Request.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/HTTP references; the union/sum line-derivation algorithm
  and the Revision copy-forward orchestration both live in the Application layer, not Domain; the aggregate
  only ever stores already-validated ids and already-computed values. DDD/CQRS/module-boundary compliance
  verified - Purchase -> Supplier/Product/Warehouse/Attachment all flow through REST/HTTP only, Purchase ->
  PurchaseRequest is same-module/same-schema (not a boundary crossing), no cross-module DbContext/Repository
  reference anywhere.
- **Database**: `purchase` schema; unique index on `(CompanyId, Code)`; indexes on `TenantId`/`Status`/
  `ExpirationDate`/`PreviousRfqId`. Soft-delete query filter applied. `Quantity` mapped `decimal(18,6)` per
  database-standard.md (stricter than Purchase Request's own pre-existing `decimal(18,4)`, a deliberate
  non-matching choice - RFQ follows the written standard exactly rather than copying the sibling's value).
- **Security**: every endpoint requires an explicit `[Authorize(Policy = "Purchase.Rfq.*")]`, verified by
  `RfqPermissionTests`; Company-ownership verified on every load-by-id path (this pass's own fix, see above).
- **Audit**: Create/Invite/Remove/Send/Close/Cancel/Revise are all `IAuditableCommand`; one domain event per
  aggregate transition.
- **Workflow**: deliberately not used for RFQ transitions - see "Workflow" above for the reasoning.
- **Testing**: 20 unit tests (`Rfq` guard clauses/full lifecycle, `RfqLineDerivation`'s union/sum algorithm,
  `RfqRevisionCodeGenerator`'s suffix computation) + 34 integration tests (SQLite-backed repository
  round-trip proving Lines/SourceRequests/Suppliers all survive a save/reload cycle, the client-assigned-key
  supplier-invitation fix, a RowVersion concurrency test, the permission-policy reflection tests, true
  end-to-end pipeline tests - Create → Invite → Send → Supplier notified → Close; the lazy-Expired
  transition; Revise superseding the previous version and carrying lines/suppliers forward; two cross-company
  isolation regression tests) = 78 new Purchase tests, all passing, zero regressions elsewhere (solution
  total 913 tests passing, 0 failures).
- Migration: `AddRfq` generated (`Rfq`, `RfqLine`, `RfqSourceRequest`, `RfqSupplierInvitation`,
  `RfqNumberSequence` tables under the `purchase` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

---

# Supplier Quotation

The system's own record of a specific Supplier's response to an RFQ - price, discount, tax, currency,
delivery lead time, validity, Incoterms, and payment terms - entered by the Purchase Officer, never a
Supplier-facing portal submission. Full business analysis and architecture design live in
`docs/specifications/usecases/purchase/SupplierQuotation.md` (read that first for the complete rule set).

## Aggregate

**`SupplierQuotation`** (Company-owned, sibling to `Rfq`/`PurchaseRequest`) - `Code` (unique per company,
generated in-module - same numbering correction as RFQ, no Document Number module exists), `RfqId`,
`SupplierId` (must be among the referenced Rfq's own invited Suppliers), `PreviousSupplierQuotationId`
(nullable, Revision only), `CurrencyId`/`ExchangeRate` (frozen at entry, validated once), `ValidUntil`,
`DeliveryLeadTimeDays`, `Incoterms`/`PaymentTerms` (free-form - no owning master-data module yet, same
category of gap as Purchase Request's `CostCenter`), `Remark`, `Status`
(Draft/Submitted/Accepted/Rejected/Expired/Cancelled), `WorkflowInstanceId`. Owned `SupplierQuotationLine`
collection (`ProductId`/`Quantity`/`UnitPrice`/`DiscountPercentage`/`TaxProfileId`/`LineTotal`, populated
only at Create/Revision-replay) - every line's `ProductId` must be present on the referenced Rfq's own
Lines (validated in the Application layer, a cross-aggregate rule - aggregates never reference each other
directly), Quantity may legitimately differ from the RFQ's own requested quantity.

## Status lifecycle - mirrors Quotation/Purchase Request, not RFQ

`Draft -> Submitted -> Accepted`/`Rejected`; `Draft`/`Submitted`/`Accepted -> Expired` (lazy, same
no-background-sweep simplification as RFQ's own `ApplyExpirationIfDue`); `Draft`/`Submitted -> Cancelled`.
Unlike RFQ (which deliberately skips Workflow), Submit starts a real Workflow approval instance
(`"SupplierQuotationApproval"`) and `SupplierQuotationWorkflowOutcomeHandler` is the only place
`Accept()`/`Reject()` are called - no direct Accept/Reject API endpoint, identical shape to
`PurchaseRequestWorkflowOutcomeHandler`/`QuotationWorkflowOutcomeHandler`. Accepting a Supplier's offer is a
commitment-adjacent decision worth an internal review step, unlike RFQ's own unilateral procurement actions.

## Revision

Identical mechanism to RFQ's own (`ReviseSupplierQuotationCommandHandler` mirrors `ReviseRfqCommandHandler`
exactly): marks the previous superseded (always ends Cancelled), computes a new `SQ-###-R{n}` code via the
shared `RevisionCodeGenerator` (extracted from RFQ's own original `RfqRevisionCodeGenerator` during this
feature's implementation into `Application/Common/Services/RevisionCodeGenerator.cs`, since both features
use the identical suffix algorithm - `ReviseRfqCommand` was updated to use the shared copy too, avoiding a
duplicate), then replays the previous version's lines/header through the ordinary `Create` factory. A fresh
`ValidUntil` is required on Revision (not copied forward), same reasoning as RFQ's own `NewExpirationDate`.

## Comparison / Scoring - the extensible selection-policy requirement

`CompareSupplierQuotationsQuery` (nested under `/api/v1/purchase/rfqs/{rfqId}/supplier-quotations/comparison`
- an absolute route override on `SupplierQuotationsController`, since comparison is fundamentally an
RFQ-scoped view) operates over every non-Cancelled Supplier Quotation for one RFQ, entirely read-only (CQRS:
queries never modify state - no Supplier Quotation's own Status ever changes as a result of running a
comparison). Each quotation's tax-inclusive total price (resolved via `ITaxProfileService.GetRateAsOfAsync`,
converted to one comparison currency via its own frozen `ExchangeRate`) and delivery lead time are computed,
then scored by the pluggable `ISupplierQuotationScoringPolicy` port under caller-supplied (or default 50/50)
`SupplierQuotationScoringWeights` - satisfying "selection policy must support future Rule Engine
integration" and "do not hardcode supplier selection": the shipped `DefaultSupplierQuotationScoringPolicy`
is a pure min-max-normalize-then-weight algorithm, and a future `RuleEngineSupplierQuotationScoringPolicy`
could implement the same interface (delegating to Rule Engine's own `EvaluateRulesQuery`) with zero change
to the query handler. **Recommended Supplier** is a computed suggestion only, returned alongside the full
comparison table - Accept/Reject remains the Purchase Officer's own Workflow-mediated decision regardless of
what the comparison recommends. Expired quotations remain in the comparison table (flagged) but are never
the computed recommendation; Cancelled quotations are excluded entirely. Ties are broken deterministically
by earliest `CreatedAt`.

## Cross-module validation

`ICurrencyValidationService`/`HttpCurrencyValidationService` and `ITaxProfileService`/`HttpTaxProfileService`
(both new Purchase-owned copies, mirroring Sales' own identically-named ports exactly per the established
no-shared-library convention) - `GET /api/v1/master/currencies/{id}` and
`GET /api/v1/master/tax-profiles/{id}` / `.../rate?asOfDate=`. `ISupplierValidationService` is reused
unchanged from RFQ - Supplier Quotation only needs to confirm Supplier membership in the Rfq's own
invitation list (a Purchase-internal check against the already-loaded `Rfq` aggregate), not a second HTTP
call to Supplier.

## Notification integration

`SupplierQuotationAcceptedNotificationHandler`/`RejectedNotificationHandler` notify the Supplier, addressed
by `Name` resolved via the existing `ISupplierValidationService` (already registered for RFQ's own Send
notification - reused unchanged, no new Notification capability invented).

## Attachment Foundation integration

`EntityType = "Purchase.SupplierQuotation"` - a new reservation, proven via new `[Theory]` cases added to
Attachment's own test suite (`AttachmentPipelineEndToEndTests`, `AttachmentRepositoryTests`,
`AttachmentFileTests`) alongside the pre-existing `Purchase.Rfq`/`Purchase.PurchaseOrder` cases, mirroring
how Purchase Request proved its own EntityType. The frontend's `SupplierQuotationDetailView.vue` embeds
`AttachmentPanel.vue` directly.

## Security review - company isolation applied proactively

Unlike RFQ (which needed a follow-up fix for a cross-company IDOR gap found during its own security review),
this feature's `SupplierQuotationCompanyGuard.EnsureBelongsToCompany` was written into every handler that
loads an aggregate by id from the start (`GetSupplierQuotationByIdQuery`, `SubmitSupplierQuotationCommand`,
`CancelSupplierQuotationCommand`, `ReviseSupplierQuotationCommand`), applying the lesson RFQ's review
surfaced rather than repeating the gap. `CompareSupplierQuotationsQuery` verifies the referenced Rfq's
Company ownership via the existing `RfqCompanyGuard`, then applies its own additional
`Where(q => q.CompanyId == companyId)` defense-in-depth filter over the Supplier Quotations it reads - not
solely reliant on the Rfq-level check. An independent security review pass found no findings.

## Permissions

`Purchase.SupplierQuotation.Create`/`Read`/`Submit`/`Cancel`/`Revise` - per-action granularity; `Compare`
reuses `Read` (a read operation over data the caller can already individually read, no separate policy).
Verified by `SupplierQuotationPermissionTests`' reflection-based check.

## Infrastructure

`SupplierQuotationConfiguration` (`purchase` schema, owned `SupplierQuotationLine` table - no
client-assigned-key fix needed, lines populate once at Create like `RfqLine`, unlike `Rfq`'s own
`Suppliers` collection), `SupplierQuotationRepository`, `SupplierQuotationSearchReadStore`,
`SupplierQuotationNumberSequence`/`SupplierQuotationNumberGenerator`, `AddSupplierQuotation` migration.

## Api

`SupplierQuotationsController` (`/api/v1/purchase/supplier-quotations` - search, get, create, submit,
cancel, revise; plus the nested `/api/v1/purchase/rfqs/{rfqId}/supplier-quotations/comparison`).

## Frontend

`frontend/src/modules/purchase/supplier-quotations/` - `api.ts`, `types.ts`,
`views/SupplierQuotationListView.vue`/`CreateView.vue`/`DetailView.vue`/`ComparisonView.vue`, mirroring
RFQ's own frontend shape, embedding `AttachmentPanel.vue` in the detail view and reusing the shared
`workflowApi` client for Accept/Reject. Routed under `/purchase/supplier-quotations/*` and
`/purchase/rfqs/:rfqId/supplier-quotations/comparison`; nav link added to `DefaultLayout.vue`.

## Known gaps

- **No background Expiration sweep** - same documented simplification as RFQ's own.
- **Comparison scoring weights are unvalidated query parameters** - a caller could pass a negative or
  extreme weight, which only affects the ordering/score of a read-only comparison the caller is already
  authorized to view (no security boundary crossed, no data mutated) - not fixed as a deliberate
  proportionality call, not an oversight.
- **No supplier-facing response channel** - same reasoning as RFQ's own equivalent gap.
- **Incoterms/PaymentTerms are free-form, unvalidated fields** - no owning master-data module exists yet.
- **No Import/Export, Dashboard, or Reports** for Supplier Quotation - explicitly out of scope per the
  Phase 4 roadmap revision, same reasoning as Purchase Request/RFQ.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/HTTP references; cross-aggregate validation (Supplier
  invitation membership, line-product-on-Rfq check) and the comparison/scoring computation both live in the
  Application layer, not Domain. DDD/CQRS/module-boundary compliance verified - Purchase ->
  Supplier/Currency/Tax/Attachment/Workflow all flow through REST/HTTP only, Purchase -> Rfq is
  same-module/same-schema (not a boundary crossing), no cross-module DbContext/Repository reference
  anywhere.
- **Database**: `purchase` schema; unique index on `(CompanyId, Code)`; indexes on `TenantId`/`RfqId`/
  `SupplierId`/`Status`/`ValidUntil`/`PreviousSupplierQuotationId`/`WorkflowInstanceId`. Soft-delete query
  filter applied.
- **Security**: every endpoint requires an explicit `[Authorize(Policy = "Purchase.SupplierQuotation.*")]`,
  verified by `SupplierQuotationPermissionTests`; Company-ownership verified on every load-by-id path from
  the start (see "Security review" above).
- **Audit**: Create/Submit/Cancel/Revise are all `IAuditableCommand`; one domain event per aggregate
  transition.
- **Workflow**: Submit starts a real `WorkflowInstance`; Accept/Reject only ever applied by
  `SupplierQuotationWorkflowOutcomeHandler` reacting to `ApprovalOutcomeAnnounced`, never from a controller
  action directly.
- **Testing**: 25 unit tests (`SupplierQuotation` guard clauses/full lifecycle,
  `DefaultSupplierQuotationScoringPolicy`'s normalization/weighting/tie-break logic) + 54 integration tests
  (SQLite-backed repository round-trip, a RowVersion concurrency test, the permission-policy reflection
  tests, true end-to-end pipeline tests - Create → Submit → Workflow announces Accepted → Supplier notified;
  product-not-on-RFQ and supplier-not-invited rejections; Revise superseding and carrying lines forward;
  a three-way comparison proving correct pricing/scoring/recommendation; an all-Cancelled empty-comparison
  case; two cross-company isolation regression tests) + 3 new Attachment `[Theory]` cases = 82 new tests,
  all passing, zero regressions elsewhere (solution total 913 → 960).
- Migration: `AddSupplierQuotation` generated (`SupplierQuotation`, `SupplierQuotationLine`,
  `SupplierQuotationNumberSequence` tables under the `purchase` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

---

# Purchase Order

The first Purchase-module document representing a binding external commitment to a Supplier - created either
from an Accepted Supplier Quotation (carrying forward its Supplier/Currency/pricing) or manually (an ad-hoc
purchase with no upstream document). Full business analysis and architecture design live in
`docs/specifications/usecases/purchase/PurchaseOrder.md` (read that first for the complete rule set).

## Aggregate

**`PurchaseOrder`** (Company-owned, sibling to `SupplierQuotation`/`Rfq`/`PurchaseRequest`) - `Code` (unique
per company, generated in-module - same numbering correction as RFQ/Supplier Quotation, no Document Number
module exists), `SourceSupplierQuotationId` (nullable - null for a Manual order), `SupplierId`,
`BuyerId`/`BuyerName` (captured at Create, same shape as `PurchaseRequest.RequestedBy`/`RequestedByName`),
`PreviousPurchaseOrderId` (nullable, Revision only), `CurrencyId`/`ExchangeRate` (frozen at entry),
`ExpectedDeliveryDate`, `Incoterms`/`PaymentTerms` (free-form - no owning master-data module yet, same
category of gap as Purchase Request's `CostCenter`), `Remark`, `Status`
(Draft/Submitted/Approved/Rejected/Cancelled - `PartiallyReceived`/`Closed` deliberately **not** introduced
this pass, since no command in this feature transitions into them; a future Goods Receipt feature will extend
this enum when it is actually built). Owned `PurchaseOrderLine` collection
(`SourceSupplierQuotationLineId`/`ProductId`/`WarehouseId`/`Quantity`/`UnitPrice`/`DiscountPercentage`/
`TaxProfileId`/`LineTotal`/`ReceivedQuantity`, populated only at Create/Revision-replay) -
`SourceSupplierQuotationLineId` is null on a Manual order's lines; `ReceivedQuantity` defaults to zero and is
reserved schema for a future Goods Receipt feature - no command in this pass ever mutates it away from zero.

## Two creation paths, one aggregate factory

`CreatePurchaseOrderFromSupplierQuotationCommandHandler` and `CreateManualPurchaseOrderCommandHandler` both
call the same `PurchaseOrder.Create` factory - the aggregate itself has no notion of "which path created me"
beyond `SourceSupplierQuotationId`/each line's `SourceSupplierQuotationLineId`. They differ in what they
validate and where line data comes from:

- **From-quotation**: the referenced `SupplierQuotation` must exist, belong to the same Company, and be
  `Accepted`; every requested line's `SourceSupplierQuotationLineId` must belong to it; `ProductId`/
  `UnitPrice`/`DiscountPercentage`/`TaxProfileId` are resolved server-side from the quotation's own line -
  never re-entered by the caller (only `WarehouseId` and `OrderQuantity` are caller-supplied per line).
  `SupplierId`/`CurrencyId`/`ExchangeRate` are copied from the quotation and frozen - not independent inputs
  on this path.
- **Manual**: no source-aggregate read at all - `SupplierId`, `CurrencyId`, and each line's `ProductId`/
  `WarehouseId`/`TaxProfileId` are all caller-supplied and independently validated via the existing
  `ISupplierValidationService`/`ICurrencyValidationService`/`IProductValidationService`/
  `IWarehouseValidationService`/`ITaxProfileService` ports (all reused unchanged from RFQ/Purchase
  Request/Supplier Quotation - no new HTTP client port was needed for this feature).

## Partial Order and Outstanding Quantity

A Supplier Quotation line's outstanding quantity (its own quoted `Quantity` minus the sum of `Quantity`
across every **non-Cancelled** Purchase Order line referencing it) is computed at read/validation time via a
new `IPurchaseOrderSearchReadStore.GetOrderedQuantityAsync` - a plain EF `GroupBy`/`SumAsync` read, **never
stored on or synced back to `SupplierQuotation` itself** (one-aggregate-one-transaction, per
`module-boundary-standard.md`'s Aggregate Rule). More than one Purchase Order may legitimately reference the
same Supplier Quotation over time as long as outstanding quantity remains - this is the intended shape of
"Partial Order," not an exception; ordering more than the remaining outstanding amount is rejected
(`PURCHASE_ORDER_QUANTITY_EXCEEDS_OUTSTANDING`). Cancelling a Purchase Order excludes its lines from the sum
immediately, releasing whatever quantity it had claimed back to the quotation's own outstanding pool - no
special-case code needed, this falls directly out of the query's own `Status != Cancelled` filter. The same
computation backs a new nested read endpoint,
`GET /api/v1/purchase/supplier-quotations/{id}/outstanding-lines`, so a Buyer can see remaining orderable
quantity before creating a Purchase Order.

## Status lifecycle and Approval - mirrors Supplier Quotation, with one divergence

`Draft -> Submitted -> Approved`/`Rejected`; `Draft`/`Submitted`/**`Approved` -> Cancelled`** (the one
deliberate divergence from Supplier Quotation's own Draft/Submitted-only Cancel - a Buyer may still need to
call off an order even after Approval, as long as nothing has been received against it yet; blocked once any
line has `ReceivedQuantity > 0`, always satisfied today since no command mutates it, stated for forward
consistency with the future Goods Receipt feature). Submit starts a real Workflow approval instance
(`"PurchaseOrderApproval"`) and `PurchaseOrderWorkflowOutcomeHandler` is the only place `Approve()`/
`Reject()` are called - no direct Approve/Reject API endpoint, identical shape to
`SupplierQuotationWorkflowOutcomeHandler`/`PurchaseRequestWorkflowOutcomeHandler`. Approving a Purchase Order
is the point the company is actually committed to the Supplier - the single most consequential transition in
the Purchase module's transactional core so far.

## Revision

`RevisePurchaseOrderCommandHandler` mirrors `ReviseSupplierQuotationCommandHandler` exactly: marks the
previous superseded (always ends Cancelled), computes a new `PO-###-R{n}` code via the shared
`RevisionCodeGenerator` (no third copy), then replays the previous version's header/lines - including each
line's own `SourceSupplierQuotationLineId` - through the ordinary `Create` factory. Available from
Submitted/Approved/Rejected only (not Draft - keep editing directly; not Cancelled - a cancelled commitment
was called off entirely, a brand-new Create is the correct action). A fresh `NewExpectedDeliveryDate` is
required on Revision (not copied forward), the same "fresh value required" convention RFQ's
`NewExpirationDate`/Supplier Quotation's `NewValidUntil` already establish. Because Cancelled orders are
excluded from `GetOrderedQuantityAsync`'s own sum, a Revision never double-counts outstanding quantity
against its source quotation.

## Cross-module validation

No new ports - reuses every existing Purchase-owned validation service unchanged:
`ISupplierValidationService` (from RFQ), `ICurrencyValidationService`/`ITaxProfileService` (from Supplier
Quotation), `IProductValidationService`/`IWarehouseValidationService` (from Purchase Request). Purchase ->
Supplier Quotation is a same-module/same-schema plain `Guid` read via the existing
`ISupplierQuotationRepository` - not a boundary crossing.

## Notification integration

`PurchaseOrderApprovedNotificationHandler`/`RejectedNotificationHandler` notify the Buyer by `BuyerName`
captured on the aggregate at Create - mirrors `PurchaseRequestApprovedNotificationHandler`'s exact shape,
simpler than Supplier Quotation's own (which needed a second HTTP round-trip to resolve the Supplier's
name).

## Attachment Foundation integration

`EntityType = "Purchase.PurchaseOrder"` - already reserved and proven in Attachment's own test suite ahead
of this feature (Phase 3.5); this is its first real consumer, no follow-up `[Theory]` case needed (unlike
Supplier Quotation's own EntityType, which needed one added). The frontend's `PurchaseOrderDetailView.vue`
embeds `AttachmentPanel.vue` directly.

## Security review - applied proactively from the start

Every load-by-id path (`GetPurchaseOrderByIdQuery`, `SubmitPurchaseOrderCommand`, `CancelPurchaseOrderCommand`,
`RevisePurchaseOrderCommand`, and the `SupplierQuotation` load inside
`CreatePurchaseOrderFromSupplierQuotationCommand`/`GetOutstandingSupplierQuotationLinesQuery`) verifies
Company ownership immediately after loading - `PurchaseOrderCompanyGuard.EnsureBelongsToCompany` (new, for
`PurchaseOrder`) and the existing `SupplierQuotationCompanyGuard.EnsureBelongsToCompany` (reused unchanged
for the `SupplierQuotation` reads) - applying RFQ's own security-review lesson and Supplier Quotation's
proactive precedent from the start again, not as a follow-up fix.

## Permissions

`Purchase.PurchaseOrder.Create`/`Read`/`Submit`/`Cancel`/`Revise` - per-action granularity; both creation
paths (from-quotation and manual) share the single `Create` permission, since provenance is a command choice,
not a policy distinction; the outstanding-lines read endpoint reuses `Read`. Verified by
`PurchaseOrderPermissionTests`' reflection-based check.

## Infrastructure

`PurchaseOrderConfiguration` (`purchase` schema, owned `PurchaseOrderLine` table - no client-assigned-key fix
needed, lines populate once at Create like `SupplierQuotationLine`, unlike `Rfq`'s own `Suppliers` collection
- with an explicit `IX_PurchaseOrderLine_SourceSupplierQuotationLineId` index backing the outstanding-quantity
query's own `GROUP BY`), `PurchaseOrderRepository`, `PurchaseOrderSearchReadStore`,
`PurchaseOrderNumberSequence`/`PurchaseOrderNumberGenerator`, `AddPurchaseOrder` migration.

## Api

`PurchaseOrdersController` (`/api/v1/purchase/purchase-orders` - search, get, create (from quotation), create
manual, submit, cancel, revise; plus the nested
`/api/v1/purchase/supplier-quotations/{supplierQuotationId}/outstanding-lines`).

## Frontend

`frontend/src/modules/purchase/purchase-orders/` - `api.ts`, `types.ts`,
`views/PurchaseOrderListView.vue`/`CreateFromQuotationView.vue`/`CreateManualView.vue`/`DetailView.vue`,
mirroring Supplier Quotation's own frontend shape, embedding `AttachmentPanel.vue` in the detail view and
reusing the shared `workflowApi` client for Approve/Reject. Routed under `/purchase/purchase-orders/*`; nav
link added to `DefaultLayout.vue`.

## Known gaps

- **No Goods Receipt or stock posting** from an Approved Purchase Order - out of scope, pending Phase 4's own
  recorded minimal Inventory Stock Ledger prerequisite (`PROGRESS.md`).
- **`ReceivedQuantity` is reserved schema, not yet mutated by any command** - see "Partial Order and
  Outstanding Quantity" above.
- **A concurrent partial-order race on `GetOrderedQuantityAsync` is a documented, accepted gap** - two
  simultaneous from-quotation Create requests against the same line could both read a stale outstanding
  snapshot before either commits, together over-ordering past the true outstanding amount. Closing it would
  require a Serializable-isolation locking read (mirroring `PurchaseOrderNumberGenerator`'s own increment
  pattern) within the same transaction as the insert - not implemented this pass, since the BA spec's own
  Acceptance Criteria/Edge Cases describe sequential ordering only.
- **Incoterms/PaymentTerms are free-form, unvalidated fields** - no owning master-data module exists yet.
- **No Import/Export, Dashboard, or Reports** for Purchase Order - explicitly out of scope per the Phase 4
  roadmap revision, same reasoning as Purchase Request/RFQ/Supplier Quotation.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/HTTP references; cross-aggregate validation (source
  quotation Accepted-state and line-membership checks, the outstanding-quantity computation) lives entirely
  in the Application layer, not Domain. DDD/CQRS/module-boundary compliance verified - Purchase ->
  Supplier/Currency/Tax/Product/Warehouse/Attachment/Workflow all flow through REST/HTTP only (reusing
  existing ports, no new ones), Purchase -> SupplierQuotation is same-module/same-schema (not a boundary
  crossing), no cross-module DbContext/Repository reference anywhere.
- **Database**: `purchase` schema; unique index on `(CompanyId, Code)`; indexes on `TenantId`/
  `SourceSupplierQuotationId`/`SupplierId`/`Status`/`ExpectedDeliveryDate`/`PreviousPurchaseOrderId`/
  `WorkflowInstanceId`, plus `PurchaseOrderLine`'s own `SourceSupplierQuotationLineId` index. Soft-delete
  query filter applied.
- **Security**: every endpoint requires an explicit `[Authorize(Policy = "Purchase.PurchaseOrder.*")]`,
  verified by `PurchaseOrderPermissionTests`; Company-ownership verified on every load-by-id path from the
  start (see "Security review" above).
- **Audit**: both Create commands, Submit, Cancel, Revise are all `IAuditableCommand`; one domain event per
  aggregate transition.
- **Workflow**: Submit starts a real `WorkflowInstance`; Approve/Reject only ever applied by
  `PurchaseOrderWorkflowOutcomeHandler` reacting to `ApprovalOutcomeAnnounced`, never from a controller
  action directly.
- **Testing**: 20 unit tests (`PurchaseOrder` guard clauses/full lifecycle, including the
  Draft/Submitted/Approved Cancel divergence from Supplier Quotation) + 20 integration tests (SQLite-backed
  repository round-trip, a RowVersion concurrency test, the permission-policy reflection tests, a true
  end-to-end pipeline test - Create-from-quotation → Submit → Workflow announces Approved → Buyer notified;
  Manual Create; Partial Order - two Purchase Orders against one Supplier Quotation line succeed, a third
  exceeding the remainder is rejected; Cancel releasing outstanding quantity; Revise superseding without
  double-counting outstanding quantity; two cross-company isolation regression tests) = 40 new tests, all
  passing, zero regressions elsewhere (solution total 960 → ~1000).
- Migration: `AddPurchaseOrder` generated (`PurchaseOrder`, `PurchaseOrderLine`, `PurchaseOrderNumberSequence`
  tables under the `purchase` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

---

# Goods Receipt

The transaction that finally connects Purchase's paper commitment (the Purchase Order) to Inventory's
physical reality - records what actually arrived, into which Warehouse, and posts it as real stock through
Inventory's Stock Ledger Foundation (Phase 4.5). Full business analysis and architecture design live in
`docs/specifications/usecases/purchase/GoodsReceipt.md` (read that first for the complete rule set).

## Aggregate

**`GoodsReceipt`** (Company-owned, sibling to `PurchaseOrder`) - `Code` (unique per company, in-module `GR-`
prefix), `PurchaseOrderId` (always required - no manual/standalone path, unlike Purchase Order's own two
creation paths), `ReceiverId`/`ReceiverName` (captured at Create, mirrors `PurchaseOrder.BuyerId`/`BuyerName`
exactly), `ReceiptDate`, `InspectionStatus` (`Pending`/`Passed`/`Failed`, header-level, recordable only while
`Draft`), `Remark`, `Status` (`Draft`/`Submitted`/`Received`/`Cancelled` - deliberately no separate
Approved/Rejected pair; the Workflow module's positive outcome *is* physical receipt completion). Owned
`GoodsReceiptLine` collection (`SourcePurchaseOrderLineId`/`ProductId` (copied)/`WarehouseId` (independently
selected per line)/`Quantity`/`LotNumber`/`BatchNumber`/`SerialNumbers`/`Remark`, populated only at Create).

## Lot / Batch / Serial - not uniformly "placeholder"

`LotNumber`/`BatchNumber` are **real pass-through integration** - forwarded unchanged to Inventory's own
`PostReceiptAsync`, which `StockItem` already understands natively (lot-scoped stock rows). `SerialNumbers`
is **captured-only placeholder** - stored on the line for record-keeping but not forwarded to Inventory this
pass, since Inventory's own Stock Ledger Foundation has no serial-level posting capability yet. This
distinction is the single most important nuance of this feature's "Lot/Batch/Serial placeholder integration"
requirement - treating all three identically would have been wrong.

## Partial Receipt, Multiple Receipts, Remaining Quantity

Mirrors Purchase Order's own outstanding-quantity mechanism against Supplier Quotation exactly, one document
further down the chain: a new `IGoodsReceiptSearchReadStore.GetReceivedQuantityAsync` computes each Purchase
Order line's remaining quantity (ordered minus the sum of non-Cancelled Goods Receipt lines referencing it)
at read/validation time - **never written back to `PurchaseOrder`/`PurchaseOrderLine`**, which remain
exactly as Purchase Order's own spec already documented (`ReceivedQuantity` still unused/reserved schema;
this feature is self-sufficient rather than reopening Purchase Order's own aggregate). More than one Goods
Receipt may reference the same Purchase Order over time; a new nested
`GET /api/v1/purchase/purchase-orders/{id}/remaining-lines` endpoint exposes remaining quantity to the
Receiver ahead of creating a Goods Receipt.

## Inventory Posting integration - the key new cross-module boundary

A new **Purchase-owned** `IInventoryPostingService`/`HttpInventoryPostingService`
(`Application/Common/Ports`, `Infrastructure/ExternalServices`) - a distinct type from Inventory's own
identically-named Application-layer interface, no shared library reference - calls Inventory's public
`POST /api/v1/inventory/transactions/receipts` **once per `GoodsReceiptLine`, not once per `GoodsReceipt`**,
using `ReferenceType = "Purchase.GoodsReceiptLine"` and `ReferenceId = line.Id`. This is a deliberate
correction over a naive "reference the whole document" design: two lines can legitimately share the same
`(ProductId, WarehouseId)` with different lots, and Inventory's own idempotency key is `(ReferenceType,
ReferenceId, ProductId, WarehouseId)` - collapsing both lines under one shared `ReferenceId` would make the
second look like a duplicate of the first and silently skip it. `GoodsReceiptWorkflowOutcomeHandler` posts
every line only after a final Approved Workflow outcome, and only calls `MarkReceived()` once **every**
line's posting call has succeeded - if one fails partway, the exception propagates, no status change is
persisted, and the lines that already posted remain posted (idempotent on Inventory's own side), so a later
retry only re-attempts the failed line. **Purchase never touches an Inventory table or DbContext directly
anywhere in this feature** - confirmed via direct grep that no file under `ERP.Modules.Purchase.*` references
`ERP.Modules.Inventory` at all.

## Status lifecycle and Workflow

Submit starts a real Workflow approval instance (`"GoodsReceiptApproval"`); `GoodsReceiptWorkflowOutcomeHandler`
is the only place `MarkReceived()`/`Cancel()` (via a rejected outcome) are called - no direct API endpoint
for either. Cancel is also available directly from `Draft`/`Submitted` (never once `Received` - a future
Purchase Return concern, out of scope here). No Revision capability exists for this feature (unlike Purchase
Order/Supplier Quotation/RFQ) - a mistaken Draft/Submitted Goods Receipt can only be Cancelled and re-created.

## Cross-module validation

Reuses the existing `IWarehouseValidationService` unchanged - no new port needed beyond the new Inventory
Posting one above. Purchase -> PurchaseOrder is a same-module/same-schema plain `Guid` read via the existing
`IPurchaseOrderRepository` - not a boundary crossing.

## Notification integration

`GoodsReceiptReceivedNotificationHandler`/`CancelledNotificationHandler` notify the Receiver by
`ReceiverName` captured on the aggregate at Create, mirroring `PurchaseOrderApprovedNotificationHandler`'s
exact shape.

## Attachment Foundation integration

`EntityType = "Purchase.GoodsReceipt"` - **not** pre-reserved ahead of this feature (unlike
`Purchase.Rfq`/`Purchase.PurchaseOrder`), so 3 new `[Theory]` cases were added to Attachment's own test
suite, the same follow-up Supplier Quotation's own EntityType already needed. The frontend's
`GoodsReceiptDetailView.vue` embeds `AttachmentPanel.vue` directly.

## Permissions

`Purchase.GoodsReceipt.Create`/`Read`/`Submit`/`Cancel` - per-action granularity; recording Inspection
Status also reuses `Create` (part of finishing the Draft document, no separate permission was specified for
this feature); the remaining-lines read endpoint reuses `Read`. Verified by `GoodsReceiptPermissionTests`'
reflection-based check.

## Infrastructure

`GoodsReceiptConfiguration` (`purchase` schema, owned `GoodsReceiptLine` table with `SerialNumbers` stored as
a comma-joined string via the same `ValueConverter`/`ValueComparer` pattern
`InventoryReservation.SerialNumbers` already established in Inventory - an independent Purchase-side copy,
not a shared type; an explicit `IX_GoodsReceiptLine_SourcePurchaseOrderLineId` index backs the
remaining-quantity query's own `GROUP BY`), `GoodsReceiptRepository`, `GoodsReceiptSearchReadStore`,
`GoodsReceiptNumberSequence`/`GoodsReceiptNumberGenerator`, `AddGoodsReceipt` migration.

## Api

`GoodsReceiptsController` (`/api/v1/purchase/goods-receipts` - search, get, create, record inspection,
submit, cancel; plus the nested `/api/v1/purchase/purchase-orders/{id}/remaining-lines`).

## Frontend

`frontend/src/modules/purchase/goods-receipts/` - `api.ts`, `types.ts`,
`views/GoodsReceiptListView.vue`/`CreateView.vue`/`DetailView.vue`/`PartialReceiptView.vue`/`HistoryView.vue`
- the last two back "Partial Receipt" and "Receipt History" as their own dedicated pages per this task's
explicit frontend list: `PartialReceiptView` pre-populates remaining quantities per line from the new
remaining-lines endpoint so a Receiver can lower Quantity for a genuine partial receipt; `HistoryView` is
`Search` scoped to one `purchaseOrderId` (no separate backend endpoint needed). Embeds `AttachmentPanel.vue`
in the detail view and reuses the shared `workflowApi` client for Approve/Reject. Routed under
`/purchase/goods-receipts/*` and nested under
`/purchase/purchase-orders/:purchaseOrderId/{receive,goods-receipts}`; nav link added to
`DefaultLayout.vue`.

## Known gaps

- **No Purchase Return** - out of scope, the last remaining Phase 4 transactional-core feature.
- **`SerialNumbers` is captured-only, not forwarded to Inventory** - see "Lot / Batch / Serial" above.
- **A concurrent partial-receiving race is an accepted, documented gap** - mirrors the same category of gap
  Purchase Order's own outstanding-quantity check documents; two simultaneous Create requests against the
  same Purchase Order line could both read a stale remaining-quantity snapshot before either commits - not
  closed this pass, since the BA spec's own Acceptance Criteria describe sequential receiving only.
- **No Import/Export, Dashboard, or Reports** for Goods Receipt - explicitly out of scope per the Phase 4
  roadmap revision, same reasoning as every prior Purchase document.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/HTTP references; cross-aggregate validation (source
  order Approved-state and line-membership checks, the remaining-quantity computation) lives entirely in
  the Application layer, not Domain. DDD/CQRS/module-boundary compliance verified - Purchase -> Warehouse/
  Attachment/Workflow all flow through REST/HTTP only (reusing existing ports), Purchase -> PurchaseOrder is
  same-module/same-schema (not a boundary crossing), Purchase -> Inventory flows through the new
  `IInventoryPostingService` HTTP port only - confirmed via direct grep that no file under
  `ERP.Modules.Purchase.*` references `ERP.Modules.Inventory` at all (no cross-module DbContext/Repository
  reference anywhere).
- **Database**: `purchase` schema; unique index on `(CompanyId, Code)`; indexes on `TenantId`/
  `PurchaseOrderId`/`Status`/`WorkflowInstanceId`, plus `GoodsReceiptLine`'s own
  `SourcePurchaseOrderLineId` index. Soft-delete query filter applied.
- **Security**: every endpoint requires an explicit `[Authorize(Policy = "Purchase.GoodsReceipt.*")]`,
  verified by `GoodsReceiptPermissionTests`; Company-ownership verified on every load-by-id path from the
  start (see "Security review" in CHANGELOG.md's own entry for this feature).
- **Audit**: Create, Record Inspection, Submit, Cancel are all `IAuditableCommand`; one domain event per
  aggregate transition.
- **Workflow**: Submit starts a real `WorkflowInstance`; `MarkReceived()`/`Cancel()` (via rejection) only
  ever applied by `GoodsReceiptWorkflowOutcomeHandler` reacting to `ApprovalOutcomeAnnounced`, never from a
  controller action directly.
- **Inventory Integration**: every successful receipt creates one `InventoryTransaction` per line through
  `IInventoryPostingService`, never a direct table/DbContext write; a partial-posting failure leaves the
  receipt `Submitted` rather than silently `Received`, safe to retry via Inventory's own per-line
  idempotency.
- **Testing**: 13 unit tests (`GoodsReceipt` guard clauses/full lifecycle) + 19 integration tests
  (SQLite-backed repository round-trip including `SerialNumbers` persistence, a RowVersion concurrency test,
  the permission-policy reflection tests, a true end-to-end pipeline test seeding a real Approved Purchase
  Order then proving Create → Submit → Workflow announces Approved → Inventory posting called once per line
  with distinct `ReferenceId`s → Received, source-order-not-Approved rejection, Partial Receipt/Multiple
  Receipts quantity enforcement, Cancel releasing remaining quantity, a rejected Workflow outcome cancelling
  without ever calling Inventory, an Inventory-posting-failure test proving the receipt stays `Submitted`,
  and two cross-company isolation regression tests) + 3 new Attachment `[Theory]` cases = 35 new tests, all
  passing, zero regressions elsewhere (solution total ~1020 → ~1055).
- Migration: `AddGoodsReceipt` generated (`GoodsReceipt`, `GoodsReceiptLine`, `GoodsReceiptNumberSequence`
  tables under the `purchase` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

---

# Purchase Return

The closing transaction of Phase 4's transactional core (`Purchase Request → RFQ → Supplier Quotation →
Purchase Order → Goods Receipt → Purchase Return`) - records goods sent back to a Supplier after they were
already received, and posts that departure as a real stock decrease through Inventory's Stock Ledger
Foundation. Full business analysis and architecture design live in
`docs/specifications/usecases/purchase/PurchaseReturn.md` (read that first for the complete rule set).

## Aggregate

**`PurchaseReturn`** (Company-owned, sibling to `GoodsReceipt`) - `GoodsReceiptId` (always required - no
manual/standalone path), `PurchaseOrderId` (copied)/`SupplierId` (resolved two hops away via the Goods
Receipt's own `PurchaseOrderId`, never a third independent input), `ReturnReason` (required, free-form),
`ReturnDate`/`Remark`, `Status` (`Draft`/`Submitted`/`Approved`/`Returned`/`Cancelled`). Owned
`PurchaseReturnLine` collection (`SourceGoodsReceiptLineId`/`ProductId`/`WarehouseId`/`Quantity`/`LotNumber`/
`BatchNumber` - all four copied from the source receipt line, never independently selected, since a return
departs from wherever the goods actually were).

## Approved and Returned are deliberately separate states

Unlike every prior Purchase document, this feature's Workflow outcome handler
(`PurchaseReturnWorkflowOutcomeHandler`) never touches Inventory - a final Approved outcome only records
the authorization decision (`Approve()`). Physical execution - posting Inventory Issue transactions and
transitioning to `Returned` - happens via a distinct, explicit `CompletePurchaseReturnCommand`
(`Approved`-only guard, `Purchase.PurchaseReturn.Complete` permission), never automatically from the
Workflow outcome. This is the one structural difference from `GoodsReceiptWorkflowOutcomeHandler`'s own
shape (which fuses approval and physical completion into one `Received` state) - driven directly by this
feature's own explicit 5-status list.

## Partial Return, Multiple Returns, Remaining Quantity

Mirrors Goods Receipt's own outstanding-quantity mechanism against Purchase Order exactly, one document
further down the chain: a new `IPurchaseReturnSearchReadStore.GetReturnedQuantityAsync` computes each Goods
Receipt line's remaining returnable quantity at read/validation time - never written back to
`GoodsReceipt`/`GoodsReceiptLine`. A new nested `GET /api/v1/purchase/goods-receipts/{id}/remaining-return-lines`
endpoint exposes this ahead of creating a Purchase Return.

## Inventory Issue integration - required activating Inventory's own `PostIssueAsync`

Phase 4.5 shipped `IInventoryPostingService.PostIssueAsync` (Inventory's own Application-layer interface) as
an interface-only `NotSupportedException` placeholder, since no consumer needed it yet. This feature's own
explicit "Return shall create Inventory Issue transactions" requirement made activating it a direct,
unavoidable prerequisite - not scope creep. See `src/Modules/Inventory/README.md`'s own Phase 4.5 addendum
for exactly what changed there (`InventoryTransaction.CreateIssue`, a real `PostIssueAsync` implementation
reusing the existing `StockItem.AdjustOnHand` unchanged, a new `PostGoodsIssueCommand`/`/issues` endpoint).

Purchase's own local `IInventoryPostingService` port (already built for Goods Receipt's own Receipt posting)
gained a second method, `PostIssueAsync`, implemented by `HttpInventoryPostingService` calling Inventory's
new `/issues` endpoint. `CompletePurchaseReturnCommandHandler` calls it **once per `PurchaseReturnLine`, not
once per document** (`ReferenceType = "Purchase.PurchaseReturnLine"`, `ReferenceId = line.Id`) - the same
per-line-not-per-document reasoning Goods Receipt's own Receipt posting already established. A
partial-completion failure leaves the return `Approved` (not `Returned`), safe to retry via Inventory's own
per-line idempotency. **Purchase never touches an Inventory table or DbContext directly anywhere in this
feature** - confirmed via direct grep that no file under `ERP.Modules.Purchase.*` references
`ERP.Modules.Inventory` at all.

## Status lifecycle and Workflow

Submit starts a real Workflow approval instance (`"PurchaseReturnApproval"`); a final Rejected outcome
transitions straight to `Cancelled` (no separate Rejected status, the same reasoning every prior Purchase
document applies). Cancel is available from `Draft`/`Submitted`/**`Approved`** (mirrors Purchase Order's own
Cancel-through-Approved reasoning - never once `Returned`, since stock has already left at that point). No
Revision capability exists for this feature (mirrors Goods Receipt's own constraint).

## Cross-module validation

No new port beyond the Inventory Issue one above - `SupplierId` is resolved by reading the Purchase Order
the Goods Receipt already points to (same-module reads, `IGoodsReceiptRepository`/`IPurchaseOrderRepository`,
not a boundary crossing).

## Notification integration

`PurchaseReturnReturnedNotificationHandler` notifies the Supplier by name (resolved via the existing
`ISupplierValidationService`, reused unchanged), mirroring `SupplierQuotationAcceptedNotificationHandler`'s
exact shape.

## Attachment Foundation integration

`EntityType = "Purchase.PurchaseReturn"` - not pre-reserved ahead of this feature, so 3 new `[Theory]` cases
were added to Attachment's own test suite. The frontend's `PurchaseReturnDetailView.vue` embeds
`AttachmentPanel.vue` directly.

## Permissions

`Purchase.PurchaseReturn.Create`/`Read`/`Submit`/`Complete`/`Cancel` - per-action granularity; no explicit
Permission section was given for this feature, so these follow the platform's established convention
exactly. Verified by `PurchaseReturnPermissionTests`' reflection-based check.

## Infrastructure

`PurchaseReturnConfiguration` (`purchase` schema, owned `PurchaseReturnLine` table with an explicit
`IX_PurchaseReturnLine_SourceGoodsReceiptLineId` index backing the remaining-quantity query's own
`GROUP BY`), `PurchaseReturnRepository`, `PurchaseReturnSearchReadStore`,
`PurchaseReturnNumberSequence`/`PurchaseReturnNumberGenerator` (`RET-` prefix, a fifth document series),
`AddPurchaseReturn` migration.

## Api

`PurchaseReturnsController` (`/api/v1/purchase/purchase-returns` - search, get, create, submit, complete,
cancel; plus the nested `/api/v1/purchase/goods-receipts/{id}/remaining-return-lines`).

## Frontend

`frontend/src/modules/purchase/purchase-returns/` - `api.ts`, `types.ts`,
`views/PurchaseReturnListView.vue`/`CreateView.vue`/`DetailView.vue` - the detail view's own "Complete
Return" button only appears once `Approved`, making the Approved-vs-Returned distinction visible in the UI
too. Embeds `AttachmentPanel.vue` and reuses the shared `workflowApi` client for Approve/Reject. Routed
under `/purchase/purchase-returns/*`; nav link added to `DefaultLayout.vue`.

## Known gaps

- **No partial Inventory rollback if `CompletePurchaseReturnCommand` fails partway** - the same accepted
  "idempotent per-line retry" shape Goods Receipt already documents.
- **A concurrent-partial-return race is an accepted, documented gap** - mirrors the same category of gap
  Goods Receipt's/Purchase Order's own remaining-quantity checks already document.
- **No Import/Export, Dashboard, or Reports** for Purchase Return - explicitly out of scope per the Phase 4
  roadmap revision, same reasoning as every prior Purchase document.

## Self-review (Definition of Done)

- **Architecture**: Domain has zero infrastructure/HTTP references; cross-aggregate validation (source
  receipt Received-state check, the remaining-quantity computation, Supplier resolution via Purchase Order)
  lives entirely in the Application layer, not Domain. DDD/CQRS/module-boundary compliance verified -
  Purchase -> Supplier/Attachment/Workflow all flow through REST/HTTP only, Purchase -> GoodsReceipt/
  PurchaseOrder are same-module/same-schema (not a boundary crossing), Purchase -> Inventory flows through
  the existing `IInventoryPostingService` HTTP port only (now with a second method) - confirmed via direct
  grep that no file under `ERP.Modules.Purchase.*` references `ERP.Modules.Inventory` at all.
- **Database**: `purchase` schema; unique index on `(CompanyId, Code)`; indexes on `TenantId`/
  `GoodsReceiptId`/`PurchaseOrderId`/`SupplierId`/`Status`/`WorkflowInstanceId`, plus
  `PurchaseReturnLine`'s own `SourceGoodsReceiptLineId` index. Soft-delete query filter applied.
- **Security**: every endpoint requires an explicit `[Authorize(Policy = "Purchase.PurchaseReturn.*")]`,
  verified by `PurchaseReturnPermissionTests`; Company-ownership verified on every load-by-id path from the
  start.
- **Audit**: Create, Submit, Complete, Cancel are all `IAuditableCommand`; one domain event per aggregate
  transition.
- **Workflow**: Submit starts a real `WorkflowInstance`; `Approve()`/`Cancel()` (via rejection) only ever
  applied by `PurchaseReturnWorkflowOutcomeHandler` reacting to `ApprovalOutcomeAnnounced`, never from a
  controller action directly; `MarkReturned()` only ever applied by `CompletePurchaseReturnCommandHandler`,
  a distinct, explicit action.
- **Inventory Integration**: every completed return creates one `InventoryTransaction` Issue per line
  through `IInventoryPostingService`, never a direct table/DbContext write; a partial-completion failure
  leaves the return `Approved` rather than silently `Returned`, safe to retry via Inventory's own per-line
  idempotency.
- **Testing**: 14 unit tests (`PurchaseReturn` guard clauses/full lifecycle including the
  Approved-vs-Returned separation) + 19 integration tests (SQLite-backed repository round-trip, a
  RowVersion concurrency test, the permission-policy reflection tests, a true end-to-end pipeline test
  seeding a real Received Goods Receipt then proving Create → Submit → Workflow announces Approved (no
  Inventory call yet) → Complete → Inventory Issue posted once per line → Returned,
  source-receipt-not-Received rejection, Partial Return/Multiple Returns quantity enforcement, Cancel
  releasing remaining quantity, a rejected Workflow outcome cancelling without ever calling Inventory, a
  Complete-failure test proving the return stays `Approved`, and two cross-company isolation regression
  tests) + 3 new Attachment `[Theory]` cases = 33 new Purchase tests + 3 Attachment cases, all passing, zero
  regressions elsewhere (solution total ~1055 → ~1096). See `src/Modules/Inventory/README.md`'s own Phase
  4.5 addendum for the 5 additional Inventory tests this feature's `PostIssueAsync` activation required.
- Migration: `AddPurchaseReturn` generated (`PurchaseReturn`, `PurchaseReturnLine`,
  `PurchaseReturnNumberSequence` tables under the `purchase` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

**Phase 4's transactional core is now fully complete**: Purchase Request → RFQ → Supplier Quotation →
Purchase Order → Goods Receipt → Purchase Return. Only Vendor Evaluation, Supplier Contract, Purchase
Dashboard, and Purchase Reports remain deferred out of this phase per the "Revision — 2026-07-14" note in
PROGRESS.md.

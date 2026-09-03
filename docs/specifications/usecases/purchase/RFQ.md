# Use Case Specification

Version: 1.0

Module: Purchase

UseCase: Request For Quotation (RFQ)

Priority: High

Type: Transactional Document

Aggregate Roots:

Rfq

---

# Business Goal

Let a Purchase Officer formally solicit price/terms offers from one or more Suppliers for the products and
quantities carried on one or more already-Approved Purchase Requests, without inventing pricing, without
selecting a winner, and without creating any commitment to buy.

An RFQ is a request, not a commitment. It never carries a price (that is Supplier Quotation's job, out of
scope this pass) and never results in a purchase obligation by itself (that is Purchase Order's job, out of
scope this pass). Its own scope stops at "sent to N suppliers, tracked to Closed/Expired/Cancelled" — supplier
replies, comparison, and award are Supplier Quotation's job (a separate, future aggregate).

---

# Actors

Purchase Officer (creates, revises, invites suppliers, sends, cancels)

Purchase Manager (same permissions unless the platform's Role/Permission configuration narrows them —
RFQ itself defines no manager-only action; it uses direct permission-gated commands, not Workflow approval,
per "Workflow" below)

Supplier (external; receives an invitation — RFQ tracks the invitation as a record, but no supplier-facing
portal/response exists yet, same category of gap as Purchase Request's own "no approver contact resolution")

System (raises domain events consumed by Notification)

API Integration

---

# Preconditions

User authenticated.

User belongs to Company.

User has the relevant `Purchase.Rfq.*` permission.

At least one Purchase Request exists with Status = Approved.

At least one Supplier exists (MasterData.Supplier).

---

# Input (Create)

Company

One or more source Purchase Request Ids (all must be Approved; all must belong to the same Company)

Expiration Date (the date by which supplier responses are wanted; must be in the future relative to
creation date)

Remark (optional)

Lines are **derived**, not typed by hand: every distinct (ProductId, WarehouseId) pair across the selected
Purchase Requests' lines becomes one RfqLine, with Quantity summed across all contributing Purchase Request
lines for that pair. This mirrors Purchase Request's own "no pricing on this document" posture — RFQ lines
still carry no price.

---

# Input (Supplier Invitation)

One or more SupplierIds to invite (added at Create time and/or afterward, while still Draft)

---

# Business Rules

## RFQ Numbering

**Correction (Architecture pass, 2026-07-14):** `docs/product/PRODUCT.md`/`ROADMAP.md`/`MODULES.md` list a
platform "Document Number" module under Phase 1, but `PROGRESS.md`'s actual Phase 1 completed-module
checklist never included it — it was never built, and the current task's explicit integration list (Purchase
Request, Supplier, Product, Attachment, Notification, Workflow, Audit) does not name it either. Per
`MODULES.md`'s own rule ("No AI Agent may invent a new module") and the user's "Implement ONLY RFQ" scope,
this feature does not create or depend on a Document Number module. Instead:

`Code` is generated **inside the Purchase module itself** by a company-scoped, gap-tolerant sequence
generator (`IRfqNumberGenerator` / `RfqNumberGenerator`, Infrastructure layer, backed by a small
`RfqNumberSequence` table in the `purchase` schema keyed on `CompanyId` with an atomic increment-and-return
update) producing `RFQ-{CompanySequence:D6}` (e.g. `RFQ-000123`), never hand-typed by the user. This mirrors
Purchase Request's own `Code` field shape (unique per Company) and stays entirely inside Purchase's own
schema/ownership, consistent with `module-boundary-standard.md`'s "no cross-module foreign keys" rule. If a
real Document Number module is built in a future phase, this generator's interface (`INextRfqCodeAsync`
signature) can be swapped for an HTTP call to it with zero change to `Rfq`'s own Domain layer, since the
aggregate only ever receives an already-generated `Code` string, exactly like `PurchaseRequest.Create` does
today.

## Sourcing from Purchase Requests

Every source Purchase Request must be Status = Approved at the moment it is added to an RFQ — Draft,
Submitted, Rejected, or Cancelled Purchase Requests cannot be selected. A Purchase Request may be sourced
into more than one RFQ (e.g. splitting a large request across multiple supplier pools is a legitimate
business scenario) — RFQ does not lock or change the Purchase Request's own Status. This is a deliberate,
documented decision: Purchase Request's lifecycle stays entirely local to itself; RFQ only reads it.

All selected Purchase Requests must belong to the same Company as the RFQ (Company-owned aggregate rule,
CLAUDE.md's Multi Company principle).

## Lines

An RFQ requires at least one line to be created (derived from its source Purchase Requests' lines — see
Input above). Lines cannot be manually added, removed, or re-priced directly; the only way to change an
RFQ's lines is a Revision (see below). No price field exists on `RfqLine`, matching Purchase Request's own
"no pricing" rule.

## Supplier Invitation

An RFQ requires at least one invited Supplier before it can be Sent. Suppliers can be added while the RFQ
is Draft. Removing an already-invited Supplier is only allowed while Draft. Once Sent, the supplier list is
frozen for that RFQ version — inviting an additional supplier after Sending requires a Revision.

Inviting the same Supplier twice on one RFQ is rejected (duplicate).

## RFQ Status Lifecycle

```
Draft -> Sent -> Closed
              -> Expired
Draft -> Cancelled
Sent  -> Cancelled
```

- **Draft**: being assembled — lines derived, suppliers being invited, Expiration Date/Remark editable.
- **Sent**: Purchase Officer has dispatched the invitation (triggers one Notification per invited Supplier
  contact, and one Notification per invited Supplier record — see Notification integration). Immutable
  except for Cancel and the terminal transitions below.
- **Closed**: Purchase Officer manually marks the RFQ closed (e.g. supplier responses have been collected
  out-of-band, or a decision has been made to stop soliciting further). Terminal.
- **Expired**: system-observed terminal state once Expiration Date has passed while still Sent. RFQ does
  not auto-transition on a background timer in this pass (no Scheduler-driven expiry job is wired for RFQ,
  matching Purchase Request's own accepted "no approver notification on Submit" scope gap) — Expired is
  computed and enforced at the point any command is attempted against a Sent RFQ whose Expiration Date has
  passed (the command is rejected and the aggregate transitions to Expired as a side effect of that
  attempt), and is exposed as a computed status on read/list so the UI can show it without waiting for a
  mutating command. This is a documented, deliberate simplification — a real background expiry sweep is a
  natural Scheduler-module follow-up, not built this pass.
- **Cancelled**: terminal, available from Draft or Sent. Not available once Closed or Expired.

No RFQ transitions to a "Converted" status in this pass — that will belong to whatever aggregate eventually
records "a Supplier Quotation was created from this RFQ," out of scope here (mirrors Purchase Request's own
reasoning for omitting Converted).

## Revision

An RFQ that has already been Sent cannot be edited in place (lines are derived-once, suppliers are frozen).
If the sourcing needs to change — a different set of Purchase Requests, additional/different lines, or
additional suppliers — the Purchase Officer creates a **Revision**: a new RFQ aggregate, sharing the same
`Code` root but with a suffix (e.g. `RFQ-000123-R1`, `-R2`, ...), linked back to the prior version via
`PreviousRfqId`, and starting again in Draft. The prior version is automatically moved to Cancelled the
moment its Revision is created (a superseded RFQ should not remain independently actionable — "Closed" is
reserved for a deliberate, non-superseded stop). This mirrors the platform's existing `RuleDefinition`
`CreateNewVersion` precedent (Customer Pricing/Promotion/Commission Plan) — copy-forward-and-supersede,
never in-place mutation of a Sent document.

A Revision may only be created from a Sent, Closed, Expired, or Cancelled RFQ (i.e. anything past Draft) —
revising a Draft makes no sense; the Purchase Officer simply keeps editing the Draft itself. A Revision
starts with the previous version's lines and invited-supplier list pre-populated (editable from there, since
it starts in Draft), giving the Purchase Officer a starting point rather than a blank document.

## RFQ History

Every status transition and every Revision link is captured via one domain event per transition (matching
Purchase Request's "one DomainEvent per transition" convention) and surfaced as an ordered read-model
(Created, supplier invited/removed, Sent, Closed, Expired, Cancelled, Revised) — no separate audit aggregate
is introduced; this reuses the platform's existing generic Audit module (`IAuditableCommand`) exactly as
Purchase Request does, plus the Revision chain itself (`PreviousRfqId`) which any client can walk to
reconstruct the full version history of one logical RFQ.

## Cancellation

Cancel is available from Draft or Sent, not from Closed or Expired (a terminal RFQ that already ran its
course is not "cancelled," it is done). Cancelling a Sent RFQ does not retract or invalidate any real-world
communication already sent to suppliers — this system does not model outbound email/EDI delivery — it only
records that the RFQ process itself has stopped. A reason is not required for Cancel (unlike Purchase
Request's Reject, which does require one) because Cancel here is the Purchase Officer's own unilateral
decision, not a rejection of someone else's request.

---

# Constraints

No price field anywhere on `Rfq`/`RfqLine` — pricing exists only starting at Supplier Quotation
(out of scope).

No Supplier response/quotation is modeled here — an RFQ's "did the supplier reply" question belongs to
Supplier Quotation.

No automatic Purchase-Request-status change when it is sourced into an RFQ — Purchase Request stays
Approved regardless of how many RFQs reference it.

No background/scheduled Expired sweep in this pass — Expired is computed lazily (see "RFQ Status
Lifecycle" above), a documented limitation.

Supplier existence is validated at invitation time only (HTTP call to MasterData.Supplier's public API,
mirroring Purchase Request's `IProductValidationService`/`IWarehouseValidationService` pattern) — no
ongoing revalidation if the Supplier is later deactivated.

---

# Dependencies

Purchase Request (`PurchaseRequest` aggregate, `Status = Approved`) — completed 2026-07-14.

Supplier (MasterData.Supplier) — existing.

Product (MasterData.Product) — existing, reused indirectly via the source Purchase Request lines.

Document Number generation — **not a separate module dependency**; generated in-module (see "RFQ Numbering"
above, corrected during Architecture pass since no Document Number module actually exists yet).

Attachment Foundation (`Purchase.Rfq` EntityType) — completed 2026-07-14, already proven against this exact
EntityType string in Attachment's own test suite ahead of this feature.

Notification module — existing.

Workflow module — **not used for status transitions** (see Workflow section below); still required
indirectly in that RFQ's Application layer follows the same layering convention as Purchase Request even
though this feature doesn't call it.

Audit (`IAuditableCommand`) — existing.

---

# Workflow

RFQ status transitions (Send/Close/Cancel/Revise) are **direct, permission-gated commands, not Workflow-module
approval integration** — same category of decision Commission's README documents for its own
Approve/Reject/Settle/Void. Rationale: sending/closing/cancelling/revising an RFQ is the Purchase Officer's
own unilateral procurement action, not a multi-party approval chain (contrast with Purchase Request's own
Submit, which does route through Workflow because a Purchase Request requires someone else's approval before
it becomes Approved). RFQ consumes already-Approved Purchase Requests; it does not introduce a second
approval gate of its own in this pass.

---

# Permission Matrix

| Action | Permission |
| --- | --- |
| Create | `Purchase.Rfq.Create` |
| Read / Search | `Purchase.Rfq.Read` |
| Invite / Remove Supplier (Draft only) | `Purchase.Rfq.Invite` |
| Send | `Purchase.Rfq.Send` |
| Close | `Purchase.Rfq.Close` |
| Cancel | `Purchase.Rfq.Cancel` |
| Revise | `Purchase.Rfq.Revise` |

No generic `Update` permission — matches Purchase Request's own "per-action granularity, not a generic
CRUD-style Update" convention.

---

# Required Data

`Rfq`: Id, TenantId, CompanyId, Code, PreviousRfqId (nullable), ExpirationDate, Remark, Status,
CreatedAt/By, UpdatedAt/By, DeletedAt/By, RowVersion (CLAUDE.md Database Rules — every table).

`RfqLine` (owned): Id, RfqId, ProductId, Description, Quantity, WarehouseId.

`RfqSourceRequest` (owned, one row per contributing Purchase Request): Id, RfqId, PurchaseRequestId.

`RfqSupplierInvitation` (owned): Id, RfqId, SupplierId, InvitedAt.

---

# API Candidates

`POST /api/v1/purchase/rfqs` (create from Purchase Request Ids)

`POST /api/v1/purchase/rfqs/{id}/suppliers` (invite)

`DELETE /api/v1/purchase/rfqs/{id}/suppliers/{supplierId}` (remove, Draft only)

`POST /api/v1/purchase/rfqs/{id}/send`

`POST /api/v1/purchase/rfqs/{id}/close`

`POST /api/v1/purchase/rfqs/{id}/cancel`

`POST /api/v1/purchase/rfqs/{id}/revise` (returns the new Revision's Id)

`GET /api/v1/purchase/rfqs/{id}`

`GET /api/v1/purchase/rfqs` (search/list — pagination/filter/sort, per api-standard.md)

---

# Database Candidates

`purchase` schema (existing), new tables: `Rfq`, `RfqLine`, `RfqSourceRequest`, `RfqSupplierInvitation`.

Unique index on `(CompanyId, Code)`. Indexes on `TenantId`, `Status`, `ExpirationDate`, `PreviousRfqId`.

---

# Acceptance Criteria

A Purchase Officer can create an RFQ from one or more Approved Purchase Requests belonging to the same
Company; the RFQ's lines are the union of the source requests' (ProductId, WarehouseId) pairs with summed
quantities.

Creating an RFQ from a Purchase Request that is not Approved is rejected.

A Purchase Officer can invite one or more Suppliers to a Draft RFQ, and remove an invited Supplier while
still Draft; duplicate invitations are rejected.

Sending an RFQ with zero invited Suppliers is rejected.

Sending a Draft RFQ with at least one Supplier transitions it to Sent and notifies each invited Supplier
record.

A Sent RFQ whose Expiration Date has passed is treated as Expired on the next command/read against it, and
no further Send/Close/Cancel/Invite mutation succeeds against it except through a Revision.

A Purchase Officer can Close a Sent RFQ, or Cancel a Draft or Sent RFQ.

A Purchase Officer can Revise a Sent, Closed, Expired, or Cancelled RFQ; the prior version is automatically
Cancelled, the new version starts Draft pre-populated with the prior version's lines/suppliers, and is
linked via `PreviousRfqId`; revising a Draft RFQ is rejected.

Every RFQ transition is independently visible in RFQ History (ordered by time) and via the Revision chain.

Every endpoint enforces its documented permission policy (verified by reflection-based permission tests,
mirroring `PurchaseRequestPermissionTests`' own style).

RFQ documents (specifications, drawings, supplier-facing supporting files) can be uploaded/downloaded via
Attachment Foundation using `EntityType = "Purchase.Rfq"`.

---

# Edge Cases

RFQ created from multiple Purchase Requests that both reference the same (ProductId, WarehouseId) ->
quantities are summed into one RfqLine, not two.

RFQ created from Purchase Requests spanning more than one Company -> rejected (Company-isolation violation).

Attempting to invite a Supplier that does not exist (bad Id) -> rejected with a validation error, mirroring
Purchase Request's `IProductValidationService` failure shape.

Attempting to remove a Supplier from an RFQ that is no longer Draft -> rejected.

Attempting to Send an RFQ that is already Sent, Closed, Expired, or Cancelled -> rejected
(invalid-transition).

Attempting to Cancel a Closed or Expired RFQ -> rejected.

Attempting to Revise a Draft RFQ -> rejected.

Reading/listing an Expired-by-date-but-still-"Sent"-in-the-database RFQ -> the read model reports it as
Expired (computed), even before any mutating command has physically flipped the stored Status column —
documented in "RFQ Status Lifecycle" above; the stored Status is corrected to Expired the next time any
command targets that aggregate.

Two Revisions attempted concurrently against the same source RFQ -> the second fails via the shared
`RowVersion` optimistic-concurrency check (CLAUDE.md Database Rules), not a bespoke RFQ-specific lock.

---

# Unit Test

`Rfq` lifecycle guard clauses: Create (requires >=1 derived line), Invite/RemoveSupplier (Draft-only,
duplicate rejection), Send (requires >=1 supplier, Draft-only), Close (Sent-only), Cancel (Draft/Sent-only),
Revise (not-Draft-only, correct new Code suffix, correct PreviousRfqId linkage, prior version auto-Cancelled),
lazy-Expired transition on a Sent RFQ past its ExpirationDate.

Line-derivation algorithm: union-by-(ProductId, WarehouseId) with summed Quantity across multiple source
Purchase Requests, including the same-pair-across-requests summation case.

---

# Integration Test

`Rfq` repository round-trip (owned `RfqLine`/`RfqSourceRequest`/`RfqSupplierInvitation` collections,
RowVersion concurrency conflict).

End-to-end: Create (from 2 Approved Purchase Requests) -> Invite 2 Suppliers -> Send -> Notification raised
per invited Supplier -> Close.

End-to-end: Send -> (simulate Expiration Date passed) -> next command rejected and Status observed as
Expired.

End-to-end: Send -> Revise -> prior RFQ is Cancelled, new RFQ is Draft with pre-populated lines/suppliers
and correct `PreviousRfqId`.

Permission-policy reflection tests for the RFQ controller (mirroring `PurchaseRequestPermissionTests`).

`Purchase.Rfq` Attachment `[Theory]` case (already proven in Attachment's own suite ahead of this feature;
this pass only needs to confirm the real controller round-trip against a real `Rfq` id, not add new
Attachment-side cases).

---

# AI Generation

Claude Code must generate

Aggregate (`Rfq`, owned `RfqLine`/`RfqSourceRequest`/`RfqSupplierInvitation`)

DTOs

CQRS Commands/Queries

Repositories

EF Configuration

Migration

REST API

Swagger

Validation

Permission

Audit

Unit Tests

Integration Tests

Frontend Pages (List/Create/Detail, embedding `AttachmentPanel.vue`)

No additional business rule may be invented beyond what is written above.

---

# Architecture Notes

(Solution Architect pass, 2026-07-14 — grounded in `PurchaseRequest.cs`/`PurchaseRequestRepository.cs`/
`PurchaseRequestConfiguration.cs`, `docs/standards/module-boundary-standard.md`,
`docs/standards/database-standard.md`.)

## Project placement

RFQ is a sibling aggregate inside the existing `ERP.Modules.Purchase.*` projects (Domain/Application/
Infrastructure/Api), under a new `Rfqs` folder in each, mirroring `PurchaseRequests`' own folder shape
exactly. No new project, no new module.

## Aggregate shape

`Rfq` (`CompanyOwnedAggregateRoot<Guid>`, `purchase` schema, table `Rfq`):

| Property | Type | Notes |
| --- | --- | --- |
| `Code` | `string` (max 50) | generated by `IRfqNumberGenerator`, unique per `(CompanyId, Code)` |
| `PreviousRfqId` | `Guid?` | set only on a Revision's new aggregate |
| `ExpirationDate` | `DateOnly` | must be in the future at Create |
| `Remark` | `string?` (max 1000) | |
| `Status` | `RfqStatus` enum | `Draft=0, Sent=1, Closed=2, Expired=3, Cancelled=4` — int-stored per database-standard.md |
| `Lines` | `IReadOnlyCollection<RfqLine>` | owned collection, populated only at Create/Revision-copy |
| `SourceRequests` | `IReadOnlyCollection<RfqSourceRequest>` | owned collection, one row per contributing Purchase Request |
| `Suppliers` | `IReadOnlyCollection<RfqSupplierInvitation>` | owned collection |

`RfqLine` (owned `Entity<Guid>`): `RfqId`, `ProductId`, `Description`, `Quantity` (`decimal(18,6)` per
database-standard.md's Quantity precision — note this is stricter than `PurchaseRequestLine`'s existing
`decimal(18,4)`; RFQ's own configuration uses the standard's documented Quantity type rather than copying
Purchase Request's pre-existing value verbatim), `WarehouseId`.

`RfqSourceRequest` (owned `Entity<Guid>`): `RfqId`, `PurchaseRequestId`. Pure link record, no FK constraint
across schemas (module-boundary-standard.md — Purchase owns `PurchaseRequest` itself, so this is an
in-schema reference, not cross-module; it is still stored as a plain `Guid`, no navigation property, since
`PurchaseRequest` is a different aggregate root and aggregates never reference each other directly, per the
Aggregate Rules).

`RfqSupplierInvitation` (owned `Entity<Guid>`): `RfqId`, `SupplierId`, `InvitedAt` (`DateTimeOffset`).
`SupplierId` is a plain `Guid`, validated at invitation time via a new `ISupplierValidationService` HTTP
port (mirroring `IProductValidationService`/`IWarehouseValidationService` exactly) — never a cross-schema
FK, per module-boundary-standard.md's "Purchase may Read Supplier" / "no cross-module foreign keys" rules.

Class shape mirrors `PurchaseRequest.cs` exactly: private parameterless ctor (EF), private full ctor, public
static `Create(...)` factory raising `RfqCreated`, one public method per transition
(`InviteSupplier`/`RemoveSupplier`/`Send`/`Close`/`Cancel`/`CreateRevision`), each raising exactly one domain
event, `EnsureEditable`-style private guards.

## Document Number — corrected decision

See the "RFQ Numbering" section above (corrected during this pass): no Document Number module exists, so
none is invented. `IRfqNumberGenerator.NextAsync(companyId)` lives in
`ERP.Modules.Purchase.Application.Common.Ports` (matching where `IProductValidationService` etc. already
live), implemented in Infrastructure by `RfqNumberGenerator` against a new `RfqNumberSequence` table
(`CompanyId` PK, `LastNumber int`) using a single atomic
`UPDATE ... SET LastNumber = LastNumber + 1 OUTPUT INSERTED.LastNumber` (SQL Server) / equivalent
transaction-scoped read-increment-write for SQLite test provider, to avoid a duplicate-code race under
concurrent Create calls — the same class of concern `PurchaseRequestRepository.CodeExistsAsync` does *not*
fully solve today (it is a check, not a reservation) but RFQ needs stronger due to guaranteed contiguous
numbering, so the sequence table approach is preferred over unique-index-and-retry.

## Revision copy-forward — decision

**Recommended: Application-layer orchestration**, not a Domain-level "copy constructor" factory. The
`ReviseRfqCommandHandler` loads the previous `Rfq` (via `IRfqRepository.GetByIdAsync`), calls the existing
domain method `previous.CreateRevision(actorId)` which (a) validates the not-Draft guard, (b) transitions
`previous` to `Cancelled` and raises `RfqCancelled`/`RfqRevisionCreated`, and (c) returns the *data* needed
(previous Code root, previous Lines, previous SourceRequests, previous Suppliers) as a plain result — not a
new aggregate instance. The handler then calls the ordinary `Rfq.Create(...)` factory for the new aggregate
and replays the previous lines/suppliers/source-requests through the *same* public
`AddLine`/`InviteSupplier`/`AddSourceRequest` methods Create-time population already uses, setting
`PreviousRfqId` via one additional internal setter invoked only from this handler path. Rationale: this
matches `PurchaseRequestWorkflowOutcomeHandler`'s existing precedent of "Application layer orchestrates
multi-step aggregate transitions, Domain only exposes single-purpose methods" and avoids a second,
parallel construction path inside the aggregate itself (a "Create-from-previous" factory) that would have
to duplicate every guard clause `AddLine`/`InviteSupplier` already enforce.

## CQRS Command/Query list

Commands:

- `CreateRfqCommand` — validates source Purchase Requests (Approved, same Company), derives lines, generates
  Code, creates Draft `Rfq`.
- `InviteRfqSupplierCommand` — validates Supplier exists, Draft-only, duplicate check.
- `RemoveRfqSupplierCommand` — Draft-only.
- `SendRfqCommand` — requires >=1 supplier, transitions Sent, raises per-supplier notification.
- `CloseRfqCommand` — Sent-only.
- `CancelRfqCommand` — Draft/Sent-only.
- `ReviseRfqCommand` — not-Draft-only; orchestration described above.

Queries:

- `GetRfqByIdQuery` — single Rfq with lines/sources/suppliers, lazy-Expired projection applied at read time.
- `SearchRfqsQuery` — paginated/filterable/sortable list (Status, Code, ExpirationDate range, SupplierId),
  per api-standard.md; lazy-Expired projection applied per row.

## Lazy-Expired projection

Rather than a background sweep (explicitly deferred — see BA section), both the command pipeline and the two
queries above compute `EffectiveStatus` = `Expired` when `Status == Sent && ExpirationDate < today`, without
requiring a prior write. Any command handler that loads a Sent-and-past-expiration `Rfq` first calls
`rfq.ApplyExpirationIfDue(today)` (a new guarded transition, same shape as the others, raises `RfqExpired`
once) before evaluating its own guard clause — so the stored `Status` self-heals to `Expired` the moment any
mutation is attempted, exactly as the BA spec's edge case documents.

## Module boundary confirmation

- Purchase -> MasterData.Supplier: HTTP only, via new `ISupplierValidationService`/`HttpSupplierValidationService`
  (Infrastructure), mirroring `HttpProductValidationService`. No Supplier DbContext/assembly reference.
- Purchase -> MasterData.Product / Warehouse: already-existing `IProductValidationService`/
  `IWarehouseValidationService` reused unchanged (RFQ lines reuse the same product/warehouse ids already
  validated when their source Purchase Request lines were created; RFQ itself does not re-validate them a
  second time against Product/Warehouse, only against the source Purchase Request's own Approved status and
  Company match — avoids redundant HTTP calls for data already validated once).
- Purchase -> Purchase Request: same-module, same-schema plain `Guid` read via `IPurchaseRequestRepository`
  (already exists) — not cross-module, no boundary concern.
- Purchase -> Attachment: HTTP/public API only, `EntityType = "Purchase.Rfq"` (already reserved), exactly as
  Purchase Request already does for `"Purchase.PurchaseRequest"`. No Attachment DbContext reference.
- Purchase -> Document Number: **none** — corrected out (see above).
- No cross-aggregate transaction: Create/Send/etc. is a single `Rfq` aggregate save; Notification/Attachment
  are reached only through their own public APIs/events, never inline DB writes from Purchase's own
  `SaveChangesAsync`.

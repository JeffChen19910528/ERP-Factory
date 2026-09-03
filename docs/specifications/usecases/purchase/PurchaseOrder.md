# Use Case Specification

Version: 1.0

Module: Purchase

UseCase: Purchase Order

Priority: High

Type: Transactional Document (Commitment)

Aggregate Roots:

PurchaseOrder

---

# Business Goal

Let a Buyer commit the company to purchasing specific products from a specific Supplier, at a specific price
and set of commercial terms, via a Purchase Order — the first document in the Purchase module that represents
a binding external commitment rather than an internal request or a recorded offer. A Purchase Order is
created in one of two ways: **generated from an Accepted Supplier Quotation** (the common commercial path,
carrying forward the Supplier, currency, and pricing that were already negotiated and recorded), or a
**Manual Purchase Order** (an ad-hoc purchase not sourced through the Purchase Request → RFQ → Supplier
Quotation pipeline — urgent, low-value, or single-source spend where running the full upstream process would
be disproportionate). Either way, the Purchase Order requires workflow-driven Approval before it is an
authorized order a Supplier can be told to fulfill against — creating and even Submitting a Purchase Order
never itself commits the company; only a final Approved outcome does.

A Supplier Quotation may be **partially converted**: a Buyer can raise a Purchase Order covering only some of
its lines, or less than a line's full quoted quantity, leaving the remainder available for one or more further
Purchase Orders later (e.g. ordering in tranches to match cash flow, or splitting a large quotation across two
delivery batches). Each Purchase Order line also carries the data a future Goods Receipt feature (out of scope
here, pending Phase 4's own recorded Inventory Stock Ledger prerequisite) will need to post partial physical
deliveries against it — this feature stops at authorizing and tracking the order itself, never at receiving
goods or posting stock.

---

# Actors

Buyer (creates a Purchase Order — from an Accepted Supplier Quotation or manually — submits it for approval,
revises it, cancels it; the header's own `Buyer` field records who is accountable for the order, which may
differ from the technical `CreatedBy` audit column when one Purchase Officer creates an order on another
Buyer's behalf)

Purchase Officer (same permission grants as Buyer unless Role/Permission configuration narrows them —
Purchase Order defines no manager-only action of its own, mirroring Supplier Quotation's own precedent)

Purchase Manager (approval participant only, mediated entirely by the Workflow module — no direct
Approve/Reject permission exists on Purchase Order itself)

Supplier (external; the real-world recipient of the order once Approved — has no direct system access this
phase, same as every upstream Purchase document)

System (raises domain events consumed by Notification; applies the Workflow module's own outcome; lazily
computes remaining outstanding quantity at read/validation time)

API Integration

---

# Preconditions

User authenticated.

User belongs to Company.

User has the relevant `Purchase.PurchaseOrder.*` permission.

**When sourced from a Supplier Quotation**: the referenced `SupplierQuotation` exists, belongs to the same
Company, and its `Status` is `Accepted` (a Draft, Submitted, Rejected, Expired, or Cancelled quotation cannot
be converted — only a quotation the business has actually decided to accept represents a real, actionable
offer).

**When created manually**: the referenced Supplier exists and is Active — there is no upstream document to
inherit correctness from, so Supplier/Product/Warehouse/Currency/Tax are all validated directly, exactly like
Purchase Request's and RFQ's own direct-entry validation pattern.

---

# Input (Create From Supplier Quotation)

Company

SupplierQuotationId (must reference an Accepted quotation in the same Company)

BuyerId / BuyerName (captured at Create, same shape as `PurchaseRequest.RequestedBy`/`RequestedByName`)

ExpectedDeliveryDate (a calendar date — new to Purchase Order; the source quotation only ever carried a
relative `DeliveryLeadTimeDays`, not a fixed date, so the Buyer must supply one; a UI may suggest
`OrderDate + DeliveryLeadTimeDays` as a default, but that is a presentation convenience, not a domain rule)

Incoterms, PaymentTerms (both default-copied from the source quotation but remain independently editable
inputs at Create — a Buyer may negotiate slightly different logistics/payment terms at ordering time without
needing an entirely new Supplier Quotation; unlike Currency/ExchangeRate below, these are not required to
match the quotation exactly)

Remark (optional)

Lines: one or more (SourceSupplierQuotationLineId, OrderQuantity) pairs — every `SourceSupplierQuotationLineId`
must belong to the referenced quotation, and `OrderQuantity` must not exceed that line's own remaining
**outstanding quantity** (see "Partial Order and Outstanding Quantity" below); UnitPrice, DiscountPercentage,
TaxProfileId, and ProductId/WarehouseId are all carried forward unchanged from the source line, never
re-entered or re-negotiated at this step (the price was already fixed when the quotation was Accepted).

`SupplierId`, `CurrencyId`, and `ExchangeRate` are **not** independent inputs on this path — they are copied
unchanged from the source quotation and frozen on the new Purchase Order, since the whole point of sourcing
from a Supplier Quotation is ordering exactly what was already quoted, by exactly the Supplier who quoted it,
in the currency it was quoted in.

---

# Input (Manual Purchase Order)

Company

SupplierId (validated `Exists`, `Active`)

BuyerId / BuyerName

CurrencyId, ExchangeRate (validated once, frozen on the aggregate — same "frozen at entry" convention as
every prior Purchase document)

ExpectedDeliveryDate

Incoterms, PaymentTerms (free-form strings — no owning master-data module exists yet, the same accepted
category of gap as Purchase Request's own `CostCenter`/`BudgetReference`)

Remark (optional)

Lines: one or more (ProductId, WarehouseId, Quantity, UnitPrice, DiscountPercentage, TaxProfileId) tuples,
hand-entered by the Buyer — there is no source document to derive or validate lines against, mirroring
Supplier Quotation's own hand-entered line shape, one level further removed from any upstream document.

---

# Business Rules

## Numbering

`Code` is generated in-module (`IPurchaseOrderNumberGenerator`, backed by a company-scoped
`PurchaseOrderNumberSequence` table), exactly the same corrected pattern RFQ and Supplier Quotation already
established — no Document Number module exists (see RFQ.md's own "RFQ Numbering" correction; not
re-litigated per feature). Format: `PO-{CompanySequence:D6}`.

## Two Creation Paths, One Aggregate

`CreatePurchaseOrderFromSupplierQuotationCommand` and `CreateManualPurchaseOrderCommand` both produce the
same `PurchaseOrder` aggregate type. `SourceSupplierQuotationId` (nullable) is the sole field distinguishing
provenance — non-null for a from-quotation order, null for a manual one — kept for audit, reporting, and the
outstanding-quantity computation below. Nothing about a Purchase Order's own subsequent lifecycle (Submit,
Approve, Revise, Cancel) differs by provenance.

## From-Quotation Validation

The referenced `SupplierQuotation` must exist, belong to the same Company, and have `Status == Accepted` —
rejected otherwise with a specific error (`PURCHASE_ORDER_SOURCE_QUOTATION_NOT_ACCEPTED`), distinct from "not
found," so a Buyer understands *why* conversion was refused. Every line's `SourceSupplierQuotationLineId`
must belong to that same quotation (`PURCHASE_ORDER_LINE_NOT_ON_SOURCE_QUOTATION` otherwise) — mirroring
Supplier Quotation's own "product must be on the referenced RFQ" rule one level further up the document
chain. `SupplierId`/`CurrencyId`/`ExchangeRate` are copied from the quotation at conversion time and frozen —
never re-synced later, even if the source quotation is subsequently revised (a Supplier Quotation Revision
creates an entirely new aggregate via its own supersede-and-replace mechanism; the Purchase Order's own
record stays historically accurate to what was actually ordered against, not to whatever the quotation
becomes afterward).

## Partial Order and Outstanding Quantity

A Supplier Quotation line's **outstanding quantity** = its own quoted `Quantity` minus the sum of
`OrderQuantity` across every **non-Cancelled** Purchase Order line whose `SourceSupplierQuotationLineId`
references it. This is computed at read/validation time via a dedicated read-store query
(`IPurchaseOrderSearchReadStore.GetOutstandingQuantityAsync`), **never stored or synced back onto the
`SupplierQuotation` aggregate itself** — Purchase Order must not reach into Supplier Quotation's own
transaction to maintain a running total (one-aggregate-one-transaction, per `module-boundary-standard.md`'s
Aggregate Rule; cross-aggregate facts are read, never written, across an aggregate boundary).

More than one Purchase Order may legitimately reference the same Supplier Quotation over time, as long as
outstanding quantity remains on at least one of its lines — this is the intended, expected shape of "Partial
Order," not an exception. An attempt to order more than a line's current outstanding quantity is rejected
(`PURCHASE_ORDER_QUANTITY_EXCEEDS_OUTSTANDING`). A **Cancelled** Purchase Order's lines are excluded from the
outstanding-quantity sum entirely (the same "Cancelled excluded" convention Supplier Quotation's own
Comparison already applies) — cancelling a Purchase Order releases whatever quantity it had claimed back to
the quotation's own outstanding pool.

Independently, each `PurchaseOrderLine` carries `ReceivedQuantity` (`decimal(18,6)`, defaults `0`) and exposes
a computed `OutstandingQuantity = Quantity - ReceivedQuantity` — the field a future Goods Receipt feature will
mutate to post partial physical deliveries against this order. No command in this feature ever changes
`ReceivedQuantity` away from `0`; it is a forward-looking, documented reservation, the same category of
decision as Attachment Foundation's own `EntityType` string being reserved for a consumer built ahead of the
consumer itself.

A Manual Purchase Order has no source quotation line to bound against, so no outstanding-quantity ceiling
applies to it — there is nothing to be "outstanding" against.

## Lines

At least one line is required at Create, on either path. Duplicate `ProductId` within one Purchase Order is
rejected (mirrors every sibling document's own duplicate-product guard). `Quantity`/`OrderQuantity` must be
greater than zero; `UnitPrice` cannot be negative; `DiscountPercentage` must be between 0 and 100 inclusive;
`WarehouseId` must reference an existing, Active warehouse (the delivery destination). Line pricing follows
the platform's fixed order (Price → Discount → Tax → Total), identical to `SupplierQuotationLine`:
`LineTotal = Quantity * UnitPrice * (1 - DiscountPercentage/100)`; tax is resolved separately at read time via
`TaxProfileId` (frozen reference, not a frozen amount — looked up as-of the relevant date via
`ITaxProfileService.GetRateAsOfAsync`), never baked into `LineTotal`.

## Currency and Tax

`CurrencyId`/`ExchangeRate` are validated once (`Exists`, `IsActive`) — at Create for a Manual order, or
copied already-validated from the source quotation for a from-quotation order — and frozen on the aggregate,
never revalidated or recomputed afterward, identical to every prior Purchase document's own convention.
`TaxProfileId` per line is validated the same way (`Exists`, `IsActive`) when provided; a line may omit it
(some products/jurisdictions are tax-exempt), mirroring `SupplierQuotationLine.TaxProfileId`'s own
nullability.

## Status Lifecycle

```
Draft -> Submitted -> Approved
                    -> Rejected
Draft/Submitted/Approved -> Cancelled
```

- **Draft**: being assembled — header/lines editable, on either creation path.
- **Submitted**: the Buyer has finished assembling the order and starts an internal review. Mirrors
  `SupplierQuotation.Submit()`/`PurchaseRequest.Submit()` exactly: starts a Workflow approval instance
  (`IWorkflowService.StartApprovalAsync("PurchaseOrderApproval", "Purchase.PurchaseOrder", ...)`, configuration
  key `Workflow:Definitions:PurchaseOrderApproval`), stores the returned `WorkflowInstanceId`. Immutable from
  here except for Cancel and the terminal transitions below.
- **Approved**/**Rejected**: applied exclusively by `PurchaseOrderWorkflowOutcomeHandler` reacting to the
  Workflow module's `ApprovalOutcomeAnnounced` notification — there is no direct Approve/Reject API endpoint,
  identical to every prior Purchase document's own precedent. A non-final intermediate approval-level
  notification is ignored, exactly like every prior precedent.
- **Cancelled**: available from Draft, Submitted, or Approved — a Buyer may still need to call off an order
  even after it is Approved (the Supplier could withdraw capacity, the business need could disappear) as long
  as nothing has been received against it yet (every line's `ReceivedQuantity == 0`; since no command in this
  pass ever changes `ReceivedQuantity` away from `0`, this guard is always satisfied today — stated for
  forward consistency with the future Goods Receipt feature, which will need to block Cancel once a delivery
  has been recorded). Once any receipt exists, cancelling a partially-delivered commitment is a Purchase
  Return concern (a separate, future aggregate), not this feature's own Cancel.

`PartiallyReceived` and `Closed` — states a Goods Receipt feature will eventually need — are **deliberately
not introduced this pass**. Inventing enum values that no command in this feature ever transitions into would
violate "no stub"/"no placeholder" (`FUNCTIONS.md`'s own Definition Of Function Completion); Goods Receipt's
own future Business Analysis pass will extend `PurchaseOrderStatus` when it is actually built, informed by
whatever receiving mechanism that pass designs.

## Approval

Always workflow-driven, matching the hard constraint given for this feature: `Submit` starts a real
`WorkflowInstance`; `Approve()`/`Reject()` are **never** direct API commands, applied only by
`PurchaseOrderWorkflowOutcomeHandler`, matching `SupplierQuotationWorkflowOutcomeHandler`'s/
`PurchaseRequestWorkflowOutcomeHandler`'s exact shape (including ignoring non-final intermediate approval
levels). Approving a Purchase Order is the point at which the company is actually committed to the Supplier —
the single most consequential transition in the Purchase module's transactional core so far, and the reason
it is never a direct, unreviewed API call.

## Revision

Mirrors Supplier Quotation's own Revision mechanism (itself mirroring RFQ's): a Purchase Order that is
Submitted, Approved, or Rejected can be revised when terms need to change (e.g. a price correction, a delivery
date slip, a Supplier renegotiation) — **not** Draft (the Buyer simply keeps editing the Draft directly) and
**not** Cancelled (a cancelled commitment was called off entirely; reviving it goes through a brand-new
Create — either path — not a Revision, since Cancel here represents "this order should not exist," a
different decision than "this order's terms need updating"). Revising creates a **new** `PurchaseOrder`
aggregate sharing the same `Code` root with a `-R{n}` suffix (the same shared `RevisionCodeGenerator` already
extracted for RFQ/Supplier Quotation, not a third duplicate implementation), linked via
`PreviousPurchaseOrderId`, starting Draft, pre-populated with the previous version's header and lines
(`SourceSupplierQuotationId`/each line's `SourceSupplierQuotationLineId` carried forward unchanged — critical
for the outstanding-quantity computation above, since the previous version's own lines stop counting the
instant it becomes Cancelled). The previous version is automatically moved to Cancelled the instant its
Revision is created (Application-layer orchestration — loads the previous aggregate, marks it superseded,
replays its data through the ordinary `Create` factory on the new one, identical in shape to
`ReviseRfqCommandHandler`/`ReviseSupplierQuotationCommandHandler`). Because a Cancelled Purchase Order's lines
are excluded from its source quotation's outstanding-quantity sum, a Revision does not double-count the
quantity the superseded version had claimed — the new version's identical lines re-claim exactly the same
quantity, no more, no less.

---

# Constraints

No automatic Goods Receipt or stock posting from an Approved Purchase Order — out of scope, a future
aggregate pending Phase 4's own recorded minimal Inventory Stock Ledger prerequisite (see `PROGRESS.md`).

No live re-pricing — a Purchase Order (on either creation path) is a frozen snapshot of what was agreed;
correcting it goes through Revision, never an in-place edit of a Submitted/Approved/Rejected document.

`PartiallyReceived`/`Closed` statuses are not introduced this pass — see "Status Lifecycle" above.

Outstanding quantity is a computed, read-time value only — never persisted on or synced back to the
`SupplierQuotation` aggregate (one-aggregate-one-transaction, per `module-boundary-standard.md`).

`ReceivedQuantity` is reserved schema, not yet mutated by any command in this feature — see "Partial Order and
Outstanding Quantity" above.

No supplier-facing acknowledgement channel — the same accepted scope boundary every upstream Purchase document
already documents.

---

# Dependencies

Supplier Quotation (`SupplierQuotation`/`SupplierQuotationLine` aggregates, `Accepted` status, own lines) —
completed 2026-07-15.

Supplier (MasterData.Supplier) — existing; reuses the existing `ISupplierValidationService` established by
RFQ, unchanged.

Product (MasterData.Product), Warehouse (MasterData.Warehouse) — existing; validated directly only on the
Manual creation path (a from-quotation order inherits already-validated Product/Warehouse references from the
source quotation's own lines, not re-validated a second time — same "don't re-validate what an upstream
document already proved" reasoning RFQ applies to Purchase Request's own Product/Warehouse).

Currency (MasterData.Currency), Tax (MasterData.Tax, `TaxProfile`) — existing; reuses the existing
`ICurrencyValidationService`/`ITaxProfileService` established by Supplier Quotation, unchanged.

Attachment Foundation (`Purchase.PurchaseOrder` EntityType) — existing (Phase 3.5), already reserved and
proven in Attachment's own test suite ahead of this feature.

Notification module — existing.

Workflow module — existing; used here exactly as Supplier Quotation/Purchase Request use it.

Audit (`IAuditableCommand`) — existing.

---

# Workflow

Submit starts a real Workflow approval instance (`"PurchaseOrderApproval"`). Approve/Reject are **never**
direct API commands — both are applied only by `PurchaseOrderWorkflowOutcomeHandler` reacting to
`ApprovalOutcomeAnnounced`, matching every prior Purchase document's own precedent exactly.

---

# Permission Matrix

| Action | Permission |
| --- | --- |
| Create (from Supplier Quotation) | `Purchase.PurchaseOrder.Create` |
| Create (Manual) | `Purchase.PurchaseOrder.Create` (same permission — provenance is a command choice, not a policy distinction) |
| Read / Search | `Purchase.PurchaseOrder.Read` |
| Submit | `Purchase.PurchaseOrder.Submit` |
| Cancel | `Purchase.PurchaseOrder.Cancel` |
| Revise | `Purchase.PurchaseOrder.Revise` |
| View outstanding quantity (for a Supplier Quotation's lines) | `Purchase.PurchaseOrder.Read` (a read operation over data the caller can already individually read — no separate permission, same reasoning as Supplier Quotation's own Compare action) |

No `Approve`/`Reject` permission — identical reasoning to every prior Purchase document: that decision is
gated by Workflow's own permission model on its `PATCH /api/v1/core/workflow/{id}/approve|reject` endpoints.

---

# Required Data

`PurchaseOrder`: Id, TenantId, CompanyId, Code, SourceSupplierQuotationId (nullable), SupplierId, BuyerId,
BuyerName, PreviousPurchaseOrderId (nullable), CurrencyId, ExchangeRate, ExpectedDeliveryDate, Incoterms,
PaymentTerms, Remark, Status, WorkflowInstanceId (nullable), CreatedAt/By, UpdatedAt/By, DeletedAt/By,
RowVersion.

`PurchaseOrderLine` (owned): Id, PurchaseOrderId, SourceSupplierQuotationLineId (nullable — null on a Manual
order's lines), ProductId, WarehouseId, Quantity, UnitPrice, DiscountPercentage, TaxProfileId (nullable),
LineTotal, ReceivedQuantity (defaults 0).

---

# API Candidates

`POST /api/v1/purchase/purchase-orders` (create from an Accepted Supplier Quotation)

`POST /api/v1/purchase/purchase-orders/manual` (manual create)

`POST /api/v1/purchase/purchase-orders/{id}/submit`

`POST /api/v1/purchase/purchase-orders/{id}/cancel`

`POST /api/v1/purchase/purchase-orders/{id}/revise`

`GET /api/v1/purchase/purchase-orders/{id}`

`GET /api/v1/purchase/purchase-orders` (search/list, filterable by `supplierId`/`sourceSupplierQuotationId`/
`status`)

`GET /api/v1/purchase/supplier-quotations/{id}/outstanding-lines` (per-line outstanding-quantity view for one
Supplier Quotation, nested under its own route prefix since it is fundamentally a Supplier-Quotation-scoped
view of Purchase Order data, mirroring Supplier Quotation's own RFQ-nested Comparison endpoint)

---

# Database Candidates

`purchase` schema (existing), new tables: `PurchaseOrder`, `PurchaseOrderLine`, `PurchaseOrderNumberSequence`.

Unique index on `(CompanyId, Code)`. Indexes on `TenantId`, `SourceSupplierQuotationId`, `SupplierId`,
`Status`, `ExpectedDeliveryDate`, `PreviousPurchaseOrderId`, `WorkflowInstanceId`. `PurchaseOrderLine` indexed
on `SourceSupplierQuotationLineId` (the outstanding-quantity sum query's own access path).

---

# Acceptance Criteria

A Buyer can create a Purchase Order from an Accepted Supplier Quotation, with one or more lines each
referencing one of that quotation's own lines and ordering no more than its remaining outstanding quantity;
Supplier/Currency/ExchangeRate/pricing are copied from the quotation and frozen.

Creating a Purchase Order from a Supplier Quotation that is not Accepted is rejected with a specific error.

A Buyer can create a Manual Purchase Order directly against a Supplier with hand-entered lines, with no
source Supplier Quotation required.

Raising a second Purchase Order against the same Supplier Quotation line for its remaining outstanding
quantity succeeds (Partial Order); raising one that exceeds the remaining outstanding quantity is rejected.

A Buyer can Submit a Draft Purchase Order (either provenance), starting a Workflow approval instance; the
Workflow module's own final Approved/Rejected outcome transitions it to Approved/Rejected — there is no direct
Approve/Reject endpoint.

A Buyer can Cancel a Draft, Submitted, or Approved Purchase Order, releasing any quantity it had claimed back
to its source quotation's outstanding pool.

A Buyer can Revise a Submitted, Approved, or Rejected Purchase Order (never Draft or Cancelled); revising
supersedes (Cancels) the prior version and creates a new Draft linked via `PreviousPurchaseOrderId`,
pre-populated with the prior version's header/lines, without double-counting outstanding quantity against the
source quotation.

Every endpoint enforces its documented permission policy (verified by reflection-based permission tests,
mirroring `RfqPermissionTests`'/`SupplierQuotationPermissionTests`' own style).

Purchase Order documents (signed order confirmations, Supplier acknowledgements) can be uploaded/downloaded
via Attachment Foundation using `EntityType = "Purchase.PurchaseOrder"`.

---

# Edge Cases

Two Purchase Orders raised against the same Supplier Quotation line, together consuming exactly its full
quoted quantity — the second consumes the last unit of outstanding quantity and succeeds; a third attempt
against the same line (now zero outstanding) is rejected.

A Purchase Order is Cancelled after being Approved but before any Goods Receipt exists — its lines are
immediately excluded from their source quotation's outstanding-quantity sum, freeing that quantity for a
future Purchase Order.

Two Revisions attempted concurrently against the same source Purchase Order — the second fails via the shared
`RowVersion` optimistic-concurrency check, not a bespoke lock.

A Revision is created against an Approved Purchase Order whose lines reference a Supplier Quotation — the
new Draft version carries the same `SourceSupplierQuotationLineId` references forward; because the superseded
version is simultaneously Cancelled, the net effect on the quotation's outstanding quantity is zero, not a
double claim.

Attempting to Revise a Cancelled Purchase Order — rejected; the correct action is a brand-new Create (from
quotation or manual), not a Revision, since Cancel represents "this order should not exist" rather than "this
order's terms need updating."

Attempting to create a Purchase Order whose line references a Supplier Quotation line belonging to a
different quotation than the one named in the request — rejected
(`PURCHASE_ORDER_LINE_NOT_ON_SOURCE_QUOTATION`), distinct from "quotation not Accepted."

A Manual Purchase Order and a from-quotation Purchase Order for the same Supplier coexist independently — a
Manual order never affects any Supplier Quotation's outstanding-quantity accounting, since it has no
`SourceSupplierQuotationId` at all.

---

# Unit Test

`PurchaseOrder` lifecycle guard clauses: Create-from-quotation (requires >=1 line, every
`SourceSupplierQuotationLineId` consistent with the single referenced quotation, no duplicate products,
quantity/price/discount range checks), Create-manual (same range checks, no source-quotation linkage
required), Submit (Draft-only), Cancel (Draft/Submitted/Approved-only, blocked once any line has
`ReceivedQuantity > 0`), Revise (Submitted/Approved/Rejected-only, correct new Code suffix, correct
`PreviousPurchaseOrderId` linkage, prior version auto-Cancelled).

Outstanding-quantity computation: sums correctly across multiple non-Cancelled Purchase Orders referencing
the same quotation line, excludes Cancelled orders' lines, rejects an `OrderQuantity` exceeding the remaining
outstanding amount.

---

# Integration Test

`PurchaseOrder` repository round-trip (owned `PurchaseOrderLine` collection, RowVersion concurrency conflict).

End-to-end: Create from an Accepted Supplier Quotation -> Submit -> Workflow announces a final Approved
outcome -> Notification raised.

End-to-end: Manual Create -> Submit -> Workflow announces a final Rejected outcome -> Notification raised, no
Purchase Order created against any quotation.

End-to-end: Create a first Purchase Order for part of a Supplier Quotation line's quantity -> Create a second
Purchase Order for the remaining outstanding quantity -> succeeds; a third attempt against the now-zero
remainder is rejected.

End-to-end: Submit -> Revise -> prior Purchase Order Cancelled, new Purchase Order Draft with pre-populated
lines/header and correct `PreviousPurchaseOrderId`, source quotation's outstanding quantity unaffected net.

Permission-policy reflection tests for the Purchase Order controller (mirroring `RfqPermissionTests`/
`SupplierQuotationPermissionTests`).

Cross-company isolation regression tests (applying the lesson from RFQ's own security-review finding, and
Supplier Quotation's own proactive fix, on every load-by-id path from the start).

---

# AI Generation

Claude Code must generate

Aggregate (`PurchaseOrder`, owned `PurchaseOrderLine`)

DTOs

CQRS Commands/Queries (including the outstanding-quantity read query)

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

Frontend Pages (List/Create-from-Quotation/Create-Manual/Detail, embedding `AttachmentPanel.vue`)

No additional business rule may be invented beyond what is written above.

---

# Architecture Notes

(Solution Architect pass, 2026-07-15 — grounded in `SupplierQuotation.cs`/`CreateSupplierQuotationCommand.cs`/
`ReviseSupplierQuotationCommand.cs`/`SupplierQuotationConfiguration.cs`/`SupplierQuotationRepository.cs`/
`SupplierQuotationNumberGenerator.cs` (Purchase's own immediately-preceding precedent, itself mirroring
`Rfq.cs`), `module-boundary-standard.md`, `database-standard.md`.)

## Project placement

Sibling aggregate inside the existing `ERP.Modules.Purchase.*` projects, under a new `PurchaseOrders` folder
in each (`Domain/PurchaseOrders`, `Application/PurchaseOrders/{Commands,Queries,Dtos,EventHandlers,Mapping,
Services}`, `Infrastructure/Persistence/{Configurations,Repositories,ReadStores,Sequences}`,
`Api/Controllers`), mirroring `Rfqs`'/`SupplierQuotations`' own folder shape exactly.

## Aggregate shape

`PurchaseOrder` (`CompanyOwnedAggregateRoot<Guid>`, `purchase` schema, table `PurchaseOrder`):

| Property | Type | Notes |
| --- | --- | --- |
| `Code` | `string` (max 50) | generated by `IPurchaseOrderNumberGenerator`, unique per `(CompanyId, Code)` |
| `SourceSupplierQuotationId` | `Guid?` | null on a Manual order; same-module/same-schema reference, not a boundary crossing |
| `SupplierId` | `Guid` | copied from the source quotation on that path, validated directly (`ISupplierValidationService`) on the Manual path |
| `BuyerId` / `BuyerName` | `Guid` / `string` | captured at Create, mirrors `PurchaseRequest.RequestedBy`/`RequestedByName` exactly — no Employee/User master-data FK validation beyond existence of the acting `ICurrentUserContext` principal |
| `PreviousPurchaseOrderId` | `Guid?` | set only on a Revision's new aggregate |
| `CurrencyId` / `ExchangeRate` | `Guid` / `decimal(18,8)` | frozen at Create/Revision; copied+already-validated on the from-quotation path, validated once via `ICurrencyValidationService` on the Manual path |
| `ExpectedDeliveryDate` | `DateOnly` | required on both paths, no "must be in the future" guard — unlike `ValidUntil`/`ExpirationDate` on upstream documents, a delivery date is operationally informative, not a validity boundary the aggregate must protect |
| `Incoterms` / `PaymentTerms` | `string?` (max 100) | default-copied from the source quotation but independently editable at Create on that path; free-form hand-entered on the Manual path — same category of gap as every prior document's identically-named fields |
| `Remark` | `string?` (max 1000) | |
| `Status` | `PurchaseOrderStatus` enum | `Draft=0, Submitted=1, Approved=2, Rejected=3, Cancelled=4` — `PartiallyReceived`/`Closed` deliberately not modeled this pass, see BA spec's "Status Lifecycle" |
| `WorkflowInstanceId` | `Guid?` | set by `AttachWorkflowInstance`, mirrors `SupplierQuotation`/`PurchaseRequest` exactly |
| `Lines` | `IReadOnlyCollection<PurchaseOrderLine>` | owned collection, populated only at Create/Revision-replay, same as `SupplierQuotationLine` |

`PurchaseOrderLine` (owned `Entity<Guid>`): `PurchaseOrderId`, `SourceSupplierQuotationLineId` (`Guid?` — null
on a Manual order's lines), `ProductId`, `WarehouseId` (`Guid` — new compared to `SupplierQuotationLine`,
required since a Purchase Order needs a delivery destination, mirroring `RfqLine`'s/`PurchaseRequestLine`'s
own `WarehouseId`, not `SupplierQuotationLine`'s omission of it), `Quantity` (`decimal(18,6)`), `UnitPrice`
(`decimal(18,4)`), `DiscountPercentage` (`decimal(5,2)`), `TaxProfileId` (`Guid?`), `LineTotal`
(`decimal(18,4)`, computed at construction exactly like `SupplierQuotationLine.LineTotal`), `ReceivedQuantity`
(`decimal(18,6)`, defaults `0`, mutated by no command in this feature — reserved for a future Goods Receipt
feature).

`PurchaseOrderLineInput` (Domain-layer factory parameter record, mirrors `SupplierQuotationLineInput` exactly):
`(Guid? SourceSupplierQuotationLineId, Guid ProductId, Guid WarehouseId, decimal Quantity, decimal UnitPrice,
decimal DiscountPercentage, Guid? TaxProfileId)`. Cross-aggregate rules (every `SourceSupplierQuotationLineId`
belongs to the one referenced quotation, `OrderQuantity` within outstanding bounds) are validated in the
Application layer before this record set ever reaches `PurchaseOrder.Create` — the aggregate itself only
guards local invariants (line count, duplicate `ProductId`, and each line's own quantity/price/discount
ranges, inside `PurchaseOrderLine`'s constructor), identical division of responsibility to
`SupplierQuotation.Create`/`SupplierQuotationLineInput`.

## Two creation paths, one aggregate factory

`CreatePurchaseOrderFromSupplierQuotationCommandHandler` and `CreateManualPurchaseOrderCommandHandler` are two
distinct `IRequestHandler`s (two distinct commands, two distinct API endpoints per the BA spec's API
Candidates) that both ultimately call the same `PurchaseOrder.Create(...)` factory — the aggregate itself has
no notion of "which path created me" beyond the `SourceSupplierQuotationId`/line `SourceSupplierQuotationLineId`
values it was constructed with. They differ entirely in *what they validate and where they source line data
from* before calling `Create`:

- **From-quotation handler**: loads the `SupplierQuotation` via `ISupplierQuotationRepository.GetByIdAsync`,
  applies `SupplierQuotationCompanyGuard`-equivalent (`PurchaseOrderSourceQuotationGuard.EnsureBelongsToCompany`
  — a new, analogous guard, not a reuse of Supplier Quotation's own guard, since it guards a *different*
  aggregate type being read from a *different* repository even though the pattern is identical), checks
  `Status == Accepted`, resolves each requested line's full pricing/`ProductId`/`TaxProfileId` by looking it up
  on the quotation's own `Lines` collection (never re-entered by the caller — the command's own line input is
  only `(SourceSupplierQuotationLineId, WarehouseId, OrderQuantity)`, everything else is copied server-side),
  then calls the new `IPurchaseOrderSearchReadStore.GetOutstandingQuantityAsync` (see below) to validate each
  requested `OrderQuantity` against remaining outstanding quantity before ever constructing the aggregate.
- **Manual handler**: no source-aggregate read at all; validates `SupplierId` via the existing
  `ISupplierValidationService`, `CurrencyId` via `ICurrencyValidationService`, each line's `ProductId`/
  `WarehouseId`/`TaxProfileId` via the existing `IProductValidationService`/`IWarehouseValidationService`/
  `ITaxProfileService` (all already built for Purchase Request/RFQ/Supplier Quotation, reused unchanged) —
  every field is caller-supplied and independently validated, since there is no upstream document to trust.

Both handlers generate the `Code` via the same `IPurchaseOrderNumberGenerator`, and both call
`PurchaseOrder.Create` and `purchaseOrderRepository.Add(...)` identically.

## Outstanding-quantity read-store query

`IPurchaseOrderSearchReadStore.GetOutstandingQuantityAsync(IReadOnlyCollection<Guid> supplierQuotationLineIds,
CancellationToken)` (Application-layer port, new — sibling to the existing
`ISupplierQuotationSearchReadStore`) returns a `Dictionary<Guid, decimal>` of already-ordered quantity per
`SourceSupplierQuotationLineId`, computed as `SUM(PurchaseOrderLine.Quantity) WHERE
PurchaseOrderLine.SourceSupplierQuotationLineId IN (...) AND PurchaseOrder.Status != Cancelled`, grouped by
`SourceSupplierQuotationLineId` — a plain read-only EF `GroupBy`/`SumAsync` projection in
`PurchaseOrderSearchReadStore` (Infrastructure), no aggregate loaded. The From-Quotation Create handler calls
this once per request (batched across all requested lines, not per-line) after resolving line pricing from the
quotation but before calling `PurchaseOrder.Create`, and rejects with
`PURCHASE_ORDER_QUANTITY_EXCEEDS_OUTSTANDING` (a `BusinessRuleViolationException`, Application layer — this is
a cross-aggregate rule, never enforced inside `PurchaseOrder.Create` itself, which has no visibility into
other Purchase Orders) if any requested `OrderQuantity` exceeds `SupplierQuotationLine.Quantity - alreadyOrdered`.
The same query/read-store method backs the BA spec's own
`GET /api/v1/purchase/supplier-quotations/{id}/outstanding-lines` read endpoint (a thin query handler that
loads the quotation's own lines, calls the same outstanding-quantity method, and projects `(ProductId,
QuotedQuantity, OutstandingQuantity)` per line) — one implementation, two call sites (a validation step and a
read endpoint), never two copies of the summation logic.

**Concurrency note**: two concurrent from-quotation Create requests against the same quotation line could
both read a stale outstanding-quantity snapshot and both pass validation before either commits, together
over-ordering past the true outstanding amount (a classic read-then-write race, not covered by
`PurchaseOrder`'s own `RowVersion` since two *different* new aggregates are being inserted, not one aggregate
being concurrently updated). This is a known, accepted gap in this pass — the same category of gap
`RfqNumberGenerator`'s own Serializable-isolation sequence already documents for SQLite, but here even SQL
Server's default read-committed isolation would not close it without an explicit locking read. Closing it
properly (e.g. a Serializable-isolation read of the outstanding-quantity sum within the same transaction as
the insert, mirroring `PurchaseOrderNumberGenerator`'s own increment pattern) is flagged as a follow-up, not
implemented in this pass, since the BA spec's own Acceptance Criteria and Edge Cases describe the sequential
case only, not concurrent partial ordering.

## Numbering

Same in-module generator pattern as RFQ's/Supplier Quotation's own corrected decision:
`IPurchaseOrderNumberGenerator`/`PurchaseOrderNumberGenerator` (Infrastructure), a new, separate
`PurchaseOrderNumberSequence` table (its own company-scoped counter — a third document series, `PO-`, distinct
from `RFQ-`/`SQ-`), identical Serializable-isolation increment pattern.

## Revision

`RevisePurchaseOrderCommandHandler` mirrors `ReviseSupplierQuotationCommandHandler` exactly: loads the
previous aggregate, guards
`Status is Submitted or Approved or Rejected` (not Draft, not Cancelled — see BA spec's own "Revision"
section for why Cancelled is excluded, a deliberate divergence from Supplier Quotation's own revisable-set
which does include its equivalent of a terminal "won't happen again" state, `Expired`, but not `Cancelled`
either — consistent), calls `previous.MarkSupersededByRevision(actorId)` (guards not-Draft/not-already-
Cancelled-twice, always ends Cancelled, idempotent), computes the new `PO-###-R{n}` code via the shared
`RevisionCodeGenerator` (no third copy — reused unchanged from `Application/Common/Services/
RevisionCodeGenerator.cs`), then calls `PurchaseOrder.Create` and replays the previous version's header and
lines (including each line's own `SourceSupplierQuotationLineId`, `WarehouseId`, and already-resolved
pricing) through the same public factory parameter list — not a second, parallel construction path. Because
the previous version's `MarkSupersededByRevision` leaves it `Cancelled`, and `Cancelled` Purchase Orders are
excluded from `GetOutstandingQuantityAsync`'s own sum, the new version's identical lines re-claim exactly the
same previously-claimed quantity with no net change to the source quotation's outstanding total — this
correctness property falls directly out of the outstanding-quantity query's own `Status != Cancelled` filter,
requiring no special-case code in the Revision handler itself.

## Workflow integration

Reuses the existing `IWorkflowService` port/`HttpWorkflowService` implementation already registered for
Purchase (no new port needed). `SubmitPurchaseOrderCommandHandler` calls
`StartApprovalAsync("PurchaseOrderApproval", "Purchase.PurchaseOrder", ...)`.
`PurchaseOrderWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` is the only place
`Approve()`/`Reject()` are invoked, an exact structural copy of `SupplierQuotationWorkflowOutcomeHandler`
(target-module filter, non-final-ignored, system actor id).

## Module boundary confirmation

- Purchase -> SupplierQuotation: same-module/same-schema plain `Guid` read via the existing
  `ISupplierQuotationRepository` — not a boundary crossing, same reasoning as Purchase -> Rfq in Supplier
  Quotation's own Architecture Notes.
- Purchase -> MasterData.Supplier: reuses the existing `ISupplierValidationService` from RFQ unchanged — used
  directly only on the Manual creation path (the from-quotation path inherits an already-validated
  `SupplierId` from the source quotation, not re-validated a second time, same "don't re-validate what an
  upstream document already proved" reasoning RFQ itself applies to Purchase Request's Product/Warehouse).
- Purchase -> MasterData.Currency / MasterData.Tax: reuses the existing `ICurrencyValidationService`/
  `ITaxProfileService` from Supplier Quotation unchanged — same Manual-path-only reasoning as Supplier above.
- Purchase -> MasterData.Product / MasterData.Warehouse: reuses the existing `IProductValidationService`/
  `IWarehouseValidationService` from Purchase Request unchanged — validated directly only on the Manual path
  (checking `IsPurchasable`/`Active` respectively); the from-quotation path's `ProductId` is inherited from the
  source quotation's own already-validated lines, while `WarehouseId` is always caller-supplied (no upstream
  Purchase document carries a warehouse this far down the from-quotation chain — Supplier Quotation itself
  has no `WarehouseId`) and is therefore validated on **both** paths, the one field validated identically
  regardless of provenance.
- Purchase -> Attachment: HTTP/public API only, `EntityType = "Purchase.PurchaseOrder"` — already reserved
  and proven in Attachment's own test suite ahead of this feature (Phase 3.5), unlike Supplier Quotation's own
  EntityType which needed a follow-up `[Theory]` case addition; no such follow-up needed here.
- Purchase -> Workflow: existing `IWorkflowService` port reused unchanged.
- No cross-aggregate transaction: Create/Submit/Revise/etc. is a single `PurchaseOrder` aggregate save; the
  outstanding-quantity check reads (never writes) `PurchaseOrderLine` rows across other `PurchaseOrder`
  aggregates via a read-store query, not a loaded aggregate, and never touches `SupplierQuotation`'s own
  table at all (per module-boundary-standard.md's Aggregate Rule: one aggregate, one transaction; cross-
  aggregate facts are read, never written, across the boundary).

## EF Infrastructure notes

`PurchaseOrderConfiguration` mirrors `SupplierQuotationConfiguration` exactly in shape (owned-collection
`OwnsMany` for `Lines`, `HasQueryFilter(DeletedAt == null)`, `Code` unique per `(CompanyId, Code)`, standard
audit/RowVersion columns). `PurchaseOrderLine` needs **no** client-assigned-key EF workaround — unlike `Rfq`'s
own `Suppliers` collection (mutated post-load via `InviteSupplier`/`RemoveSupplier`, requiring explicit
`EntityState.Added` marking), `PurchaseOrderLine`s are only ever added at Create or Revision-replay, before
the aggregate's first save — the same simpler baseline case `SupplierQuotationLine`/`PurchaseRequestLine`
already document, so `PurchaseOrderRepository` can be a plain `Add`/`Update`/`Remove`/`GetByIdAsync(...).
Include(o => o.Lines)` implementation with no special owned-collection handling.

`PurchaseOrderLine.WarehouseId` and `SourceSupplierQuotationLineId` both require an index —
`IX_PurchaseOrderLine_SourceSupplierQuotationLineId` is the access path `GetOutstandingQuantityAsync`'s own
`GROUP BY` depends on directly; without it, that query degrades to a table scan under database-standard.md's
own "Avoid Table Scan"/500ms API budget as the `PurchaseOrder`/`PurchaseOrderLine` tables grow — called out
explicitly here since it is easy to add the header-level indexes listed in the BA spec's "Database
Candidates" and forget the owned-table one.

## Concrete new types (implementation checklist)

**Domain**: `PurchaseOrder`, `PurchaseOrderLine`, `PurchaseOrderLineInput`, `PurchaseOrderStatus`,
`IPurchaseOrderRepository`, `PurchaseOrderEvents` (`PurchaseOrderCreated`, `PurchaseOrderRevisionCreated`,
`PurchaseOrderSubmitted`, `PurchaseOrderApproved`, `PurchaseOrderRejected`, `PurchaseOrderCancelled`).

**Application**: `CreatePurchaseOrderFromSupplierQuotationCommand`(+Handler+Validator),
`CreateManualPurchaseOrderCommand`(+Handler+Validator), `SubmitPurchaseOrderCommand`(+Handler),
`CancelPurchaseOrderCommand`(+Handler), `RevisePurchaseOrderCommand`(+Handler+Validator),
`GetPurchaseOrderByIdQuery`(+Handler), `SearchPurchaseOrdersQuery`(+Handler),
`GetOutstandingSupplierQuotationLinesQuery`(+Handler), `PurchaseOrderDto`/`PurchaseOrderLineDto`,
`PurchaseOrderMapping`, `PurchaseOrderWorkflowOutcomeHandler`, `PurchaseOrderNotificationHandlers`,
`PurchaseOrderSourceQuotationGuard` (Company guard for the loaded `SupplierQuotation`, analogous to but
distinct from `SupplierQuotationCompanyGuard`), a `PurchaseOrderCompanyGuard` (Company guard for the
`PurchaseOrder` aggregate itself, same pattern), `IPurchaseOrderNumberGenerator` (port),
`IPurchaseOrderSearchReadStore` (port, includes `GetOutstandingQuantityAsync`).

**Infrastructure**: `PurchaseOrderConfiguration`, `PurchaseOrderNumberSequenceConfiguration`,
`PurchaseOrderNumberSequence`, `PurchaseOrderNumberGenerator`, `PurchaseOrderRepository`,
`PurchaseOrderSearchReadStore`, a new EF Migration (e.g. `AddPurchaseOrder`) adding `PurchaseOrder`,
`PurchaseOrderLine`, `PurchaseOrderNumberSequence` tables.

**Api**: `PurchaseOrdersController` (`/api/v1/purchase/purchase-orders` — create-from-quotation, create-
manual, search, get, submit, cancel, revise; plus
`GET /api/v1/purchase/supplier-quotations/{id}/outstanding-lines` — could live on either controller, placed on
`PurchaseOrdersController` as an absolute-route override, mirroring how Supplier Quotation's own Comparison
endpoint lives on `SupplierQuotationsController` despite being nested under the RFQ route prefix), request/
response Contracts.

**Frontend**: `frontend/src/modules/purchase/purchase-orders/` — `api.ts`, `types.ts`, `views/
PurchaseOrderListView.vue`/`PurchaseOrderCreateFromQuotationView.vue`/`PurchaseOrderCreateManualView.vue`/
`PurchaseOrderDetailView.vue`.

## Open architecture risks flagged for the implementer

1. **Concurrent partial-order race** on `GetOutstandingQuantityAsync` — documented above, not closed this
   pass; acceptable because the BA spec's Acceptance Criteria/Edge Cases only describe sequential ordering.
2. **Missing index is a silent performance regression, not a correctness bug** — `IX_PurchaseOrderLine_
   SourceSupplierQuotationLineId` must be added in the initial migration, not a later one, since the read-store
   query is on the hot path of every from-quotation Create.
3. **`PurchaseOrderSourceQuotationGuard` vs. reusing `SupplierQuotationCompanyGuard`** — these must be two
   separate extension-method classes (different `this` parameter type), not one; naming them near-identically
   is a deliberate readability choice, not an oversight, but the Backend Engineer should not attempt to unify
   them into one generic helper across aggregate types, since `module-boundary-standard.md` and this codebase's
   own established convention keep per-aggregate guards colocated with their own aggregate's Application
   folder, not centralized.

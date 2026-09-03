# Use Case Specification

Version: 1.0

Module: Purchase

UseCase: Goods Receipt

Priority: High

Type: Transactional Document (Inventory-posting)

Aggregate Roots:

GoodsReceipt

---

# Business Goal

Let a Receiver record the physical arrival of goods against an Approved Purchase Order — how much of each
ordered line actually arrived, into which Warehouse, on what date, with what inspection outcome — and, once
reviewed, post that arrival as real stock through Inventory's own Stock Ledger Foundation
(`IInventoryPostingService`/`InventoryTransaction`, Phase 4.5). This is the transaction that finally connects
Purchase's paper commitment (the Purchase Order) to Inventory's physical reality. A Purchase Order line is
rarely received in one shipment — this feature supports **Partial Receipt** (receiving less than a line's
full ordered quantity) and **Multiple Receipts** (more than one Goods Receipt posted against the same
Purchase Order over time), tracking **Remaining Quantity** per line so a Receiver always knows what is still
owed.

Goods Receipt is exclusively sourced from a Purchase Order — there is no manual/standalone Goods Receipt path
in this pass (unlike Purchase Order itself, which supports both a from-quotation and a manual path); every
Goods Receipt line traces back to one specific Purchase Order line.

---

# Actors

Receiver (creates a Goods Receipt against an Approved Purchase Order, submits it for review, cancels it — the
header's own `Receiver` field records who physically took delivery, which may differ from `CreatedBy` when a
warehouse clerk enters the receipt on behalf of the person who actually signed for it)

Purchase Manager (approval participant only, mediated entirely by the Workflow module — no direct
Approve/Reject permission exists on Goods Receipt itself)

Inventory (system-of-record consumer — every successful Goods Receipt posts one `InventoryTransaction` per
line through `IInventoryPostingService`; Goods Receipt never touches an Inventory table directly)

System (raises domain events consumed by Notification; applies the Workflow module's own outcome)

API Integration

---

# Preconditions

User authenticated, belongs to Company, holds the relevant `Purchase.GoodsReceipt.*` permission.

The referenced `PurchaseOrder` exists, belongs to the same Company, and its `Status` is `Approved` (a Draft,
Submitted, Rejected, or Cancelled Purchase Order cannot be received against — there is nothing yet, or no
longer anything, to fulfil).

Every requested line's `SourcePurchaseOrderLineId` belongs to that Purchase Order's own `Lines`.

---

# Input (Create)

Company

PurchaseOrderId (must reference an Approved Purchase Order in the same Company)

ReceiverId / ReceiverName (captured at Create — no Employee/User master-data validation exists in Purchase,
same category of gap as `PurchaseOrder.BuyerId`/`BuyerName`)

ReceiptDate

Remark (optional)

Lines: one or more (SourcePurchaseOrderLineId, WarehouseId, Quantity, LotNumber, BatchNumber, SerialNumbers)
tuples:

- `SourcePurchaseOrderLineId` must belong to the referenced Purchase Order; `ProductId` is copied from that
  line, never re-entered.
- `WarehouseId` is the Receiver's own **Warehouse Selection** for this specific receipt — independently
  chosen per line, not required to match the Purchase Order line's own `WarehouseId` (goods might be routed
  to a QC-hold warehouse different from where they were originally planned to be stocked).
- `Quantity` must not exceed that Purchase Order line's own remaining quantity (see "Partial Receipt,
  Multiple Receipts, and Remaining Quantity" below).
- `LotNumber`/`BatchNumber` (optional) — **real pass-through integration**: forwarded unchanged to
  `IInventoryPostingService.PostReceiptAsync`, which Inventory's own `StockItem` already understands
  natively (lot-scoped stock rows).
- `SerialNumbers` (optional list) — **placeholder integration only**: captured and stored on the Goods
  Receipt line for record-keeping, but **not** forwarded to Inventory's posting call this pass — Inventory's
  own Stock Ledger Foundation (Phase 4.5) has no serial-level posting capability yet (`StockItem` has no
  Serial Number concept beyond `InventoryReservation`'s own plain-string-list precedent). A future Serial
  Number module would need to extend both this feature's own posting call and Inventory's `PostReceiptAsync`
  contract together — not implied by "Serial placeholder integration" as scoped here.

`InspectionStatus` is not a Create input — it defaults to `Pending` and is recorded separately (see
"Inspection Status" below).

---

# Business Rules

## Numbering

`Code` is generated in-module (`IGoodsReceiptNumberGenerator`, a company-scoped `GoodsReceiptNumberSequence`
table), the same corrected pattern every prior Purchase document establishes — no Document Number module
exists. Format: `GR-{CompanySequence:D6}`.

## Sourcing from Purchase Order

The referenced `PurchaseOrder` must exist, belong to the same Company, and have `Status == Approved` —
rejected otherwise (`GOODS_RECEIPT_SOURCE_ORDER_NOT_APPROVED`), distinct from "not found." Every line's
`SourcePurchaseOrderLineId` must belong to that Purchase Order's own `Lines`
(`GOODS_RECEIPT_LINE_NOT_ON_SOURCE_ORDER` otherwise) — the same "cross-aggregate line-membership" rule
Purchase Order itself applies one level up against Supplier Quotation. `ProductId` is copied from the
Purchase Order line at Create time, never independently supplied.

## Partial Receipt, Multiple Receipts, and Remaining Quantity

A Purchase Order line's **remaining quantity** = its own ordered `Quantity` minus the sum of `Quantity`
across every **non-Cancelled** Goods Receipt line referencing it. Computed at read/validation time via
`IGoodsReceiptSearchReadStore.GetReceivedQuantityAsync` — **never stored on or synced back to the
`PurchaseOrder`/`PurchaseOrderLine` aggregate itself** (one-aggregate-one-transaction,
`module-boundary-standard.md`'s Aggregate Rule; this mirrors Purchase Order's own outstanding-quantity
computation against Supplier Quotation exactly, one layer further down the document chain).
`PurchaseOrderLine.ReceivedQuantity`/`GetOutstandingQuantity()` — reserved schema `PurchaseOrder`'s own spec
already documented ahead of this feature — remain **unused** by this feature; Goods Receipt maintains its
own, self-sufficient remaining-quantity view instead of writing back into `PurchaseOrder`'s own aggregate,
for the same reason Purchase Order itself never writes into `SupplierQuotation`.

More than one Goods Receipt may reference the same Purchase Order (**Multiple Receipts**) as long as
remaining quantity exists on at least one of its lines. A single Goods Receipt may cover less than a line's
full ordered quantity (**Partial Receipt**) — this is the expected, intended shape, not an exception.
Requesting a `Quantity` exceeding a line's current remaining quantity is rejected
(`GOODS_RECEIPT_QUANTITY_EXCEEDS_REMAINING`). A **Cancelled** Goods Receipt's lines are excluded from the
remaining-quantity sum entirely — cancelling one releases whatever quantity it had claimed back to the
Purchase Order line's own remaining pool, the same "Cancelled excluded" convention Purchase Order's own
outstanding-quantity computation already applies.

## Inspection Status

Header-level `InspectionStatus` (`Pending`/`Passed`/`Failed`) defaults to `Pending` at Create. Recordable via
`RecordGoodsReceiptInspectionCommand` while the Goods Receipt is still `Draft` (an inspection is a pre-Submit
quality gate — the Receiver/inspector confirms condition before asking for approval, not after; once
`Submitted`, the header is otherwise immutable except for the terminal transitions). Gated by
`Purchase.GoodsReceipt.Create` — the same permission as assembling the Draft document itself, since
recording an inspection outcome is part of finishing the Draft, not a distinct business action with its own
approval-worthy consequence (no separate permission was specified for this feature).

## Status Lifecycle

```
Draft -> Submitted -> Received
                    -> Cancelled
Draft/Submitted -> Cancelled
```

- **Draft**: being assembled/inspected — header/lines editable (`InspectionStatus` only, per above).
- **Submitted**: the Receiver has finished recording the receipt and starts an internal review. Mirrors
  every prior Purchase document's own Submit: starts a Workflow approval instance
  (`IWorkflowService.StartApprovalAsync("GoodsReceiptApproval", "Purchase.GoodsReceipt", ...)`, configuration
  key `Workflow:Definitions:GoodsReceiptApproval`), stores the returned `WorkflowInstanceId`.
- **Received**: applied exclusively by `GoodsReceiptWorkflowOutcomeHandler` reacting to the Workflow
  module's final `ApprovalOutcomeAnnounced` — and **only after every line has been successfully posted to
  Inventory** via `IInventoryPostingService.PostReceiptAsync` (see "Inventory Posting" below). There is no
  direct "mark Received" API endpoint. This feature's status enumeration deliberately has **no separate
  `Approved`/`Rejected` pair** the way Purchase Order does — the workflow's positive outcome *is* physical
  receipt completion (`Received`), which is the more meaningful terminal name for this document; a
  **negative** workflow outcome transitions the Goods Receipt straight to `Cancelled` (the same terminal
  state a direct Cancel produces) rather than introducing a fifth status this task's own explicit status
  list does not include — a rejected Goods Receipt must be re-created from scratch, since (unlike Purchase
  Order) no Revision capability was requested for this feature.
- **Cancelled**: available directly from `Draft`/`Submitted` (the same actor-driven Cancel every prior
  document supports), or reached via a rejected Workflow outcome (above). **Never** available once
  `Received` — stock has already been posted to Inventory at that point; correcting a wrong receipt is a
  future Purchase Return concern, out of scope here, the same boundary Purchase Order's own Cancel
  documents for its (currently always-zero) `ReceivedQuantity` guard.

## Inventory Posting

`GoodsReceiptWorkflowOutcomeHandler`, on a final Approved outcome, calls
`IInventoryPostingService.PostReceiptAsync` **once per Goods Receipt line** — not once per Goods Receipt —
because two lines can legitimately share the same `(ProductId, WarehouseId)` with different lots, and
Inventory's own idempotency key is `(ReferenceType, ReferenceId, ProductId, WarehouseId)`; collapsing every
line under one shared `ReferenceId` would make the second same-Product/Warehouse line look like a duplicate
of the first and be silently skipped. Each call therefore uses `ReferenceType = "Purchase.GoodsReceiptLine"`
and `ReferenceId = <that GoodsReceiptLine's own Id>` — a deliberate correction/refinement over a naive
"reference the whole document" design, documented here because it materially affects correctness, not a
stylistic choice.

Only after **every** line's posting call succeeds does the handler call `GoodsReceipt.MarkReceived()` and
save. If any call fails partway through, the exception propagates, no status change is persisted, and the
lines that *did* succeed remain posted in Inventory (already-idempotent, so a retried outcome-processing
pass — whenever the platform's own retry/redelivery mechanism next invokes this handler — safely skips them
and only re-attempts the line that failed). This is a documented, accepted "at-least-once, idempotent
per-line" integration shape, not a distributed transaction — consistent with `module-boundary-standard.md`'s
own "never a distributed transaction across modules" rule; Inventory posting happens through its public REST
API exactly like every other cross-module HTTP call in this platform, never a direct repository/DbContext
reference (`Purchase must never directly modify inventory tables`, `Purchase must consume Inventory through
application interfaces`).

## Warehouse Selection

Each line's `WarehouseId` is validated (`Exists`/`Active`) via the existing `IWarehouseValidationService`,
identical to every prior Purchase document's own Warehouse validation — no new port needed.

## Lot / Batch / Serial placeholder integration

See "Input (Create)" above for the exact Lot/Batch (real pass-through) vs. Serial (captured-only placeholder)
distinction — this is the single most important nuance of this requirement and is not repeated here.

---

# Constraints

No manual/standalone Goods Receipt — every Goods Receipt traces back to exactly one Purchase Order.

No Revision — unlike Purchase Order/Supplier Quotation/RFQ, correcting a wrong Goods Receipt is out of scope
(a future Purchase Return concern); a mistaken Draft/Submitted Goods Receipt can only be Cancelled and
re-created.

No Goods Issue, Stock Adjustment, Cycle Count, Transfer, Lot/Batch/Serial Number aggregates, or Warehouse
Optimization — all remain Inventory's own future Phase 5 scope (or, for Issue/Adjustment, Inventory's own
already-built interface-only placeholders from Phase 4.5).

`PurchaseOrderLine.ReceivedQuantity` is **not** mutated by this feature — Goods Receipt's own remaining-
quantity tracking is entirely self-sufficient (see "Partial Receipt..." above); this is a deliberate scope
boundary, not an oversight, avoiding a cross-aggregate write into `PurchaseOrder`'s own transaction.

No distributed transaction across Purchase and Inventory — Inventory posting is a best-effort, idempotent,
sequential series of HTTP calls; see "Inventory Posting" above for the accepted partial-failure behavior.

---

# Dependencies

Purchase Order (`PurchaseOrder`/`PurchaseOrderLine` aggregates, `Approved` status, own lines) — completed
2026-07-15.

Warehouse (MasterData.Warehouse) — existing; reuses the existing `IWarehouseValidationService` unchanged.

Inventory Stock Ledger Foundation (`IInventoryPostingService.PostReceiptAsync`,
`POST /api/v1/inventory/transactions/receipts`) — completed 2026-07-16 (Phase 4.5). Purchase gets its **own**
local HTTP client port (`IInventoryPostingService`, Purchase-owned, a distinct type from Inventory's own
identically-named Application-layer interface) per the established no-shared-library convention — Purchase
never references Inventory's Domain/Application/Infrastructure projects.

Attachment Foundation (`Purchase.GoodsReceipt` EntityType) — existing (Phase 3.5), **not** pre-reserved ahead
of this feature (unlike `Purchase.Rfq`/`Purchase.PurchaseOrder`) — needs a follow-up `[Theory]` case added to
Attachment's own test suite, the same follow-up Supplier Quotation's own EntityType already needed.

Notification, Workflow, Audit modules — existing.

---

# Workflow

Submit starts a real Workflow approval instance (`"GoodsReceiptApproval"`). A final Approved outcome posts
every line to Inventory and then transitions to `Received`; a final Rejected outcome transitions to
`Cancelled`. Neither transition is ever a direct API call — both are applied exclusively by
`GoodsReceiptWorkflowOutcomeHandler` reacting to `ApprovalOutcomeAnnounced`.

---

# Permission Matrix

| Action | Permission |
| --- | --- |
| Create | `Purchase.GoodsReceipt.Create` |
| Record Inspection | `Purchase.GoodsReceipt.Create` (part of finishing the Draft, no separate permission specified) |
| Read / Search / Remaining Quantity view | `Purchase.GoodsReceipt.Read` |
| Submit | `Purchase.GoodsReceipt.Submit` |
| Cancel | `Purchase.GoodsReceipt.Cancel` |

No `Received`/"Reject" permission — gated by Workflow's own permission model, identical to every prior
Purchase document.

---

# Required Data

`GoodsReceipt`: Id, TenantId, CompanyId, Code, PurchaseOrderId, ReceiverId, ReceiverName, ReceiptDate,
InspectionStatus, Remark, Status, WorkflowInstanceId (nullable), CreatedAt/By, UpdatedAt/By, DeletedAt/By,
RowVersion.

`GoodsReceiptLine` (owned): Id, GoodsReceiptId, SourcePurchaseOrderLineId, ProductId, WarehouseId, Quantity,
LotNumber (nullable), BatchNumber (nullable), SerialNumbers (list of string, placeholder), Remark (nullable).

---

# API Candidates

`POST /api/v1/purchase/goods-receipts` (create from an Approved Purchase Order)

`POST /api/v1/purchase/goods-receipts/{id}/inspection` (record Inspection Status)

`POST /api/v1/purchase/goods-receipts/{id}/submit`

`POST /api/v1/purchase/goods-receipts/{id}/cancel`

`GET /api/v1/purchase/goods-receipts/{id}`

`GET /api/v1/purchase/goods-receipts` (search — filterable by `purchaseOrderId`/`status`; this **is** the
"Receipt History" view once filtered by one `purchaseOrderId`, not a separate endpoint)

`GET /api/v1/purchase/purchase-orders/{id}/remaining-lines` (per-line remaining-quantity view, nested under
the owning Purchase Order's own route prefix, mirroring how Purchase Order's own outstanding-lines endpoint
is nested under Supplier Quotation's prefix)

---

# Database Candidates

`purchase` schema (existing), new tables: `GoodsReceipt`, `GoodsReceiptLine`, `GoodsReceiptNumberSequence`.

Unique index on `(CompanyId, Code)`. Indexes on `TenantId`, `PurchaseOrderId`, `Status`, `WorkflowInstanceId`.
`GoodsReceiptLine` indexed on `SourcePurchaseOrderLineId` (the remaining-quantity sum query's own access
path, mirroring `IX_PurchaseOrderLine_SourceSupplierQuotationLineId`'s own precedent).

---

# Acceptance Criteria

A Receiver can create a Goods Receipt against an Approved Purchase Order, with one or more lines each
referencing one of that order's own lines and receiving no more than its remaining quantity; ProductId is
copied from the order and Warehouse is independently selected per line.

Creating a Goods Receipt against a Purchase Order that is not Approved is rejected with a specific error.

Raising a second Goods Receipt against the same Purchase Order line for its remaining quantity succeeds
(Multiple Receipts / Partial Receipt); raising one that exceeds the remaining quantity is rejected.

A Receiver can record Inspection Status while the Goods Receipt is Draft.

A Receiver can Submit a Draft Goods Receipt, starting a Workflow approval instance; a final Approved outcome
posts every line to Inventory (one `InventoryTransaction` per line, via `IInventoryPostingService`) and
transitions the Goods Receipt to Received; a final Rejected outcome transitions it to Cancelled.

A Receiver can Cancel a Draft or Submitted Goods Receipt (never a Received one), releasing any quantity it
had claimed back to the source Purchase Order line's remaining pool.

Every endpoint enforces its documented permission policy (verified by reflection-based permission tests).

Goods Receipt documents (delivery notes, inspection reports) can be uploaded/downloaded via Attachment
Foundation using `EntityType = "Purchase.GoodsReceipt"`.

---

# Edge Cases

Two Goods Receipts raised against the same Purchase Order line, together consuming exactly its full ordered
quantity — the second consumes the last unit of remaining quantity and succeeds; a third attempt against the
now-zero remainder is rejected.

A Goods Receipt is Cancelled after Submit but before Approval — its lines are immediately excluded from
their source order line's remaining-quantity sum, freeing that quantity for a future Goods Receipt.

Two lines in one Goods Receipt share the same `(ProductId, WarehouseId)` but different `LotNumber`s — both
post successfully to Inventory as two distinct transactions (distinguished by each line's own `ReferenceId`),
neither is silently skipped as a duplicate of the other.

Inventory posting fails partway through a multi-line Goods Receipt's Approved-outcome processing — the
Goods Receipt remains `Submitted` (not `Received`), the lines that already posted are not re-posted on retry
(idempotent), and only the failed line is retried.

Attempting to Cancel a Received Goods Receipt — rejected; a Purchase Return is the correct future mechanism,
out of scope here.

---

# Unit Test

`GoodsReceipt` lifecycle guard clauses: Create (requires >=1 line, every `SourcePurchaseOrderLineId`
consistent semantics, quantity > 0, warehouse required), `RecordInspection` (Draft-only), Submit (Draft-only),
Cancel (Draft/Submitted-only), `MarkReceived` (Submitted-only).

Remaining-quantity computation: sums correctly across multiple non-Cancelled Goods Receipts referencing the
same Purchase Order line, excludes Cancelled receipts, rejects a `Quantity` exceeding the remaining amount.

---

# Integration Test

`GoodsReceipt` repository round-trip (owned `GoodsReceiptLine` collection, RowVersion concurrency conflict).

End-to-end: Create against an Approved Purchase Order -> Submit -> Workflow announces a final Approved
outcome -> Inventory posting called once per line -> Goods Receipt transitions to Received -> Receiver
notified.

End-to-end: Create a first Goods Receipt for part of a Purchase Order line's quantity -> Create a second
Goods Receipt for the remaining quantity -> succeeds; a third attempt against the now-zero remainder is
rejected.

End-to-end: Submit -> Workflow announces a final Rejected outcome -> Goods Receipt transitions to Cancelled,
no Inventory posting attempted.

Permission-policy reflection tests for the Goods Receipt controller.

Cross-company isolation regression tests (applying the lesson from RFQ's own security-review finding, and
every subsequent Purchase document's own proactive fix, on every load-by-id path from the start).

---

# AI Generation

Claude Code must generate

Aggregate (`GoodsReceipt`, owned `GoodsReceiptLine`)

DTOs

CQRS Commands/Queries (including the remaining-quantity read query)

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

Frontend Pages (List/Detail/Create/Partial Receipt/Receipt History, embedding `AttachmentPanel.vue`)

No additional business rule may be invented beyond what is written above.

---

# Architecture Notes

(Solution Architect pass, 2026-07-16 — grounded in `PurchaseOrder.cs`/`CreatePurchaseOrderFromSupplierQuotationCommand.cs`/
`PurchaseOrderConfiguration.cs`/`PurchaseOrderRepository.cs`/`PurchaseOrderNumberGenerator.cs` (Purchase's own
immediately-preceding precedent), Inventory's `IInventoryPostingService`/`PostReceiptRequest`
(`ERP.Modules.Inventory.Application.Transactions.Services`), `module-boundary-standard.md`,
`database-standard.md`.)

## Project placement

Sibling aggregate inside the existing `ERP.Modules.Purchase.*` projects, under a new `GoodsReceipts` folder
in each (`Domain/GoodsReceipts`, `Application/GoodsReceipts/{Commands,Queries,Dtos,EventHandlers,Mapping,
Services}`, `Infrastructure/Persistence/{Configurations,Repositories,ReadStores,Sequences}`, plus a new
`Infrastructure/ExternalServices/HttpInventoryPostingService.cs`, `Api/Controllers`).

## Aggregate shape

`GoodsReceipt` (`CompanyOwnedAggregateRoot<Guid>`, `purchase` schema, table `GoodsReceipt`):

| Property | Type | Notes |
| --- | --- | --- |
| `Code` | `string` (max 50) | generated by `IGoodsReceiptNumberGenerator`, unique per `(CompanyId, Code)` |
| `PurchaseOrderId` | `Guid` | same-module/same-schema reference, not a boundary crossing |
| `ReceiverId` / `ReceiverName` | `Guid` / `string` | captured at Create, mirrors `PurchaseOrder.BuyerId`/`BuyerName` exactly |
| `ReceiptDate` | `DateOnly` | no future/past guard, informational like `PurchaseOrder.ExpectedDeliveryDate` |
| `InspectionStatus` | `GoodsReceiptInspectionStatus` enum | `Pending=0, Passed=1, Failed=2` |
| `Remark` | `string?` (max 1000) | |
| `Status` | `GoodsReceiptStatus` enum | `Draft=0, Submitted=1, Received=2, Cancelled=3` |
| `WorkflowInstanceId` | `Guid?` | set by `AttachWorkflowInstance` |
| `Lines` | `IReadOnlyCollection<GoodsReceiptLine>` | owned collection, populated only at Create |

`GoodsReceiptLine` (owned `Entity<Guid>`): `GoodsReceiptId`, `SourcePurchaseOrderLineId` (`Guid`, always
required — no Manual path), `ProductId`, `WarehouseId`, `Quantity` (`decimal(18,6)`), `LotNumber`/
`BatchNumber` (`string?`, max 100), `SerialNumbers` (`List<string>`, JSON-serialized column per
`database-standard.md`'s "JSON allowed for ... Dynamic Extension" — mirrors `InventoryReservation
.SerialNumbers`' own plain-string-list precedent, though that one lives in Inventory; this is Purchase's own
independent placeholder copy, no shared type), `Remark` (`string?`, max 1000). No `LineTotal`/pricing fields
at all — a Goods Receipt records physical quantity only, never price (pricing already lives, frozen, on the
source `PurchaseOrderLine`).

## Two-step Create validation (mirrors Purchase Order's own from-quotation handler exactly)

`CreateGoodsReceiptCommandHandler`: loads the `PurchaseOrder` (same-module `IPurchaseOrderRepository`),
guards `Status == Approved`, resolves each requested line's `ProductId` from the order's own matching line
(never caller-supplied), validates each line's `WarehouseId` via the existing `IWarehouseValidationService`,
then calls the new `IGoodsReceiptSearchReadStore.GetReceivedQuantityAsync` (batched across all requested
lines) to reject any `Quantity` exceeding remaining before ever constructing the aggregate — identical
shape to `CreatePurchaseOrderFromSupplierQuotationCommandHandler`'s own outstanding-quantity check.

## Remaining-quantity read-store query

`IGoodsReceiptSearchReadStore.GetReceivedQuantityAsync(IReadOnlyCollection<Guid> purchaseOrderLineIds)` — a
plain EF `GroupBy`/`SumAsync` over `GoodsReceiptLine` joined through its owning `GoodsReceipt.Status !=
Cancelled`, identical implementation shape to Purchase Order's own `GetOrderedQuantityAsync`. Backs both the
Create handler's own validation step and the new `GET .../remaining-lines` read endpoint - one
implementation, two call sites, never two copies of the summation logic.

## Numbering

`IGoodsReceiptNumberGenerator`/`GoodsReceiptNumberGenerator` (Infrastructure), a new `GoodsReceiptNumberSequence`
table, identical Serializable-isolation increment pattern, `GR-` prefix (a fourth document series alongside
`RFQ-`/`SQ-`/`PO-`).

## Inventory Posting integration — the new cross-module boundary

`IInventoryPostingService` (Purchase-owned, `Application/Common/Ports/IInventoryPostingService.cs` — a
**distinct type** from Inventory's own identically-named Application-layer interface; Purchase never
references Inventory's Domain/Application/Infrastructure projects, per the established no-shared-library
convention every prior cross-module port in this platform already follows) declares one method,
`PostReceiptAsync(PostGoodsReceiptLineRequest request, CancellationToken)`, implemented by
`HttpInventoryPostingService` (Infrastructure) as an HTTP `POST` to Inventory's own
`/api/v1/inventory/transactions/receipts` endpoint (request/response shapes mirrored from Inventory's own
`PostGoodsReceiptRequest`/`ApiResponse<Guid>`, not reused via a shared DTO type — a second, independent
Purchase-side copy of the wire contract). `GoodsReceiptWorkflowOutcomeHandler` calls this once per
`GoodsReceiptLine`, using `ReferenceType = "Purchase.GoodsReceiptLine"` and `ReferenceId = line.Id` (see the
BA spec's own "Inventory Posting" section for why per-line, not per-document).

## Workflow integration

Reuses the existing `IWorkflowService` port/`HttpWorkflowService` implementation already registered for
Purchase. `SubmitGoodsReceiptCommandHandler` calls
`StartApprovalAsync("GoodsReceiptApproval", "Purchase.GoodsReceipt", ...)`.
`GoodsReceiptWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` is the only place
`MarkReceived()`/`Cancel()` (via workflow rejection) are invoked from an outcome — structurally the same
shape as `PurchaseOrderWorkflowOutcomeHandler`, extended with the Inventory-posting loop described above
before the terminal state transition is applied.

## Module boundary confirmation

- Purchase -> PurchaseOrder: same-module/same-schema plain `Guid` read via the existing
  `IPurchaseOrderRepository` — not a boundary crossing.
- Purchase -> MasterData.Warehouse: reuses the existing `IWarehouseValidationService` unchanged.
- Purchase -> Inventory: **HTTP/public API only**, via the new Purchase-owned `IInventoryPostingService`/
  `HttpInventoryPostingService` — no repository, no DbContext, no shared library reference to Inventory's own
  projects, satisfying this task's own explicit "Purchase must never directly modify inventory tables" /
  "Purchase must consume Inventory through application interfaces" rules structurally, not just by
  convention.
- Purchase -> Attachment: HTTP/public API only, `EntityType = "Purchase.GoodsReceipt"` (new reservation, not
  pre-proven ahead of time — needs the same kind of follow-up `[Theory]` case Supplier Quotation's own
  EntityType needed).
- Purchase -> Workflow: existing `IWorkflowService` port reused unchanged.
- No cross-aggregate transaction: Create/Submit/Cancel is a single `GoodsReceipt` aggregate save; the
  remaining-quantity check reads (never writes) `GoodsReceiptLine` rows via a read-store query, and Inventory
  posting happens entirely outside any Purchase-side database transaction (a sequence of awaited HTTP calls,
  each independently idempotent on Inventory's own side).

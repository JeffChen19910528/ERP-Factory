# Use Case Specification

Version: 1.0

Module: Purchase

UseCase: Purchase Return

Priority: High

Type: Transactional Document (Inventory-posting)

Aggregate Roots:

PurchaseReturn

---

# Business Goal

Let a Receiver/Purchase Officer send goods back to a Supplier after they have already been received — wrong
item, damaged on arrival, quality failure, over-shipment — and, once authorized, post that departure as a
real stock decrease through Inventory's Stock Ledger Foundation. This is the closing transaction of Phase
4's transactional core: `Purchase Request → RFQ → Supplier Quotation → Purchase Order → Goods Receipt →
Purchase Return`. A Purchase Return is exclusively sourced from a **Received** Goods Receipt — there is no
manual/standalone path, the same simplicity Goods Receipt itself established one document up the chain.
Like Goods Receipt, this feature supports **Partial Return** (returning less than a received line's full
quantity) and **Multiple Returns** (more than one Purchase Return posted against the same Goods Receipt over
time), tracking remaining returnable quantity per line.

Unlike every prior Purchase document, this feature's own workflow separates **authorization** from
**physical execution**: `Approved` (a Purchase Manager has authorized the return) and `Returned` (the goods
have actually left the warehouse and stock has been decremented) are two distinct, independently observable
statuses, not fused into one terminal state the way Goods Receipt's own `Received` collapses Workflow
approval and Inventory posting together. Approving a return is a decision; physically executing it — the
step that actually calls Inventory — is a separate, explicit action a Receiver takes once the goods are
actually handed to the Supplier/carrier.

---

# Actors

Receiver / Purchase Officer (creates a Purchase Return against a Received Goods Receipt, submits it for
review, completes it once goods have physically left, cancels it)

Purchase Manager (approval participant only, mediated entirely by the Workflow module)

Inventory (system-of-record consumer — every completed Purchase Return posts one `InventoryTransaction`
Issue per line through `IInventoryPostingService`; Purchase Return never touches an Inventory table directly)

System (raises domain events consumed by Notification; applies the Workflow module's own outcome)

API Integration

---

# Preconditions

User authenticated, belongs to Company, holds the relevant `Purchase.PurchaseReturn.*` permission.

The referenced `GoodsReceipt` exists, belongs to the same Company, and its `Status` is `Received` (a Draft,
Submitted, or Cancelled Goods Receipt has nothing real to return — stock was never posted).

Every requested line's `SourceGoodsReceiptLineId` belongs to that Goods Receipt's own `Lines`.

---

# Input (Create)

Company

GoodsReceiptId (must reference a Received Goods Receipt in the same Company)

ReturnReason (required — free-form string; no Return Reason master-data/taxonomy module exists yet, the same
category of gap as `PurchaseOrder.Incoterms`)

ReturnDate

Remark (optional)

Lines: one or more (SourceGoodsReceiptLineId, Quantity) pairs:

- `SourceGoodsReceiptLineId` must belong to the referenced Goods Receipt; `ProductId`, `WarehouseId`,
  `LotNumber`, and `BatchNumber` are all **copied from that line, never re-entered or re-selected** — a
  return departs from wherever the goods were actually received into, not an independently chosen location
  (unlike Goods Receipt's own Warehouse Selection, which genuinely varies the destination on arrival; a
  return has no equivalent choice to make).
- `Quantity` must not exceed that Goods Receipt line's own remaining returnable quantity (see "Partial
  Return, Multiple Returns, and Remaining Returnable Quantity" below).

`SupplierId` and `PurchaseOrderId` are **not** Create inputs — both are resolved server-side (`SupplierId`
from the Purchase Order the Goods Receipt itself points to; `PurchaseOrderId` copied from the Goods
Receipt), satisfying "integrate with Purchase Order/Supplier" without asking the caller to re-supply facts
already established upstream.

---

# Business Rules

## Numbering

`Code` is generated in-module (`IPurchaseReturnNumberGenerator`, a company-scoped
`PurchaseReturnNumberSequence` table), the same corrected pattern every prior auto-numbered Purchase document
establishes. Format: `RET-{CompanySequence:D6}` (not `PR-`, to avoid visual confusion with Purchase
Request's own unrelated, differently-sourced `Code`).

## Sourcing from Goods Receipt

The referenced `GoodsReceipt` must exist, belong to the same Company, and have `Status == Received` —
rejected otherwise (`PURCHASE_RETURN_SOURCE_RECEIPT_NOT_RECEIVED`). Every line's
`SourceGoodsReceiptLineId` must belong to that Goods Receipt's own `Lines`
(`PURCHASE_RETURN_LINE_NOT_ON_SOURCE_RECEIPT` otherwise). `SupplierId` is resolved by loading the Goods
Receipt's own `PurchaseOrderId` and reading that Purchase Order's `SupplierId` — a two-hop, same-module
read (`GoodsReceipt → PurchaseOrder → SupplierId`), never a third independent input.

## Partial Return, Multiple Returns, and Remaining Returnable Quantity

A Goods Receipt line's **remaining returnable quantity** = its own received `Quantity` minus the sum of
`Quantity` across every **non-Cancelled** Purchase Return line referencing it. Computed at read/validation
time via `IPurchaseReturnSearchReadStore.GetReturnedQuantityAsync` — **never stored on or synced back to
`GoodsReceipt`/`GoodsReceiptLine`** (one-aggregate-one-transaction, `module-boundary-standard.md`'s
Aggregate Rule) — the same pattern Goods Receipt itself applies against Purchase Order, and Purchase Order
applies against Supplier Quotation, one level further down the document chain each time. More than one
Purchase Return may reference the same Goods Receipt (**Multiple Returns**) as long as returnable quantity
remains; a single Purchase Return may cover less than a line's full received quantity (**Partial Return**).
Requesting a `Quantity` exceeding the current remaining returnable amount is rejected
(`PURCHASE_RETURN_QUANTITY_EXCEEDS_REMAINING`). A **Cancelled** Purchase Return's lines are excluded from the
remaining-returnable sum entirely, releasing whatever quantity it had claimed.

## Status Lifecycle

```
Draft -> Submitted -> Approved -> Returned
                    -> Cancelled
Draft/Submitted/Approved -> Cancelled
```

- **Draft**: being assembled — header/lines editable.
- **Submitted**: starts a real Workflow approval instance
  (`IWorkflowService.StartApprovalAsync("PurchaseReturnApproval", "Purchase.PurchaseReturn", ...)`),
  identical shape to every prior Purchase document's own Submit.
- **Approved**: applied exclusively by `PurchaseReturnWorkflowOutcomeHandler` reacting to a final
  `ApprovalOutcomeAnnounced` — **and only that**; unlike Goods Receipt's own outcome handler, this one does
  **not** call Inventory or transition further. Approval is purely an authorization decision recorded as its
  own observable status; the physical act of handing goods back to the Supplier (and the resulting stock
  decrease) has not happened yet.
- **Returned**: reached only via a distinct, explicit `CompletePurchaseReturnCommand` (`Approved`-only
  guard), never automatically from the Workflow outcome. This command calls
  `IInventoryPostingService.PostIssueAsync` once per `PurchaseReturnLine` (see "Inventory Posting" below),
  and only after every line succeeds does it call `MarkReturned()`. This mirrors the same "post everything,
  then flip status" ordering Goods Receipt's own outcome handler uses, just triggered by a dedicated command
  instead of the Workflow outcome directly, because the real-world action this state represents (goods
  actually leaving the building) is not simultaneous with the approval decision.
- **Cancelled**: available directly from `Draft`/`Submitted`/**`Approved`** (mirrors Purchase Order's own
  Cancel-through-Approved reasoning — a Return may still be called off after authorization, as long as it
  has not yet been physically executed) — **never** once `Returned`, since stock has already been decreased
  at that point; correcting a wrong return would need a fresh Goods Receipt against the same Purchase Order,
  out of scope here. A final Rejected Workflow outcome also transitions straight to `Cancelled` (no separate
  Rejected status, the same reasoning Goods Receipt's own status set already applies).

## Inventory Posting (Issue)

`CompletePurchaseReturnCommandHandler` calls `IInventoryPostingService.PostIssueAsync` **once per
`PurchaseReturnLine`**, not once per document — the same "per-line, not per-document" reasoning Goods
Receipt's own Inventory Posting section documents, since two lines can share a `(ProductId, WarehouseId)`
with different lots and Inventory's own idempotency key is `(ReferenceType, ReferenceId, ProductId,
WarehouseId)`. Uses `ReferenceType = "Purchase.PurchaseReturnLine"` and `ReferenceId = <that
PurchaseReturnLine's own Id>`. Only after every line's Issue posting succeeds does the handler call
`MarkReturned()` and save; if any call fails partway, the exception propagates, no status change is
persisted, and the lines that already posted remain posted (idempotent), so a later retry only re-attempts
the failed line — identical accepted "at-least-once, idempotent per-line" shape to Goods Receipt's own
Inventory Posting section.

**This feature requires Inventory's `PostIssueAsync` to be a real, working posting path** — Phase 4.5
originally shipped it as an interface-only placeholder (`NotSupportedException`) because no consumer needed
it yet. Activating it is an unavoidable, minimal, direct prerequisite of "Return shall create Inventory
Issue transactions" (this task's own explicit requirement) — see "Architecture Notes" below for exactly what
changes in Inventory and why this does not count as scope creep beyond "implement ONLY Purchase Return."

## Warehouse, Product, Lot, Batch

All four are **copied from the source Goods Receipt line**, never independently supplied — see "Input
(Create)" above. This satisfies "support Warehouse" as a required, always-populated field without inventing
a re-selection step that has no real-world equivalent for a return.

## Return Reason

A required, free-form string per Purchase Return (header-level, not per-line — one return typically has one
underlying reason, e.g. "damaged in transit," even if it spans several product lines). No Return Reason
Code/taxonomy module exists yet; same category of gap as every prior free-form field in this module.

---

# Constraints

No manual/standalone Purchase Return — every Purchase Return traces back to exactly one Received Goods
Receipt.

No Revision — mirrors Goods Receipt's own constraint; a mistaken Draft/Submitted/Approved return can only be
Cancelled and re-created (never once `Returned`).

No partial Inventory rollback if `CompletePurchaseReturnCommand` fails partway — same accepted "idempotent
per-line retry" shape Goods Receipt already documents, not a distributed transaction.

Activating Inventory's `PostIssueAsync` is scoped to exactly what this feature needs (idempotent Issue
posting via the existing `StockItem.AdjustOnHand`) — no Lot/Batch/Serial-specific Issue logic, no
partial-lot-selection/FIFO-FEFO-at-issue-time algorithm (the Purchase Return caller already knows exactly
which lot to decrease, copied from the original Receipt) is introduced.

---

# Dependencies

Goods Receipt (`GoodsReceipt`/`GoodsReceiptLine` aggregates, `Received` status) — completed 2026-07-16.

Purchase Order (`PurchaseOrder.SupplierId`) — completed 2026-07-15; read via the same-module
`IPurchaseOrderRepository`, reached through the Goods Receipt's own `PurchaseOrderId`.

Inventory Stock Ledger Foundation (`IInventoryPostingService.PostIssueAsync`,
`POST /api/v1/inventory/transactions/issues`) — Phase 4.5 (2026-07-16), **activated from placeholder to a
real implementation as part of this feature** (see "Architecture Notes"). Purchase's own local
`IInventoryPostingService` HTTP port (already built for Goods Receipt's own Receipt posting) gains a second
method, `PostIssueAsync`.

Attachment Foundation (`Purchase.PurchaseReturn` EntityType) — existing (Phase 3.5), not pre-reserved ahead
of this feature — needs the same kind of follow-up `[Theory]` case Goods Receipt's/Supplier Quotation's own
EntityType already needed.

Notification, Workflow, Audit modules — existing.

---

# Workflow

Submit starts a real Workflow approval instance (`"PurchaseReturnApproval"`). A final Approved outcome
transitions to `Approved` only (no Inventory action here); a final Rejected outcome transitions to
`Cancelled`. Neither transition is ever a direct API call. `Returned` is reached only via
`CompletePurchaseReturnCommand`, a direct, permission-gated action distinct from the Workflow outcome.

---

# Permission Matrix

No Permission section was given verbatim for this feature (unlike prior sprints); the following follows the
platform's established per-action-granularity convention exactly:

| Action | Permission |
| --- | --- |
| Create | `Purchase.PurchaseReturn.Create` |
| Read / Search | `Purchase.PurchaseReturn.Read` |
| Submit | `Purchase.PurchaseReturn.Submit` |
| Complete (post to Inventory, Approved -> Returned) | `Purchase.PurchaseReturn.Complete` |
| Cancel | `Purchase.PurchaseReturn.Cancel` |

No `Approve`/`Reject` permission — gated by Workflow's own permission model, identical to every prior
Purchase document.

---

# Required Data

`PurchaseReturn`: Id, TenantId, CompanyId, Code, GoodsReceiptId, PurchaseOrderId, SupplierId, ReturnReason,
ReturnDate, Remark, Status, WorkflowInstanceId (nullable), CreatedAt/By, UpdatedAt/By, DeletedAt/By,
RowVersion.

`PurchaseReturnLine` (owned): Id, PurchaseReturnId, SourceGoodsReceiptLineId, ProductId, WarehouseId,
Quantity, LotNumber (nullable), BatchNumber (nullable), Remark (nullable).

---

# API Candidates

`POST /api/v1/purchase/purchase-returns` (create from a Received Goods Receipt)

`POST /api/v1/purchase/purchase-returns/{id}/submit`

`POST /api/v1/purchase/purchase-returns/{id}/complete` (Approved -> Returned, posts Inventory Issue per line)

`POST /api/v1/purchase/purchase-returns/{id}/cancel`

`GET /api/v1/purchase/purchase-returns/{id}`

`GET /api/v1/purchase/purchase-returns` (search — filterable by `goodsReceiptId`/`status`)

`GET /api/v1/purchase/goods-receipts/{id}/remaining-return-lines` (per-line remaining-returnable-quantity
view, nested under the owning Goods Receipt's own route prefix, mirroring Goods Receipt's own
remaining-lines endpoint nested under Purchase Order)

---

# Database Candidates

`purchase` schema (existing), new tables: `PurchaseReturn`, `PurchaseReturnLine`,
`PurchaseReturnNumberSequence`.

Unique index on `(CompanyId, Code)`. Indexes on `TenantId`, `GoodsReceiptId`, `PurchaseOrderId`, `SupplierId`,
`Status`, `WorkflowInstanceId`. `PurchaseReturnLine` indexed on `SourceGoodsReceiptLineId` (the
remaining-returnable sum query's own access path).

---

# Acceptance Criteria

A Receiver can create a Purchase Return against a Received Goods Receipt, with one or more lines each
referencing one of that receipt's own lines and returning no more than its remaining returnable quantity;
Product/Warehouse/Lot/Batch are copied, Supplier/Purchase Order resolved server-side.

Creating a Purchase Return against a Goods Receipt that is not Received is rejected with a specific error.

Raising a second Purchase Return against the same Goods Receipt line for its remaining quantity succeeds
(Multiple Returns/Partial Return); raising one that exceeds the remaining quantity is rejected.

A Receiver can Submit a Draft Purchase Return, starting a Workflow approval instance; a final Approved
outcome transitions it to Approved (no Inventory action yet); a final Rejected outcome transitions it to
Cancelled.

A Receiver can Complete an Approved Purchase Return, posting one Inventory Issue transaction per line and
transitioning it to Returned.

A Receiver can Cancel a Draft, Submitted, or Approved Purchase Return (never a Returned one), releasing any
quantity it had claimed back to the source Goods Receipt line's remaining pool.

Every endpoint enforces its documented permission policy.

Purchase Return documents (return authorization, carrier receipt) can be uploaded/downloaded via Attachment
Foundation using `EntityType = "Purchase.PurchaseReturn"`.

---

# Edge Cases

Two Purchase Returns raised against the same Goods Receipt line, together consuming exactly its full
received quantity — the second consumes the last unit of remaining quantity and succeeds; a third attempt
against the now-zero remainder is rejected.

A Purchase Return is Cancelled after Approval but before Completion — its lines are immediately excluded
from their source receipt line's remaining-returnable sum, freeing that quantity for a future return.

`CompletePurchaseReturnCommand` fails partway through a multi-line return's Inventory posting — the Purchase
Return remains `Approved` (not `Returned`); the lines that already posted are not re-posted on retry
(idempotent); only the failed line is retried.

Attempting to Complete a Purchase Return that is not `Approved` — rejected.

Attempting to Cancel a `Returned` Purchase Return — rejected; stock has already left, out of scope to
reverse here.

---

# Unit Test

`PurchaseReturn` lifecycle guard clauses: Create (requires >=1 line, quantity > 0 per line, `ReturnReason`
required), Submit (Draft-only), Approve-via-workflow (Submitted-only), `MarkReturned` (Approved-only), Cancel
(Draft/Submitted/Approved-only).

Remaining-returnable-quantity computation: sums correctly across multiple non-Cancelled Purchase Returns
referencing the same Goods Receipt line, excludes Cancelled returns, rejects a `Quantity` exceeding the
remaining amount.

---

# Integration Test

`PurchaseReturn` repository round-trip (owned `PurchaseReturnLine` collection, RowVersion concurrency
conflict).

End-to-end: Create against a Received Goods Receipt -> Submit -> Workflow announces a final Approved outcome
(status Approved, no Inventory call yet) -> Complete -> Inventory Issue posted once per line with distinct
`ReferenceId`s -> Returned -> notified.

End-to-end: Create a first return for part of a Goods Receipt line's quantity -> Create a second return for
the remaining quantity -> succeeds; a third attempt against the now-zero remainder is rejected.

End-to-end: Submit -> Workflow announces a final Rejected outcome -> Cancelled, no Inventory action.

A `CompletePurchaseReturnCommand` whose Inventory posting fails partway leaves the Purchase Return `Approved`,
not `Returned`.

Permission-policy reflection tests for the Purchase Return controller.

Cross-company isolation regression tests on every load-by-id path.

---

# AI Generation

Claude Code must generate

Aggregate (`PurchaseReturn`, owned `PurchaseReturnLine`)

DTOs

CQRS Commands/Queries (including the remaining-returnable-quantity read query)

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

Frontend Pages (List/Detail/Create, embedding `AttachmentPanel.vue`, an explicit Complete action)

No additional business rule may be invented beyond what is written above.

---

# Architecture Notes

(Solution Architect pass, 2026-07-16 — grounded in `GoodsReceipt.cs`/`CreateGoodsReceiptCommand.cs`/
`GoodsReceiptWorkflowOutcomeHandler.cs`/`GoodsReceiptConfiguration.cs`/`IInventoryPostingService.cs` (Purchase's
own immediately-preceding precedent), Inventory's `InventoryTransaction.cs`/`InventoryPostingService.cs`/
`StockItem.AdjustOnHand`, `module-boundary-standard.md`, `database-standard.md`.)

## Project placement (Purchase)

Sibling aggregate inside the existing `ERP.Modules.Purchase.*` projects, under a new `PurchaseReturns` folder
in each, mirroring `GoodsReceipts`'/`PurchaseOrders`' own folder shape.

## Aggregate shape

`PurchaseReturn` (`CompanyOwnedAggregateRoot<Guid>`, `purchase` schema, table `PurchaseReturn`):

| Property | Type | Notes |
| --- | --- | --- |
| `Code` | `string` (max 50) | generated by `IPurchaseReturnNumberGenerator`, `RET-` prefix |
| `GoodsReceiptId` | `Guid` | same-module/same-schema reference, not a boundary crossing |
| `PurchaseOrderId` | `Guid` | copied from the Goods Receipt at Create, denormalized for direct query convenience |
| `SupplierId` | `Guid` | resolved via the Purchase Order the Goods Receipt points to, at Create time |
| `ReturnReason` | `string` (max 500) | required, free-form |
| `ReturnDate` | `DateOnly` | |
| `Remark` | `string?` (max 1000) | |
| `Status` | `PurchaseReturnStatus` enum | `Draft=0, Submitted=1, Approved=2, Returned=3, Cancelled=4` |
| `WorkflowInstanceId` | `Guid?` | set by `AttachWorkflowInstance` |
| `Lines` | `IReadOnlyCollection<PurchaseReturnLine>` | owned, populated only at Create |

`PurchaseReturnLine` (owned `Entity<Guid>`): `SourceGoodsReceiptLineId` (`Guid`, always required), `ProductId`,
`WarehouseId`, `Quantity` (`decimal(18,6)`), `LotNumber`/`BatchNumber` (`string?`, max 100, copied), `Remark`
(`string?`, max 1000). No pricing fields, same reasoning as `GoodsReceiptLine`.

## Two-step Create validation (mirrors Goods Receipt's own handler exactly, one hop further)

`CreatePurchaseReturnCommandHandler`: loads the `GoodsReceipt` (same-module `IGoodsReceiptRepository`),
guards `Status == Received`, loads the referenced `PurchaseOrder` via `GoodsReceipt.PurchaseOrderId` (same-
module `IPurchaseOrderRepository`) purely to read `SupplierId` (not re-validated — the Purchase Order's own
Approval already proved it), resolves each requested line's `ProductId`/`WarehouseId`/`LotNumber`/
`BatchNumber` from the Goods Receipt's own matching line (never caller-supplied), then calls the new
`IPurchaseReturnSearchReadStore.GetReturnedQuantityAsync` (batched across all requested lines) to reject any
`Quantity` exceeding remaining before ever constructing the aggregate.

## Remaining-returnable-quantity read-store query

`IPurchaseReturnSearchReadStore.GetReturnedQuantityAsync(IReadOnlyCollection<Guid> goodsReceiptLineIds)` — a
plain EF `GroupBy`/`SumAsync` over `PurchaseReturnLine` joined through its owning `PurchaseReturn.Status !=
Cancelled`, identical implementation shape to `GoodsReceiptSearchReadStore.GetReceivedQuantityAsync`.

## Numbering

`IPurchaseReturnNumberGenerator`/`PurchaseReturnNumberGenerator` (Infrastructure), a new
`PurchaseReturnNumberSequence` table, identical Serializable-isolation increment pattern, `RET-` prefix (a
fifth document series alongside `RFQ-`/`SQ-`/`PO-`/`GR-`).

## Workflow integration — Approved is a real, non-terminal, non-Inventory-triggering state

Reuses the existing `IWorkflowService` port. `SubmitPurchaseReturnCommandHandler` calls
`StartApprovalAsync("PurchaseReturnApproval", "Purchase.PurchaseReturn", ...)`.
`PurchaseReturnWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` calls only
`Approve()` (a new, narrower method than Goods Receipt's own `MarkReceived` — it does **not** touch
Inventory) on a final Approved outcome, or `Cancel()` on a final Rejected outcome. This is the one
structural difference from every prior Purchase workflow-outcome handler in this module, driven directly by
the task's own explicit 5-state list.

## CompletePurchaseReturnCommand — the Inventory-posting step, decoupled from the Workflow outcome

`CompletePurchaseReturnCommandHandler` (Approved-only guard) loops `PurchaseReturn.Lines`, calling
`IInventoryPostingService.PostIssueAsync` once per line (`ReferenceType = "Purchase.PurchaseReturnLine"`,
`ReferenceId = line.Id`), then calls `MarkReturned()` only after every call succeeds — structurally
identical to `GoodsReceiptWorkflowOutcomeHandler`'s own posting loop, just invoked from a distinct command
handler instead of a notification handler, because this feature's own state list requires Approved and
Returned to be independently reachable/observable.

## Inventory-side change — activating `PostIssueAsync` (the necessary, minimal Phase 4.5 extension)

This is the one place this feature's implementation reaches outside Purchase's own four projects, and it is
deliberate, minimal, and directly required — not scope creep:

- `InventoryTransaction` (Inventory Domain) gains a second factory, `CreateIssue(...)`, structurally
  identical to the existing `CreateReceipt(...)` (same `Validate` helper reused unchanged) but
  `TransactionType = Issue`, `Direction = Out`.
- `InventoryPostingService.PostIssueAsync` (Inventory Application) is rewritten from its placeholder
  `NotSupportedException` to a real implementation: idempotency check via the existing
  `IInventoryTransactionRepository.GetByReferenceAsync` (already generic across transaction types, no
  change needed there), then `IStockItemRepository.GetByLotAsync` to find the exact lot (already added for
  Receipt's own new-lot-vs-existing-lot decision, reused unchanged here), a new explicit guard
  (`quantity > matchingLot.OnHandQuantity` → `BusinessRuleViolationException
  ("INSUFFICIENT_ON_HAND_FOR_ISSUE", ...)`, thrown before mutating anything, for a clearer error than
  relying solely on `AdjustOnHand`'s own reserved-floor side effect), then
  `matchingLot.AdjustOnHand(-quantity, actorId)` — **the exact same existing `StockItem` domain method
  Receipt's own "existing lot" path already calls, just with a negative delta** — no new `StockItem` domain
  method is introduced. `AdjustOnHand`'s own guard (`newOnHand < ReservedQuantity`) remains a second,
  structural safety net against ever taking on-hand below what is reserved.
- A new `PostGoodsIssueCommand`/Handler (Inventory Application, mirrors `PostGoodsReceiptCommand` exactly)
  and `POST /api/v1/inventory/transactions/issues` endpoint (Inventory Api, reusing the existing
  `Inventory.Transaction.Create` permission — the same general "post a transaction" capability, not a new
  permission) expose this to Purchase (and any future consumer) through Inventory's own public REST API —
  never a direct repository/DbContext reference.
- **No change to `PostAdjustmentAsync`** — Stock Adjustment remains exactly as placeholder as before;
  nothing in this feature touches it.

## Module boundary confirmation

- Purchase -> GoodsReceipt: same-module/same-schema plain `Guid` read via the existing
  `IGoodsReceiptRepository` — not a boundary crossing.
- Purchase -> PurchaseOrder: same-module/same-schema plain `Guid` read via the existing
  `IPurchaseOrderRepository` (only to resolve `SupplierId`) — not a boundary crossing.
- Purchase -> Inventory: **HTTP/public API only**, via the existing Purchase-owned
  `IInventoryPostingService`/`HttpInventoryPostingService`, now with a second method (`PostIssueAsync`)
  calling Inventory's new `/issues` endpoint — no repository, no DbContext, no shared library reference.
- Purchase -> Attachment: HTTP/public API only, `EntityType = "Purchase.PurchaseReturn"` (new reservation,
  needs a follow-up `[Theory]` case).
- Purchase -> Workflow: existing `IWorkflowService` port reused unchanged.
- No cross-aggregate transaction: Create/Submit/Cancel/Complete each save a single `PurchaseReturn`
  aggregate; the remaining-returnable check reads (never writes) `PurchaseReturnLine` rows via a read-store
  query; Inventory posting happens entirely outside any Purchase-side database transaction.

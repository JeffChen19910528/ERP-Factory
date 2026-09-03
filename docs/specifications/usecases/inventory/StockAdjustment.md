# Stock Adjustment

## Business Goal

Give Warehouse staff a controlled, auditable way to correct an on-hand stock balance for a reason other than
a planned Cycle Count - damage, expiry write-off, found stock, data-entry correction on a prior manual
transaction, or any other ad-hoc discrepancy - without ever writing to `StockItem` directly. This is the
general-purpose, ad-hoc counterpart to Cycle Count's own narrower "Adjustment Proposal": Cycle Count only
ever proposes an adjustment as the *conclusion of a counting exercise* (one Task, one implied adjustment,
bounded by that Task's own Variance); Stock Adjustment is a **standalone document** a user can raise at any
time, for any Product/Warehouse/Lot, with its own multi-line shape, its own Reason, and (optionally) a
Reference Document pointing at whatever prompted it - including, but not limited to, a Cycle Count Plan.
Both features end at the exact same place: one call to `IInventoryPostingService.PostAdjustmentAsync` per
line - this document does not reimplement or duplicate that posting logic, it is this method's second
consumer.

## Actors

- **Warehouse Staff** - raises an Adjustment Request, submits it for approval.
- **Warehouse Supervisor** - reviews a Submitted request through the Workflow approval instance (Approve /
  Reject, never a direct endpoint).
- **System (Workflow module)** - announces the final approval outcome via `ApprovalOutcomeAnnounced`.
- **System (Inventory Posting Service)** - the only component ever allowed to change `StockItem.OnHandQuantity`
  as a result of a Stock Adjustment.

## Preconditions

- The Warehouse being adjusted must already exist (`IWarehouseValidationService`).
- Every Product listed must already exist (`IProductValidationService`).
- The Inventory Stock Ledger Foundation and `IInventoryPostingService.PostAdjustmentAsync` already exist
  (Phase 4.5 / Cycle Count sprint) - this feature's entire "Adjustment Posting" requirement is satisfied by
  calling that existing method, not by writing a new one.

## Input

- Reason (required, free text - "why", e.g. "Damaged in warehouse", "Found during unplanned check", "Expiry
  write-off").
- Reference Document Type / Reference Document Id (both optional - what prompted this adjustment, e.g.
  `"Inventory.CycleCountPlan"` + a Plan Id, or left blank for a purely ad-hoc correction).
- Remarks (optional).
- One or more lines, each: Product, Warehouse, optional Lot Number, optional Batch Number, Direction
  (Positive/Negative), Quantity, optional per-line Remark.

## Business Rules

1. **StockAdjustment** is the aggregate root (`Domain/StockAdjustments/`), owning a collection of
   **StockAdjustmentLine** entities - one per (Product, Warehouse, Lot) correction requested. A request
   cannot be created with zero lines.
2. **Positive Adjustment / Negative Adjustment** is a per-line `StockAdjustmentDirection` (`In`/`Out`),
   reusing the exact same `InventoryTransactionDirection`-shaped vocabulary Cycle Count/Inventory Transaction
   already use - never a signed-quantity convention (never a boolean flag either, per
   `docs/standards/database-standard.md`).
3. **Adjustment Reason** is a required header-level field (`Reason`) - every request must state why, distinct
   from the optional per-line `Remark` (free-form detail on one specific line).
4. **Reference Document** is optional and untyped at the domain level - `ReferenceDocumentType` (string?) and
   `ReferenceDocumentId` (Guid?) are captured as plain descriptive fields, not a foreign key or a validated
   cross-aggregate reference (this document does not verify the referenced record exists - it is contextual
   metadata for the approver/auditor, mirroring how `InventoryTransaction.ReferenceType`/`ReferenceId` are
   themselves untyped strings, not enforced foreign keys, elsewhere in this same module). A Cycle Count Plan
   Id may be passed here by a future integration (or manually today) to link a Stock Adjustment back to the
   counting exercise that prompted it - this is documentation, not enforcement.
5. **Approval Workflow**: Submit starts a Workflow approval instance exactly like every other document in
   this platform; there is no direct Approve/Reject endpoint. A final Approved outcome only records the
   authorization decision (`Approve()`) - it never touches Inventory. A final Rejected outcome transitions
   straight to Cancelled (no separate Rejected status, the same convention every workflow-outcome handler in
   this platform already follows).
6. **Adjustment Posting** happens only via the distinct, explicit **Complete** action (mirrors
   `CompleteCycleCountPlanCommand`/`CompletePurchaseReturnCommand` exactly) - for every line, calls
   `IInventoryPostingService.PostAdjustmentAsync` with that line's own Direction/Quantity/Lot, using the
   line's own Id as the posting `ReferenceId` (never the header's Id - the same "one call per line, not per
   document" idempotency-key reasoning already established for Goods Receipt/Purchase Return/Cycle Count,
   since two lines can share Product+Warehouse with different lots). Only after every line has posted
   successfully does the request transition to Completed.
7. **No direct modification of stock balances**: no command handler in this feature ever loads or mutates a
   `StockItem`. Because Stock Adjustment lives inside the Inventory module itself (like Cycle Count, unlike
   Purchase), it calls Inventory's own existing `IInventoryPostingService` directly via dependency injection -
   no new port, no HTTP hop, and critically, **no change whatsoever** to `IInventoryPostingService`,
   `PostAdjustmentRequest`, or `InventoryTransaction.CreateAdjustment` - all three were already built and
   fully activated in the Cycle Count sprint and are reused completely unchanged here.
8. **Status Lifecycle**: Draft -> Submitted -> Approved -> Completed, with Cancel available from Draft,
   Submitted, or Approved (never once Completed, since stock has already been adjusted at that point) -
   identical shape and reasoning to `CycleCountPlanStatus`.
9. **Attachment** support (`EntityType = "Inventory.StockAdjustment"`).

## Constraints

- A request's lines are fixed at Create time - there is no "add a line to an existing request" operation,
  mirroring the "no incremental line mutation after Create" convention established across every prior
  document in this platform (RFQ/Supplier Quotation/Purchase Order/Goods Receipt/Purchase Return/Cycle
  Count).
- Quantity per line must be strictly positive (the sign is carried by Direction, never by a negative
  Quantity).
- `ReferenceDocumentType`/`ReferenceDocumentId` are never validated against the referenced module - this is a
  deliberate scope limitation (see Business Rule 4), not an oversight.

## Dependencies

- Inventory Stock Ledger Foundation / `IInventoryPostingService.PostAdjustmentAsync` (already built and
  activated - Phase 4.5 + Cycle Count sprint).
- Warehouse module (`IWarehouseValidationService`).
- Product module (`IProductValidationService`).
- Attachment Foundation (`EntityType "Inventory.StockAdjustment"`).
- Workflow module (`IWorkflowService`, `ApprovalOutcomeAnnounced`) - Inventory's own local port, already
  built for Cycle Count, reused unchanged here (same `HttpWorkflowService`, same named `HttpClient`
  registration).
- Audit (every command is `IAuditableCommand`).
- Notification (on Completed and Cancelled, addressed to the request's own `RequestedBy` actor - mirrors
  Cycle Count's own `PlannedBy` pattern).
- Cycle Count - integrated only as an optional, unvalidated Reference Document (Business Rule 4); no code
  dependency in either direction.

## Workflow

```
Draft --Submit--> Submitted --(Workflow Approved, final)--> Approved --Complete--> Completed
  |                    |
  |                    +--(Workflow Rejected, final)--> Cancelled
  +--Cancel--> Cancelled
Submitted --Cancel--> Cancelled
Approved --Cancel--> Cancelled
```

## Permission Matrix

| Permission | Draft | Submitted | Approved | Completed | Cancelled |
|---|---|---|---|---|---|
| `Inventory.StockAdjustment.Create` | Warehouse Staff | - | - | - | - |
| `Inventory.StockAdjustment.Read` | All roles | All roles | All roles | All roles | All roles |
| `Inventory.StockAdjustment.Submit` | Warehouse Staff | - | - | - | - |
| `Inventory.StockAdjustment.Complete` | - | - | Warehouse Supervisor | - | - |
| `Inventory.StockAdjustment.Cancel` | Warehouse Staff/Supervisor | Warehouse Supervisor | Warehouse Supervisor | - | - |

## Required Data

StockAdjustment: Id, TenantId, CompanyId, Code, Reason, ReferenceDocumentType, ReferenceDocumentId,
RequestedBy, RequestedByName, Remark, Status, WorkflowInstanceId, CreatedAt/By, UpdatedAt/By, DeletedAt/By,
RowVersion.

StockAdjustmentLine (owned): Id, StockAdjustmentId, ProductId, WarehouseId, LotNumber, BatchNumber,
Direction, Quantity, Remark.

## API Candidates

- `POST /api/v1/inventory/stock-adjustments`
- `GET /api/v1/inventory/stock-adjustments`
- `GET /api/v1/inventory/stock-adjustments/{id}`
- `POST /api/v1/inventory/stock-adjustments/{id}/submit`
- `POST /api/v1/inventory/stock-adjustments/{id}/complete`
- `POST /api/v1/inventory/stock-adjustments/{id}/cancel`

## Database Candidates

`inventory.stock_adjustments`, `inventory.stock_adjustment_lines` (owned table, FK to header, no
cross-module FK).

## Acceptance Criteria

- Given a request with one Positive line (qty 5) and one Negative line (qty 2) on different lots, when
  Approved and then Completed, then exactly 2 Inventory Adjustment transactions are posted (Direction.In and
  Direction.Out respectively) and the request becomes Completed.
- Given a Draft request, when Submit is called, then a Workflow approval instance starts and no Inventory
  call happens.
- Given a request Approved via Workflow, when Complete is called, then `StockItem.OnHandQuantity` changes by
  exactly the requested amount per line (verified against the real `PostAdjustmentAsync`, not a mock).
- Given a request belonging to another Company, when read/submitted/completed by a caller in a different
  Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's first line of
  code).
- Given a Completed request, when Cancel is attempted, then `STOCK_ADJUSTMENT_INVALID_TRANSITION` is thrown.

## Edge Cases

- A Negative Adjustment line referencing a lot with insuffient on-hand: `PostAdjustmentAsync` itself already
  guards this (`INSUFFICIENT_ON_HAND_FOR_ADJUSTMENT`) - Complete fails, no status change is persisted, and
  whatever lines already posted remain posted (idempotent by their own line Id), so a later retry only
  re-attempts the failed line - the same accepted "at-least-once, idempotent per-line" shape
  `CompletePurchaseReturnCommand`/`CompleteCycleCountPlanCommand` already document.
- A Positive Adjustment line for a lot the ledger has never seen: `PostAdjustmentAsync`'s existing
  new-lot-vs-existing-lot branch already handles this (creates a new `StockItem` lot) - no new behavior
  needed here.
- Two lines on the same request targeting the same (Product, Warehouse, Lot): not blocked structurally
  (mirrors Cycle Count's own accepted limitation) - an operational data-entry concern, not one this pass adds
  a uniqueness guard for.

## Unit Test

- `StockAdjustmentTests`: Create guards (no lines, reason required), Submit/Approve/Complete/Cancel
  transition guards, line quantity validation.

## Integration Test

- `StockAdjustmentRepositoryTests`: round-trip with owned lines.
- `StockAdjustmentPermissionTests`: reflection-based policy assertions for all 5 permissions.
- `StockAdjustmentPipelineEndToEndTests`: full lifecycle including a real `PostAdjustmentAsync` call per
  line verified against `StockItem.OnHandQuantity` for both Positive and Negative directions in the same
  request; incomplete-submission is not a concept here (unlike Cycle Count, there is no per-line "counted"
  gate - Submit is available directly from Draft); cross-company isolation.

## AI Generation

Not in scope this pass (no forecasting/anomaly-detection requirement was given for Stock Adjustment).

---

# Architecture Notes

## Project placement

New `StockAdjustments` folder, sibling to `CycleCounts`/`Transactions`/`Reservations`/`Stock`, inside the
existing Inventory module - Domain/Application/Infrastructure/Api.

## Aggregate shape

| StockAdjustment (`CompanyOwnedAggregateRoot<Guid>`, `inventory` schema) | |
|---|---|
| Code | string, `ADJ-` prefix, own Serializable-isolation sequence generator |
| Reason | string, required |
| ReferenceDocumentType / ReferenceDocumentId | string? / Guid? - untyped, unvalidated (Business Rule 4) |
| RequestedBy / RequestedByName | Guid / string - resolved from `ICurrentUserContext` at Create |
| Remark | string? |
| Status | `StockAdjustmentStatus`: Draft=0, Submitted=1, Approved=2, Completed=3, Cancelled=4 |
| WorkflowInstanceId | Guid? |
| Lines | `IReadOnlyCollection<StockAdjustmentLine>` |

| StockAdjustmentLine (owned `Entity<Guid>`) | |
|---|---|
| ProductId | Guid |
| WarehouseId | Guid |
| LotNumber / BatchNumber | string? / string? |
| Direction | `StockAdjustmentDirection`: Positive=0, Negative=1 (mapped to `InventoryTransactionDirection.In`/`Out` only at the posting boundary - kept as this aggregate's own enum rather than reusing Inventory's `InventoryTransactionDirection` directly, so this Domain project does not need to reference the Transactions sub-namespace's vocabulary; the Application-layer `CompleteStockAdjustmentCommandHandler` is the one place that translates between them) |
| Quantity | decimal, > 0 |
| Remark | string? |

## Numbering

`IStockAdjustmentNumberGenerator` / `StockAdjustmentNumberSequence`, identical Serializable-isolation-
transaction shape to `CycleCountNumberSequence`/`PurchaseReturnNumberSequence` (same duplicated-generator
technical debt already carried forward, not resolved here).

## Inventory Posting Service - reused, not modified

Unlike the Cycle Count sprint, this feature requires **zero changes** to `IInventoryPostingService`,
`PostAdjustmentRequest`, `InventoryPostingService.PostAdjustmentAsync`, or
`InventoryTransaction.CreateAdjustment` - all four were already built and fully activated for Cycle Count's
own "Adjustment Proposal" requirement. `CompleteStockAdjustmentCommandHandler` is simply this method's second
call site, proving it was built generally enough (Direction-aware, LotNumber-aware, idempotent by
per-line Id) to serve a second, independently-designed consumer without modification - the intended payoff of
having activated it generally in the first place rather than special-casing it to Cycle Count's own shape.

## CQRS shape

Commands: `CreateStockAdjustmentCommand`, `SubmitStockAdjustmentCommand`, `CompleteStockAdjustmentCommand`,
`CancelStockAdjustmentCommand`. Queries: `GetStockAdjustmentByIdQuery`, `SearchStockAdjustmentsQuery`.

No "physical count" gate exists here (unlike Cycle Count's `RecordPhysicalCount`/`RequestRecount`) - a Stock
Adjustment's lines are already fully specified (Product/Warehouse/Lot/Direction/Quantity) at Create time, so
Submit is available directly from Draft with no intermediate per-line state machine.

## Workflow integration

`StockAdjustmentWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`, `TargetModule =
"Inventory.StockAdjustment"`, `DocumentType = "StockAdjustmentApproval"` - identical shape to
`CycleCountWorkflowOutcomeHandler`, reusing Inventory's existing `IWorkflowService`/`HttpWorkflowService`
(already registered with the named `"Inventory.IWorkflowService"` HttpClient for Cycle Count) completely
unchanged.

## Module boundary confirmation

Warehouse and Product validation reuse the existing Inventory-owned validation ports unchanged.
`IInventoryPostingService` is called directly (same module, no HTTP hop), completely unmodified from its
Cycle Count-activated shape. Attachment/Workflow/Notification reuse existing ports unchanged. No new
cross-module port is introduced by this feature - the only "integration" with Cycle Count is the optional,
unvalidated `ReferenceDocumentType`/`ReferenceDocumentId` metadata pair (Business Rule 4), which is not a
code dependency in either direction.

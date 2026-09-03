# Cycle Count

## Business Goal

Give Warehouse staff a controlled way to periodically verify that the Inventory Stock Ledger's recorded
On-Hand Quantity for a Product/Warehouse/Lot combination matches what is physically on the shelf, and to
correct any discovered variance through a proper approval and posting flow rather than an ad-hoc,
un-audited edit. Cycle Count is the ERP's only currently-implemented path that produces an Inventory
Adjustment (positive or negative) - the "Stock Adjustment" feature named separately in PROGRESS.md's Phase 5
checklist remains a distinct, future, more general capability (e.g. an unplanned, single-line correction with
its own reason code, raised outside any counting exercise) and is explicitly out of scope here. This
document only activates the minimal slice of `IInventoryPostingService.PostAdjustmentAsync` that Cycle
Count's own Adjustment Proposal step requires.

## Actors

- **Warehouse Staff** - creates a Cycle Count Plan, performs the Physical Count against each Task, records a
  Recount if asked to.
- **Warehouse Supervisor** - reviews a Submitted plan through the Workflow approval instance (Approve /
  Reject, exactly like every other Purchase/Inventory document in this platform - never a direct endpoint).
- **System (Workflow module)** - announces the final approval outcome via `ApprovalOutcomeAnnounced`.
- **System (Inventory Posting Service)** - the only component ever allowed to change `StockItem.OnHandQuantity`
  as a result of a Cycle Count.

## Preconditions

- The Warehouse being counted must already exist (Warehouse module, validated via the existing
  `IWarehouseValidationService`).
- Every Product listed in the plan must already exist (`IProductValidationService`).
- The Inventory Stock Ledger Foundation (Phase 4.5) is in place - `StockItem`, `IStockItemRepository`, and
  `IInventoryPostingService` already exist in this same module.

## Input

- Warehouse to count.
- Plan Date.
- Remark (optional).
- A list of items to count, each identified by Product + optional Lot Number + optional Batch Number
  (Lot/Batch remain plain, optional strings on this pass - "Lot (placeholder)" / "Batch (placeholder)" per
  this sprint's scope, exactly as GoodsReceipt/PurchaseReturn already treat them; no first-class Lot/Batch
  aggregate is introduced).
- Per Task, once counting begins: the Counted Quantity.

## Business Rules

1. **Cycle Count Plan** is the aggregate root. It owns a collection of **Cycle Count Task** entities - one
   Task per requested (Product, LotNumber) pair, all scoped to the Plan's single Warehouse. A Plan cannot be
   created with zero Tasks.
2. **System Quantity capture is at Create time, not at count time.** For every requested (Product, LotNumber)
   pair, the Application layer resolves the current On-Hand Quantity by reading the matching `StockItem` (via
   `IStockItemRepository.GetByLotAsync`, the same exact-lot lookup `PostReceiptAsync` already uses) and
   freezes it onto the Task as `SystemQuantity`. A pair with no matching `StockItem` row is valid and simply
   captures `SystemQuantity = 0` (a legitimate cycle-count scenario: verifying that a location believed empty
   really is empty). This is a read-only snapshot - creating a Plan never touches `StockItem`.
3. **Count Sheet** is not a separate persisted aggregate. It is a read projection of a Plan's Tasks, shaped
   for a counter working in the field (Warehouse, Plan Date, and each Task's Product/Lot/Batch identity and
   Status) via a dedicated `GetCountSheetQuery`. This mirrors the established precedent of not inventing a
   redundant aggregate for what is fundamentally a filtered view (e.g. Purchase Order's own "remaining
   quantity" and Goods Receipt's "receipt history" are both read-time projections, never separate aggregates).
4. **Physical Count** is recorded per Task while the owning Plan is Draft. Recording a count is only valid for
   a Task currently `Pending`; it sets `CountedQuantity`, computes `Variance = CountedQuantity - SystemQuantity`
   (positive = surplus found, negative = shortage found, zero = book matches physical), and transitions the
   Task to `Counted`.
5. **Variance Calculation** is always derived at the moment of Physical Count, stored on the Task (never
   recomputed later against a possibly-since-changed `SystemQuantity`, since `SystemQuantity` itself is
   immutable after Create). A Task with `Variance == 0` still counts as validly `Counted` - it simply produces
   no Adjustment Proposal later.
6. **Recount** resets a `Counted` Task back to `Pending`, clearing `CountedQuantity`/`Variance`, and increments
   a `RecountCount` counter (audit trail of how many times a given Task was re-examined). Only available while
   the Plan is Draft - once Submitted, a discrepancy is resolved by rejecting the whole plan through Workflow
   (there is no "Reject to Draft" mechanism anywhere else in this platform either; the Requester creates a new
   Plan if a wholesale redo is needed).
7. **Submit** requires every Task on the Plan to already be `Counted` - a Plan with any `Pending` Task cannot
   be submitted (`CYCLE_COUNT_TASKS_INCOMPLETE`). Submit starts a Workflow approval instance exactly like
   every other document in this platform; there is no direct Approve/Reject endpoint.
8. **Approval** is purely the authorization decision, applied only by `CycleCountWorkflowOutcomeHandler`
   reacting to a final `ApprovalOutcomeAnnounced`. A final Approved outcome calls `Approve()` only - it never
   touches Inventory. A final Rejected outcome calls `Cancel()` (no separate Rejected status, the same
   convention every prior workflow-outcome handler in this platform already follows). This deliberately
   mirrors Purchase Return's own Approved/Returned split, not Goods Receipt's fused Received state, because
   posting an Inventory Adjustment is exactly the kind of consequential physical action Purchase Return's
   precedent already decided deserves its own distinct, explicit completion step.
9. **Adjustment Proposal** is not a separate persisted aggregate either - it is the implicit set of
   non-zero-variance Tasks on an Approved Plan. **Complete** is the distinct action (mirroring
   `CompletePurchaseReturnCommand` exactly) that, for each such Task, calls
   `IInventoryPostingService.PostAdjustmentAsync` with `Direction = In` when `Variance > 0` or `Out` when
   `Variance < 0` and `Quantity = Math.Abs(Variance)`, using the Task's own Id as the posting `ReferenceId`
   (never the Plan's Id - the same "one call per line, not per document" idempotency-key reasoning already
   documented for Goods Receipt/Purchase Return, since two Tasks on the same Plan can share Product+Warehouse
   with different Lots). Tasks with `Variance == 0` are skipped entirely - nothing is posted for a Task that
   confirmed the book was already correct. Only after every non-zero-variance Task has been posted does the
   Plan transition to `Completed`.
10. **Cycle Count shall never modify stock directly.** No command handler in this feature ever loads or
    mutates a `StockItem` for the purpose of changing its quantity - `SystemQuantity` capture is read-only
    (Rule 2), and the only quantity-changing call anywhere in this feature is
    `IInventoryPostingService.PostAdjustmentAsync` from `CompleteCycleCountPlanCommandHandler`. Because Cycle
    Count is itself part of the Inventory module (unlike Purchase's cross-module HTTP-based
    `IInventoryPostingService` port), this feature calls Inventory's own existing Application-layer
    `IInventoryPostingService` directly via dependency injection - no new port, no HTTP hop, no duplicate
    interface copy is introduced.
11. **Cancel** is available from Draft, Submitted, or Approved - never once Completed, since stock has
    already been adjusted at that point (identical reasoning to Purchase Return's own Cancel-through-Approved
    rule).

## Constraints

- A Plan's Tasks are fixed at Create time - there is no "add a Task to an existing Plan" operation. A
  missed item is handled by creating a new Plan (mirrors the "no incremental line mutation after Create"
  convention already established for RFQ/Supplier Quotation/Purchase Order/Goods Receipt/Purchase Return).
- `SystemQuantity` is resolved server-side only - it is never an API caller-supplied input, to prevent a
  counter from fabricating the "expected" baseline.
- Only one open (non-terminal) Plan should exist per (Warehouse, Product, LotNumber) combination at a time in
  well-run practice, but this is a process/operational concern, not a system-enforced constraint this pass -
  no uniqueness check is added, mirroring how this platform generally does not invent enforcement beyond what
  was explicitly requested.

## Dependencies

- Inventory Stock Ledger Foundation (`StockItem`, `IStockItemRepository`, `IInventoryPostingService`,
  `InventoryTransaction`) - Phase 4.5, already complete.
- Warehouse module (`IWarehouseValidationService`).
- Product module (`IProductValidationService`).
- Attachment Foundation (EntityType `"Inventory.CycleCountPlan"`).
- Workflow module (`IWorkflowService`, `ApprovalOutcomeAnnounced`).
- Audit (every command is `IAuditableCommand`).
- Notification (on Completed and Cancelled, addressed to the Plan's own `PlannedBy` actor - see Architecture
  Notes).

## Workflow

```
Draft --Submit--> Submitted --(Workflow Approved, final)--> Approved --Complete--> Completed
  |                    |
  |                    +--(Workflow Rejected, final)--> Cancelled
  +--Cancel--> Cancelled
Submitted --Cancel--> Cancelled
Approved --Cancel--> Cancelled
```

Task-level (within a Draft Plan only):
```
Pending --RecordPhysicalCount--> Counted --RequestRecount--> Pending
```

## Permission Matrix

| Permission | Draft | Submitted | Approved | Completed | Cancelled |
|---|---|---|---|---|---|
| `Inventory.CycleCount.Create` (Create / RecordPhysicalCount / RequestRecount) | Warehouse Staff | - | - | - | - |
| `Inventory.CycleCount.Read` | All roles | All roles | All roles | All roles | All roles |
| `Inventory.CycleCount.Submit` | Warehouse Staff | - | - | - | - |
| `Inventory.CycleCount.Complete` | - | - | Warehouse Supervisor | - | - |
| `Inventory.CycleCount.Cancel` | Warehouse Staff/Supervisor | Warehouse Supervisor | Warehouse Supervisor | - | - |

RecordPhysicalCount and RequestRecount reuse `Inventory.CycleCount.Create` rather than minting two more
narrow permissions - the same "finishing the Draft document" reasoning `GoodsReceipt.RecordInspection`
already applies to `Purchase.GoodsReceipt.Create`.

## Required Data

CycleCountPlan: Id, TenantId, CompanyId, Code, WarehouseId, PlanDate, PlannedBy, PlannedByName, Remark,
Status, WorkflowInstanceId, CreatedAt/By, UpdatedAt/By, DeletedAt/By, RowVersion.

CycleCountTask (owned): Id, CycleCountPlanId, ProductId, LotNumber, BatchNumber, SystemQuantity,
CountedQuantity (nullable), Variance (nullable), Status, RecountCount, Remark.

## API Candidates

- `POST /api/v1/inventory/cycle-count-plans`
- `GET /api/v1/inventory/cycle-count-plans`
- `GET /api/v1/inventory/cycle-count-plans/{id}`
- `GET /api/v1/inventory/cycle-count-plans/{id}/count-sheet`
- `POST /api/v1/inventory/cycle-count-plans/{id}/tasks/{taskId}/count`
- `POST /api/v1/inventory/cycle-count-plans/{id}/tasks/{taskId}/recount`
- `POST /api/v1/inventory/cycle-count-plans/{id}/submit`
- `POST /api/v1/inventory/cycle-count-plans/{id}/complete`
- `POST /api/v1/inventory/cycle-count-plans/{id}/cancel`

## Database Candidates

`inventory.cycle_count_plans`, `inventory.cycle_count_tasks` (owned table, FK to plan, no cross-module FK).

## Acceptance Criteria

- Given a Warehouse with an existing StockItem lot, when a Plan is created listing that (Product, Lot), then
  the Task's SystemQuantity equals that lot's current OnHandQuantity.
- Given a Plan with a Task never counted, when Submit is called, then it fails with
  `CYCLE_COUNT_TASKS_INCOMPLETE`.
- Given a fully-counted Draft Plan, when Submitted and then Approved via Workflow, then Status is Approved
  and no InventoryTransaction has been posted yet.
- Given an Approved Plan with one Task of Variance = +5 and one Task of Variance = 0, when Complete is called,
  then exactly one Inventory Adjustment transaction is posted (for the +5 Task) and the Plan becomes
  Completed.
- Given a Counted Task, when RequestRecount is called, then CountedQuantity/Variance are cleared, Status
  returns to Pending, and RecountCount increments by 1.
- Given a Plan belonging to another Company, when read/submitted/completed by a caller in a different
  Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's first line of
  code - a lesson carried forward from the Phase 4.1 Purchase Security Hotfix, not deferred).

## Edge Cases

- A Task whose Product has since been deactivated: out of scope - Product validation only happens at Create
  time, mirroring every prior feature's own validation-at-create-only convention.
- A Task's `SystemQuantity` becomes stale if other Inventory Transactions post against the same lot between
  Plan creation and Complete (e.g. a concurrent Goods Receipt). This is an accepted, documented limitation
  (the same class of cross-aggregate race already flagged as carried-forward technical debt for
  SQ->PO->GR->PR quantity chains) - not fixed this pass.
- Two Tasks on the same Plan targeting the same (Product, Warehouse, LotNumber): not blocked structurally, but
  would double-count against the same StockItem lot if both post a nonzero-variance Adjustment - an
  operational data-entry concern, not one this pass adds a uniqueness guard for.

## Unit Test

- `CycleCountPlanTests`: Create guards (no lines, code required), Submit guard (all tasks counted),
  Approve/Cancel/Complete transition guards, Task `RecordCount`/`RequestRecount` guard clauses and variance
  math.

## Integration Test

- `CycleCountPlanRepositoryTests`: round-trip with owned Tasks.
- `CycleCountPlanPermissionTests`: reflection-based policy assertions for all 5 permissions.
- `CycleCountPlanPipelineEndToEndTests`: full lifecycle including a real `PostAdjustmentAsync` call verified
  against `StockItem.OnHandQuantity`; a zero-variance Task confirmed to produce no transaction; cross-company
  isolation.
- `InventoryPostingPipelineEndToEndTests` (existing file): new cases exercising `PostAdjustmentAsync` directly
  (new-lot-created-by-positive-adjustment, existing-lot increased, existing-lot decreased,
  insufficient-on-hand guard, idempotency-by-reference).

## AI Generation

Not in scope this pass (no forecasting/anomaly-detection requirement was given for Cycle Count).

---

# Architecture Notes

## Project placement

New `CycleCounts` folder, sibling to `Transactions`/`Reservations`/`Stock`, inside the existing Inventory
module - Domain/Application/Infrastructure/Api, same as every prior sibling feature.

## Aggregate shape

| CycleCountPlan (`CompanyOwnedAggregateRoot<Guid>`, `inventory` schema) | |
|---|---|
| Code | string, `CC-` prefix, serializable-isolation sequence generator (own copy, mirrors the 5 existing Purchase generators) |
| WarehouseId | Guid |
| PlanDate | DateOnly |
| PlannedBy / PlannedByName | Guid / string - the internal actor who created the plan, resolved from `ICurrentUserContext`; gives Notification a recipient the way `ReceiverName`/`BuyerName` do elsewhere |
| Remark | string? |
| Status | `CycleCountPlanStatus`: Draft=0, Submitted=1, Approved=2, Completed=3, Cancelled=4 |
| WorkflowInstanceId | Guid? |
| Lines (Tasks) | `IReadOnlyCollection<CycleCountTask>` |

| CycleCountTask (owned `Entity<Guid>`) | |
|---|---|
| ProductId | Guid |
| LotNumber / BatchNumber | string? / string? |
| SystemQuantity | decimal, frozen at Create |
| CountedQuantity | decimal? |
| Variance | decimal? |
| Status | `CycleCountTaskStatus`: Pending=0, Counted=1 |
| RecountCount | int |
| Remark | string? |

No separate `InProgress` Task/Plan status is introduced - counting happens while the Plan is Draft, the same
way `GoodsReceipt.RecordInspection` happens while Draft, avoiding an unrequested extra state.

## Numbering

`ICycleCountNumberGenerator` / `CycleCountNumberSequence`, identical Serializable-isolation-transaction shape
to `GoodsReceiptNumberGenerator`/`PurchaseReturnNumberGenerator` (flagged as the same duplicated-generator
technical debt already carried forward from the Purchase Module Acceptance Review - not resolved here,
out of scope).

## Inventory Posting Service activation (PostAdjustmentAsync)

`PostAdjustmentRequest` gains a `LotNumber` field (it did not need one as a placeholder, but a real
implementation must know which lot to adjust, mirroring `PostIssueRequest`'s own `LotNumber` field added
during its activation). `InventoryTransaction` gains a `CreateAdjustment` factory (mirrors `CreateReceipt`/
`CreateIssue` exactly, `TransactionType = Adjustment`, `Direction` caller-supplied rather than fixed).
`InventoryPostingService.PostAdjustmentAsync`:

- Idempotent by the existing `(ReferenceType, ReferenceId, ProductId, WarehouseId)` key, same as Receipt/Issue.
- `Direction.In`: if a matching lot exists, `StockItem.AdjustOnHand(+quantity)`; if not, `StockItem.Receive(...)`
  creates it (a Cycle Count can discover stock in a lot the ledger never knew about - the same "new lot"
  branch `PostReceiptAsync` already has, reused unchanged).
- `Direction.Out`: requires a matching lot (`STOCK_LOT_NOT_FOUND` if absent) and `quantity <= OnHandQuantity`
  (`INSUFFICIENT_ON_HAND_FOR_ADJUSTMENT` otherwise), then `StockItem.AdjustOnHand(-quantity)` - the same
  guard shape `PostIssueAsync` already established.
- No new `StockItem` domain method is introduced; `Receive`/`AdjustOnHand` are reused completely unchanged,
  continuing the precedent set by both prior activations.

## CQRS shape

Commands: `CreateCycleCountPlanCommand`, `RecordPhysicalCountCommand`, `RequestCycleCountTaskRecountCommand`,
`SubmitCycleCountPlanCommand`, `CompleteCycleCountPlanCommand`, `CancelCycleCountPlanCommand`.
Queries: `GetCycleCountPlanByIdQuery`, `SearchCycleCountPlansQuery`, `GetCountSheetQuery`.

`CreateCycleCountPlanCommandHandler` is the one handler that reads `IStockItemRepository` directly (same
module, not a boundary crossing) to resolve each Task's `SystemQuantity` before calling
`CycleCountPlan.Create` - this is the read-only exception to Rule 10, not a violation of it.

## Workflow integration

`CycleCountWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`, `TargetModule =
"Inventory.CycleCount"`, `DocumentType = "CycleCountApproval"` - identical shape to
`PurchaseReturnWorkflowOutcomeHandler` (Approved -> `Approve()` only, Rejected -> `Cancel()`, physical
execution deferred to the distinct `CompleteCycleCountPlanCommand`).

## Module boundary confirmation

Warehouse and Product validation reuse the existing Inventory-owned validation ports unchanged (already
built for Reservation/Stock). `IInventoryPostingService` here is Inventory's own real Application-layer
interface, called directly - never the cross-module HTTP-based duplicate pattern Purchase uses, since Cycle
Count lives inside Inventory itself. Attachment/Workflow/Notification reuse existing ports unchanged. No new
cross-module port is introduced by this feature.

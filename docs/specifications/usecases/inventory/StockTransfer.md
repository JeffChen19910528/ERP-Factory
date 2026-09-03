# Stock Transfer

## Business Goal

Give Warehouse staff a controlled, auditable way to move stock from one Warehouse to another - the third and
final Inventory-owned document to reuse `IInventoryPostingService`, alongside Cycle Count's "Adjustment
Proposal" and the standalone Stock Adjustment feature. Unlike either of those (which each post exactly one
kind of transaction per line), a Stock Transfer line always produces **two** transactions - a Goods Issue at
the source Warehouse and a Goods Receipt at the destination Warehouse - because a transfer is not a
correction to a balance, it is stock physically leaving one location and arriving at another.

## Actors

- **Warehouse Staff** - raises a Transfer Request, submits it for approval.
- **Warehouse Supervisor** - reviews a Submitted request through the Workflow approval instance (Approve /
  Reject, never a direct endpoint).
- **System (Workflow module)** - announces the final approval outcome via `ApprovalOutcomeAnnounced`.
- **System (Inventory Posting Service)** - the only component ever allowed to change `StockItem.OnHandQuantity`
  as a result of a Stock Transfer.

## Preconditions

- The Inventory Stock Ledger Foundation, `IInventoryPostingService.PostIssueAsync`, and
  `IInventoryPostingService.PostReceiptAsync` already exist (Phase 4.5 / Purchase Return sprint) - this
  feature's entire "Transfer Posting" requirement is satisfied by calling those two existing methods, not by
  writing new ones (verified present before starting this sprint, per its own explicit prerequisite check).
- Both the source and destination Warehouse must already exist (`IWarehouseValidationService`) and be
  distinct from each other.
- Every Product listed must already exist (`IProductValidationService`).

## Input

- Source Warehouse, Destination Warehouse (must differ).
- Transfer Date.
- Transfer Reason (required).
- Remarks (optional).
- One or more lines, each: Product, optional Lot Number, optional Batch Number, optional Source Zone,
  optional Destination Zone, Quantity, optional per-line Remark.

## Business Rules

1. **StockTransfer** is the aggregate root (`Domain/StockTransfers/`), owning a collection of
   **StockTransferLine** entities - one per (Product, Lot) being moved. A request cannot be created with
   zero lines, and `SourceWarehouseId` must differ from `DestinationWarehouseId` (a transfer that starts and
   ends at the same Warehouse is not a transfer - `STOCK_TRANSFER_SAME_WAREHOUSE`).
2. **Warehouse to Warehouse transfer**: the header carries one Source/Destination Warehouse pair for the
   whole request - every line moves the same physical route, just different Products/Lots/quantities within
   it, mirroring how a real transfer document (and its paperwork) works.
3. **Bin to Bin transfer (if bins are enabled)**: this platform's Inventory Stock Ledger does not track
   bin/location-level granularity today - `StockItem` has no Bin/Zone column, only `WarehouseId`. The
   Warehouse module's own `WarehouseZone` (`MODULES.md`'s "Bin Location", already a lightweight
   Code/Name child entity of `Warehouse`) is the closest existing concept, but is reference data, not
   something `StockItem` is scoped by. Per this requirement's own explicit "if bins are enabled" condition,
   and since no inventory-level bin tracking exists to enable, each `StockTransferLine` still captures an
   **optional, purely descriptive** `SourceZoneCode`/`DestinationZoneCode` (plain strings, unvalidated - the
   exact same "placeholder" treatment this module already gives Lot/Batch: captured for the physical
   pick/put-away instruction, never affecting `StockItem`, which remains Warehouse-scoped only, and never
   validated against `WarehouseZone` as a foreign key, to avoid extending `IWarehouseValidationService`'s
   cross-module contract for a sub-requirement that is explicitly conditional and not actually enabled at
   the Inventory Stock Ledger level). Introducing a first-class, StockItem-level Bin aggregate is out of
   scope for this sprint (it is its own, larger, not-yet-requested capability).
4. **Partial Transfer**: each line's `Quantity` is independent - a request can move less than "all remaining
   stock" of a Product/Lot; there is no requirement to transfer an entire lot's balance. (Unlike Goods
   Receipt/Purchase Return, there is no "remaining quantity against a source document" concept here, since a
   Transfer has no upstream document it is fulfilling - it is its own originating request.)
5. **Transfer Reason** is a required header-level field, distinct from the optional per-line `Remark`.
6. **Transfer Approval**: Submit starts a Workflow approval instance exactly like every other document in
   this platform; there is no direct Approve/Reject endpoint. A final Approved outcome only records the
   authorization decision (`Approve()`) - it never touches Inventory. A final Rejected outcome transitions
   straight to Cancelled.
7. **Transfer Posting**: happens only via the distinct, explicit **Complete** action (mirrors
   `CompleteStockAdjustmentCommand`/`CompleteCycleCountPlanCommand` exactly) - for every line, calls, in
   order:
   - `IInventoryPostingService.PostIssueAsync` (Goods Issue transaction, decreasing `OnHandQuantity` at
     `SourceWarehouseId`);
   - `IInventoryPostingService.PostReceiptAsync` (Goods Receipt transaction, increasing `OnHandQuantity` at
     `DestinationWarehouseId`, creating a new lot there if one does not already exist).

   Both calls use the line's own Id as the posting `ReferenceId` and `"Inventory.StockTransferLine"` as the
   `ReferenceType` - safe to reuse identically for both calls, since `PostIssueAsync`/`PostReceiptAsync`'s own
   idempotency key is `(ReferenceType, ReferenceId, ProductId, WarehouseId)`, and the two calls target
   different `WarehouseId`s, so they can never collide with each other. Only after every line's *both* calls
   succeed does the request transition to Completed.
8. **No direct modification of stock balances / No direct Inventory table access**: no command handler in
   this feature ever loads or mutates a `StockItem`. Because Stock Transfer lives inside the Inventory
   module itself (like Cycle Count and Stock Adjustment), it calls Inventory's own existing
   `IInventoryPostingService` directly via dependency injection - no new port, no HTTP hop, and **no change
   whatsoever** to `IInventoryPostingService`, `PostIssueRequest`, `PostReceiptRequest`, or
   `InventoryTransaction.CreateIssue`/`CreateReceipt` - all were already built and fully activated in the
   Phase 4.5 / Purchase Return sprints and are reused completely unchanged here.
9. **Status Lifecycle**: Draft -> Submitted -> Approved -> Completed, with Cancel available from Draft,
   Submitted, or Approved (never once Completed) - identical shape to `StockAdjustmentStatus`/
   `CycleCountPlanStatus`.
10. **Attachment** support (`EntityType = "Inventory.StockTransfer"`).

## Constraints

- A request's lines are fixed at Create time - no "add a line to an existing request" operation, mirroring
  every prior document in this platform.
- Quantity per line must be strictly positive.
- If either the Issue or the Receipt call fails partway through Complete for a given line, the exception
  propagates, no status change is persisted, and whichever half of that line already posted remains posted
  (idempotent by its own `ReferenceId`+`WarehouseId` pair), so a later retry only re-attempts the failed call
  - the same accepted "at-least-once, idempotent per-call" shape every prior Complete handler in this
  platform already documents. A line's Issue and Receipt are therefore not wrapped in one atomic unit beyond
  what `IInventoryPostingService`'s own per-call idempotency already provides - consistent with this
  platform's existing eventual-consistency posture for multi-step Inventory posting (no new distributed-
  transaction mechanism is introduced).

## Dependencies

- Inventory Stock Ledger Foundation / `IInventoryPostingService.PostIssueAsync` /
  `IInventoryPostingService.PostReceiptAsync` (already built and activated - Phase 4.5 + Purchase Return
  sprint).
- Warehouse module (`IWarehouseValidationService`) - also used to validate optional Zone references.
- Product module (`IProductValidationService`).
- Attachment Foundation (`EntityType "Inventory.StockTransfer"`).
- Workflow module (`IWorkflowService`) - Inventory's own local port, already built for Cycle Count/Stock
  Adjustment, reused unchanged.
- Audit (every command is `IAuditableCommand`).
- Notification (on Completed and Cancelled, addressed to the request's own `RequestedBy` actor).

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
| `Inventory.StockTransfer.Create` | Warehouse Staff | - | - | - | - |
| `Inventory.StockTransfer.Read` | All roles | All roles | All roles | All roles | All roles |
| `Inventory.StockTransfer.Submit` | Warehouse Staff | - | - | - | - |
| `Inventory.StockTransfer.Complete` | - | - | Warehouse Supervisor | - | - |
| `Inventory.StockTransfer.Cancel` | Warehouse Staff/Supervisor | Warehouse Supervisor | Warehouse Supervisor | - | - |

## Required Data

StockTransfer: Id, TenantId, CompanyId, Code, SourceWarehouseId, DestinationWarehouseId, TransferReason,
TransferDate, RequestedBy, RequestedByName, Remark, Status, WorkflowInstanceId, CreatedAt/By, UpdatedAt/By,
DeletedAt/By, RowVersion.

StockTransferLine (owned): Id, StockTransferId, ProductId, LotNumber, BatchNumber, SourceZoneCode,
DestinationZoneCode, Quantity, Remark.

## API Candidates

- `POST /api/v1/inventory/stock-transfers`
- `GET /api/v1/inventory/stock-transfers`
- `GET /api/v1/inventory/stock-transfers/{id}`
- `POST /api/v1/inventory/stock-transfers/{id}/submit`
- `POST /api/v1/inventory/stock-transfers/{id}/complete`
- `POST /api/v1/inventory/stock-transfers/{id}/cancel`

## Database Candidates

`inventory.stock_transfers`, `inventory.stock_transfer_lines` (owned table, FK to header, no cross-module
FK).

## Acceptance Criteria

- Given a request with one line (qty 5) from Warehouse A to Warehouse B, when Approved and then Completed,
  then Warehouse A's lot decreases by 5 and Warehouse B gains a lot of 5 (new or existing), and exactly one
  Issue + one Receipt transaction are posted.
- Given a Create request where Source equals Destination Warehouse, then `STOCK_TRANSFER_SAME_WAREHOUSE` is
  thrown.
- Given a request Approved via Workflow, when Complete is called, then `StockItem.OnHandQuantity` changes by
  exactly the requested amount at both Warehouses (verified against the real posting service, not a mock).
- Given a request belonging to another Company, when read/submitted/completed by a caller in a different
  Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's first line of
  code).
- Given a Completed request, when Cancel is attempted, then `STOCK_TRANSFER_INVALID_TRANSITION` is thrown.

## Edge Cases

- Insufficient on-hand at the source Warehouse: `PostIssueAsync` itself already guards this
  (`INSUFFICIENT_ON_HAND_FOR_ISSUE`) - Complete fails, no status change is persisted, whichever lines/calls
  already posted remain posted.
- A destination lot that does not yet exist: `PostReceiptAsync`'s existing new-lot-vs-existing-lot branch
  already handles this - no new behavior needed.
- Two lines targeting the same (Product, Lot) pair on the same request: not blocked structurally (mirrors
  Cycle Count/Stock Adjustment's own accepted limitation).

## Unit Test

- `StockTransferTests`: Create guards (no lines, reason required, same-warehouse rejection), Submit/Approve/
  Complete/Cancel transition guards, line quantity validation.

## Integration Test

- `StockTransferRepositoryTests`: round-trip with owned lines.
- `StockTransferPermissionTests`: reflection-based policy assertions for all 5 permissions.
- `StockTransferPipelineEndToEndTests`: full lifecycle including real `PostIssueAsync`+`PostReceiptAsync`
  calls verified against `StockItem.OnHandQuantity` at both Warehouses; cancel; cross-company isolation.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `StockTransfers` folder, sibling to `StockAdjustments`/`CycleCounts`/`Transactions`/`Reservations`/
`Stock`, inside the existing Inventory module - Domain/Application/Infrastructure/Api.

## Aggregate shape

| StockTransfer (`CompanyOwnedAggregateRoot<Guid>`, `inventory` schema) | |
|---|---|
| Code | string, `TRF-` prefix, own Serializable-isolation sequence generator |
| SourceWarehouseId / DestinationWarehouseId | Guid / Guid - must differ |
| TransferReason | string, required |
| TransferDate | DateOnly |
| RequestedBy / RequestedByName | Guid / string |
| Remark | string? |
| Status | `StockTransferStatus`: Draft=0, Submitted=1, Approved=2, Completed=3, Cancelled=4 |
| WorkflowInstanceId | Guid? |
| Lines | `IReadOnlyCollection<StockTransferLine>` |

| StockTransferLine (owned `Entity<Guid>`) | |
|---|---|
| ProductId | Guid |
| LotNumber / BatchNumber | string? / string? |
| SourceZoneCode / DestinationZoneCode | string? / string? - optional, descriptive only, unvalidated (Business Rule 3) |
| Quantity | decimal, > 0 |
| Remark | string? |

## Numbering

`IStockTransferNumberGenerator` / `StockTransferNumberSequence`, identical Serializable-isolation shape to
`StockAdjustmentNumberSequence`/`CycleCountNumberSequence` (same carried-forward duplication debt, not
resolved here).

## Inventory Posting Service - reused, not modified

This feature requires **zero changes** to `IInventoryPostingService`, `PostIssueRequest`,
`PostReceiptRequest`, `InventoryTransaction.CreateIssue`, or `InventoryTransaction.CreateReceipt` - all were
already built for Phase 4.5 (Receipt) and Purchase Return (Issue) and are reused completely unchanged.
`CompleteStockTransferCommandHandler` is simply a third call site for `PostIssueAsync` and a second call site
(after Goods Receipt) for `PostReceiptAsync` - each line calls both, proving both methods generalize across
three and two independently-designed consumers respectively without modification.

## CQRS shape

Commands: `CreateStockTransferCommand`, `SubmitStockTransferCommand`, `CompleteStockTransferCommand`,
`CancelStockTransferCommand`. Queries: `GetStockTransferByIdQuery`, `SearchStockTransfersQuery`.

## Workflow integration

`StockTransferWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`, `TargetModule =
"Inventory.StockTransfer"`, `DocumentType = "StockTransferApproval"` - identical shape to
`StockAdjustmentWorkflowOutcomeHandler`/`CycleCountWorkflowOutcomeHandler`, reusing Inventory's existing
`IWorkflowService`/`HttpWorkflowService` completely unchanged.

## Module boundary confirmation

Warehouse and Product validation reuse the existing Inventory-owned validation ports unchanged.
`IInventoryPostingService` is called directly (same module, no HTTP hop), completely unmodified. Attachment/
Workflow/Notification reuse existing ports unchanged. No new cross-module port is introduced by this
feature, and `IWarehouseValidationService`'s own contract is not extended - `SourceZoneCode`/
`DestinationZoneCode` are unvalidated descriptive strings (Business Rule 3), never a foreign-key lookup.

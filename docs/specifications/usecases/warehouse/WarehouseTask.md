# Warehouse Task

## Business Goal

Give Warehouse Supervisors a way to create, assign, and track the physical execution work inside a
Warehouse - Put-away, Picking, Movement, and Replenishment - as a first-class record with its own Priority,
Assignment, Status, and History, closing the second Phase 6 - Warehouse Management sprint (after Bin /
Location Management). A Warehouse Task always moves stock between two **Bins** (this module's own aggregate
from the prior sprint) within one Warehouse; it never itself changes how much of a Product exists at that
Warehouse - only where inside it sits.

## Actors

- **Warehouse Supervisor** - creates a Task (optionally from a source document), sets its Priority, assigns
  it to a Warehouse Staff member.
- **Warehouse Staff** - starts an assigned Task, marks it Completed once the physical move is done.
- **System (future consumers)** - Purchase's Goods Receipt and Inventory's Stock Transfer may, in a future
  sprint, automatically create a Put-away/Movement Task once their own document reaches a receivable/
  approved state (not built this sprint - see "Integration Points").

## Preconditions

- Bin / Location Management (this module's prior sprint) already exists and is complete - `Bin`,
  `IBinRepository`, `BinStatus`/`BinType` are reused unchanged.
- The full Inventory module (Phase 5) and Phase 5.8 Inventory Finance Readiness are both complete.
- The referenced Warehouse must exist and be Active (`IWarehouseValidationService`, this module's own copy
  from the prior sprint, reused unchanged).
- The referenced Product must exist and be Active (new `IProductValidationService`, mirroring every other
  module's own copy).
- Any referenced Bin (Source/Destination) must exist and belong to the same Warehouse as the Task.

## Input

- TaskType (Put-away / Picking / Movement / Replenishment).
- Warehouse (required).
- Product, Quantity (required).
- Optional Lot Number, Batch Number, Serial Numbers (descriptive only - see Business Rule 6).
- Source Bin, Destination Bin (required/optional depending on TaskType - see Business Rule 2).
- Priority (Low / Medium / High / Urgent).
- Optional source-document reference (`SourceReferenceType` + `SourceReferenceId`).
- Remark.

## Business Rules

1. **`WarehouseTask` is the aggregate root** (`Domain/WarehouseTasks/`, sibling to `Bin` inside the same
   `ERP.Modules.WarehouseManagement.*` projects - **not** a separate module, since it lives in the same
   bounded context Bin already established and needs to reference Bin directly, same-module, no HTTP hop).
2. **Bin requirement depends on TaskType**, since each type moves stock through a different physical path:
   - **Put-away**: `DestinationBinId` required (must not be `Inactive`); `SourceBinId` optional/nullable -
     newly received goods typically arrive at a receiving dock, not yet placed in any Bin this platform
     models (Bin Location's own scope is Zone/Aisle/Rack/Shelf storage locations, not a dock/staging area
     outside that hierarchy).
   - **Picking**: `SourceBinId` required (must not be `Inactive`); `DestinationBinId` optional - the pick
     may go straight to an outbound staging area not tracked as a Bin, or to a `Staging`/`Shipping`-typed
     Bin if one exists.
   - **Movement**: both `SourceBinId` and `DestinationBinId` required.
   - **Replenishment**: both `SourceBinId` and `DestinationBinId` required (bulk storage Bin → picking-face
     Bin).
   Whichever Bins are supplied must both belong to the Task's own `WarehouseId`
   (`WAREHOUSE_TASK_BIN_WAREHOUSE_MISMATCH`) and must differ from each other when both are supplied
   (`WAREHOUSE_TASK_SAME_BIN`).
3. **Task Priority**: `Low`/`Medium`/`High`/`Urgent`, set at Create and changeable at any time before
   `Completed`/`Cancelled` via a distinct `ChangePriority` command (never bundled into a general Update, to
   keep the audit trail's Action name meaningful).
4. **Task Assignment**: `AssignedToUserId`/`AssignedToUserName` are null until `Assign`; a Task can be
   reassigned (Assign called again) any time before `Completed`/`Cancelled`.
5. **Task Status / Task History**: `Pending → Assigned → InProgress → Completed`, with `Cancel` available
   from `Pending`, `Assigned`, or `InProgress` (never once `Completed`). Every transition raises its own
   domain event (`WarehouseTaskCreated`/`Assigned`/`Started`/`Completed`/`Cancelled`/`PriorityChanged`) -
   this **is** the Task's History, read back via `GetWarehouseTaskHistoryQuery` exactly like Lot/Batch/
   Serial's own History queries replay their event stream.
6. **Lot/Batch/Serial are optional, unvalidated descriptive fields** (`LotNumber`/`BatchNumber`/
   `SerialNumbers`), captured for the pick/put-away instruction only - mirrors Stock Transfer's own
   identical treatment of Lot/Batch (`docs/specifications/usecases/inventory/StockTransfer.md` Business Rule
   3) for the exact same reason: this module has no FK relationship to Inventory's `Lot`/`Batch`/`Serial`
   aggregates, only a natural-key string a human reads off the physical item.
7. **Task Completion never calls Inventory's Posting Service, and never modifies any Inventory table.**
   This is the direct, structural satisfaction of "Warehouse Task never modifies inventory directly.
   Inventory Posting Service remains the only posting mechanism": a Warehouse Task moves stock **between two
   Bins inside one Warehouse** - the Inventory Stock Ledger has no Bin-level granularity today (`StockItem`/
   `InventoryTransaction` are Warehouse-scoped only - the same gap Bin / Location Management's own spec
   already documented and deferred under "Integration Points"), so a Bin-to-Bin move changes **zero**
   Warehouse-level On-Hand Quantity - there is nothing to post. Whatever Warehouse-level quantity change a
   Task's originating document represents (a Goods Receipt's Receipt transaction, a Stock Transfer's
   Issue+Receipt pair) was already posted by that document's **own** Complete action, before or independent
   of any Warehouse Task referencing it. `SourceReferenceType`/`SourceReferenceId` (optional, e.g.
   `"Purchase.GoodsReceipt"`/`"Inventory.StockTransfer"`) is captured purely as traceability context - the
   same plain string-discriminator convention Attachment Foundation already established - never a trigger
   for this module to call into Inventory.
8. **No Workflow-module approval routing.** Task creation/assignment/start/completion/priority-change are
   direct, permission-gated actions - mirrors Bin's own "no Workflow" decision from the prior sprint (see
   `BinLocationManagement.md` Business Rule 8) for the identical reason: nothing in this feature's
   requirements calls for human multi-party sign-off on a warehouse task; `Task Status`/`Task History` (this
   feature's own explicit state machine, one event per transition) is what satisfies this platform's general
   "Workflow Integration" Definition-of-Completion line item here, not the Workflow module's approval engine.
   If a future sprint needs escalation (e.g. an overdue Task auto-escalating Priority), that is an additive
   Scheduler-driven job, out of this sprint's scope.
9. **Soft delete is not offered this sprint** - a Task's terminal states (`Completed`/`Cancelled`) are
   retained as history; no `Delete` command exists (unlike Bin, which is reference data a Supervisor may
   retire). This mirrors how transactional documents in this platform (Purchase Order, Goods Receipt) are
   never hard- or soft-deleted, only transitioned to a terminal Status.

## Constraints

- `Quantity` must be strictly positive.
- `WarehouseId` is immutable after Create (mirrors Bin's own immutability rule).
- `TaskType` is immutable after Create - changing what kind of task this is would invalidate its own Bin-
  requirement rules (Business Rule 2); a wrongly-typed Task should be Cancelled and recreated.
- This sprint introduces **no** change to `IWarehouseValidationService`'s existing contract (reused
  unchanged from Bin / Location Management), and no change whatsoever to `Bin`, `IBinRepository`, or any
  Inventory aggregate/port.

## Dependencies

- Bin / Location Management (`Bin`, `IBinRepository` - same module, direct DI, no HTTP hop).
- MasterData `Warehouse` module (`IWarehouseValidationService`, reused unchanged from the prior sprint).
- Product module (new `IProductValidationService`, mirroring every other module's own copy).
- Attachment Foundation (`EntityType = "WarehouseManagement.WarehouseTask"`).
- Audit (every command is `IAuditableCommand`).
- Permission module (new `WarehouseManagement.WarehouseTask.*` permissions).
- Explicitly **not** a dependency this sprint: Inventory's `IInventoryPostingService`/Stock Ledger (see
  Business Rule 7) - `SourceReferenceType`/`SourceReferenceId` are plain, unvalidated strings, exactly like
  Attachment's own `EntityType` convention, so no Inventory/Purchase project reference is introduced.

## Workflow

```
(Create) --> Pending --Assign--> Assigned --Start--> InProgress --Complete--> Completed
Pending --Cancel--> Cancelled
Assigned --Cancel--> Cancelled
InProgress --Cancel--> Cancelled
Assigned --Assign (reassign)--> Assigned
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `WarehouseManagement.WarehouseTask.Create` | Create a Task |
| `WarehouseManagement.WarehouseTask.Read` | Read/search Tasks, view History |
| `WarehouseManagement.WarehouseTask.Assign` | Assign/reassign a Task |
| `WarehouseManagement.WarehouseTask.ChangePriority` | Change Priority |
| `WarehouseManagement.WarehouseTask.Start` | Start an Assigned Task |
| `WarehouseManagement.WarehouseTask.Complete` | Complete an InProgress Task |
| `WarehouseManagement.WarehouseTask.Cancel` | Cancel a Pending/Assigned/InProgress Task |

## Required Data

WarehouseTask: `Id`, `TenantId`, `CompanyId`, `TaskType`, `WarehouseId`, `ProductId`, `Quantity`, `LotNumber`
(nullable), `BatchNumber` (nullable), `SerialNumbers` (nullable), `SourceBinId` (nullable), `DestinationBinId`
(nullable), `Priority`, `Status`, `AssignedToUserId` (nullable), `AssignedToUserName` (nullable),
`SourceReferenceType` (nullable), `SourceReferenceId` (nullable), `Remark` (nullable), `CreatedAt`/`By`,
`UpdatedAt`/`By`, `RowVersion`.

## API Candidates

- `POST /api/v1/warehouse-management/warehouse-tasks`
- `GET /api/v1/warehouse-management/warehouse-tasks`
- `GET /api/v1/warehouse-management/warehouse-tasks/{id}`
- `GET /api/v1/warehouse-management/warehouse-tasks/{id}/history`
- `POST /api/v1/warehouse-management/warehouse-tasks/{id}/assign`
- `POST /api/v1/warehouse-management/warehouse-tasks/{id}/priority`
- `POST /api/v1/warehouse-management/warehouse-tasks/{id}/start`
- `POST /api/v1/warehouse-management/warehouse-tasks/{id}/complete`
- `POST /api/v1/warehouse-management/warehouse-tasks/{id}/cancel`

## Database Candidates

`warehouse_management.WarehouseTask` - same schema as `Bin`, no cross-module FK (`WarehouseId`/`ProductId`
loosely validated Guids; `SourceBinId`/`DestinationBinId` are real same-module FKs to `Bin`, since both
aggregates live in the same module/database).

## Acceptance Criteria

- Given an Active Warehouse and Product, when a Put-away Task is created with only a Destination Bin, then
  it is persisted with Status `Pending`.
- Given a Movement Task created with Source and Destination Bin equal, then `WAREHOUSE_TASK_SAME_BIN` is
  thrown.
- Given a Bin belonging to a different Warehouse than the Task, then `WAREHOUSE_TASK_BIN_WAREHOUSE_MISMATCH`
  is thrown.
- Given a Pending Task, when Assigned then Started then Completed, then Status ends at `Completed` and
  exactly one domain event was raised per transition (verified via the History query); no Inventory call of
  any kind occurs (verified by asserting zero interaction with a mocked posting-service-shaped dependency -
  in fact no such dependency is injected into any handler in this feature at all).
- Given a Completed Task, when Cancel is attempted, then `WAREHOUSE_TASK_INVALID_TRANSITION` is thrown.
- Given a Task belonging to another Company, when read/assigned/started/completed/cancelled by a caller in a
  different Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's
  first line of code).

## Edge Cases

- A Picking Task with neither Source nor Destination Bin populated: rejected - Picking always requires at
  least a Source Bin (Business Rule 2).
- A Put-away Task later needing a Source Bin recorded (e.g. it turns out the goods were staged in a
  Receiving-typed Bin first): out of scope - `SourceBinId` is set once at Create like every other field;
  correct this by creating a Movement Task afterward instead of mutating the Put-away Task.
- Reassigning an `InProgress` Task to a different user: allowed (Business Rule 4 - Assign works any time
  before `Completed`/`Cancelled`); Status does not revert to `Assigned`.

## Unit Test

- `WarehouseTaskTests`: Create guards (per-TaskType Bin requirement, same-Bin rejection, cross-Warehouse Bin
  rejection, positive quantity), Assign/Start/Complete/Cancel transition guards, ChangePriority.

## Integration Test

- `WarehouseTaskRepositoryTests`: round-trip persistence.
- `WarehouseTaskPermissionTests`: reflection-based policy assertions for all 7 permissions.
- `WarehouseTaskCompanyGuardTests`: cross-company isolation.
- `WarehouseTaskPipelineEndToEndTests`: full Create → Assign → Start → Complete lifecycle against a real
  SQLite-backed repository/unit of work (using real seeded `Bin` rows via `BinRepository`, proving the
  same-module Bin reference works end-to-end); Cancel from each cancellable state; History reflects every
  transition in order.
- Attachment `[Theory]` case added for `EntityType = "WarehouseManagement.WarehouseTask"`.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `WarehouseTasks/` folder inside the existing `ERP.Modules.WarehouseManagement.*` projects, sibling to
`Bins/` - same module, same schema, direct same-module reference to `Bin`/`IBinRepository` (no HTTP hop,
mirroring how Stock Transfer/Stock Adjustment reference Inventory's own `IInventoryPostingService` directly
since they live inside the Inventory module too).

## Aggregate shape

| WarehouseTask (`CompanyOwnedAggregateRoot<Guid>`, `warehouse_management` schema) | |
|---|---|
| TaskType | `WarehouseTaskType`: PutAway=0, Picking=1, Movement=2, Replenishment=3 - immutable |
| WarehouseId | Guid, immutable, validated |
| ProductId | Guid, validated |
| Quantity | decimal, > 0 |
| LotNumber / BatchNumber / SerialNumbers | string? / string? / string? - unvalidated descriptive (Business Rule 6) |
| SourceBinId / DestinationBinId | Guid? / Guid? - per-TaskType requirement (Business Rule 2), same-module FK to `Bin` |
| Priority | `WarehouseTaskPriority`: Low=0, Medium=1, High=2, Urgent=3 |
| Status | `WarehouseTaskStatus`: Pending=0, Assigned=1, InProgress=2, Completed=3, Cancelled=4 |
| AssignedToUserId / AssignedToUserName | Guid? / string? |
| SourceReferenceType / SourceReferenceId | string? / Guid? - polymorphic, unvalidated (Business Rule 7) |
| Remark | string? |

No owned child entities - a flat aggregate, same shape discipline as `Bin`. No soft delete (Business Rule 9)
- `DeletedAt`/`DeletedBy`/`IsDeleted` inherited from `AggregateRoot` remain permanently unused for this
  aggregate, exactly as documented for other never-deleted transactional aggregates in this platform.

## CQRS shape

Commands: `CreateWarehouseTaskCommand`, `AssignWarehouseTaskCommand`, `ChangeWarehouseTaskPriorityCommand`,
`StartWarehouseTaskCommand`, `CompleteWarehouseTaskCommand`, `CancelWarehouseTaskCommand`.
Queries: `GetWarehouseTaskByIdQuery`, `SearchWarehouseTasksQuery` (filter by Warehouse/ProductId/TaskType/
Status/Priority/AssignedToUserId), `GetWarehouseTaskHistoryQuery` (replays this Task's own domain-event
history - same read-time-replay pattern Lot/Batch/Serial's own History queries already use, except sourced
from this module's own event log rather than Inventory's).

## Module boundary confirmation

New `IProductValidationService` port (module-local copy, same pattern every other module already
independently maintains) validates `ProductId` against Product's public API only. `IWarehouseValidationService`
and `Bin`/`IBinRepository` are reused completely unchanged from the prior sprint - zero modification to
either. No dependency on Inventory or Purchase is introduced by this sprint in either direction -
confirmed by this feature never injecting any Inventory-shaped port into any handler (Business Rule 7).
`module-boundary-standard.md`'s existing "Warehouse Management Module" section (added last sprint) is
extended with "Warehouse Task" under Owns; no other section changes.

## Integration Points (future sprints, not built now)

- A future Purchase sprint could have `GoodsReceiptWorkflowOutcomeHandler` create a Put-away `WarehouseTask`
  (`SourceReferenceType = "Purchase.GoodsReceipt"`) once a Receipt is posted, via a new cross-module HTTP
  call into this module's own `POST /warehouse-tasks` - not built this sprint (would require Purchase to
  gain a new port referencing this module, mirroring the existing Attachment/Inventory HTTP-port
  convention).
- A future Inventory sprint could have `StockTransferWorkflowOutcomeHandler` create a Movement `WarehouseTask`
  (`SourceReferenceType = "Inventory.StockTransfer"`) the same way.
- Once a future Inventory sprint adds an optional `BinId` to `InventoryTransaction`/`StockItem` (the same
  deferred integration Bin / Location Management's own spec already describes), Picking Task completion
  could then legitimately call Inventory's Posting Service for a true Bin-to-Bin quantity effect where one
  did not previously exist. None of this is implemented now.

# Cross Dock

## Business Goal

Let inbound stock that already satisfies an outstanding outbound need move directly from a Receiving Bin to
a Staging/Shipping Bin - skipping Put-away into Storage and a later Picking trip entirely - closing
MODULES.md's last remaining unbuilt Warehouse Management line item. This is the sixth and final Phase 6
sprint over the same Foundation set every prior sprint built on: `Bin`'s own `Staging`/`Receiving`/`Shipping`
`BinType`s (Bin / Location Management), `WarehouseTask`'s existing `TaskType` extension point (Warehouse
Task), Put-away's proven confirmation-and-exception mechanic (reused, not reinvented), and the shared
`RfScanCommandDispatched` RF Device subscription every execution feature since Put-away has consumed.

## Actors

- **Warehouse Supervisor** - identifies a Cross Dock opportunity (manually, this sprint - see Business Rule
  2) and creates a `CrossDockTask`; resolves flagged Exceptions; cancels a task that turns out unworkable.
- **Warehouse Staff** - scans (RF) or manually confirms the Source Bin (Receiving), the Item (Product/
  Quantity), and the Destination Bin (Staging/Shipping); completes the task once confirmed.
- **RF Device Foundation** - the source of `RfScanCommandDispatched`, reused unchanged.

## Preconditions

- Warehouse Task, Put-away, Picking, Barcode Foundation, and RF Device Foundation (all five prior Phase 6
  sprints) are complete - verified before starting.
- At least one `Active` Bin of `BinType` `Receiving` and one of `BinType` `Staging` or `Shipping` exist in
  the target Warehouse (Bin / Location Management already models all three `BinType`s; this sprint is their
  first real consumer).

## Input

- **Create**: `WarehouseId`, `ProductId`, `Quantity`, explicit `SourceBinId` (must be `Receiving`),
  explicit `DestinationBinId` (must be `Staging` or `Shipping`), optional `LotNumber`/`BatchNumber`/
  `SerialNumbers`, optional `SourceReferenceType`/`SourceReferenceId` (e.g. `"Purchase.GoodsReceipt"` + a
  line id - traceability to the inbound trigger, unvalidated), optional `DemandReferenceType`/
  `DemandReferenceId` (e.g. `"WarehouseManagement.PickListLine"` or `"Sales.ShipmentLine"` - traceability to
  the outbound need being satisfied directly, unvalidated), optional `Remark`.
- **Confirm Source Bin** / **Confirm Item** / **Confirm Destination Bin**: typed manually or arriving via a
  parsed RF scan.
- **Resolve Exception**: an actor decision to accept the confirmed reality and retry.

## Business Rules

1. **`CrossDockTask` is a Company-owned aggregate** (`Domain/CrossDock/`, sibling to `Bin`/`WarehouseTask`/
   `PutAway`/`Picking`/`Waves`), a **thin companion to an existing `WarehouseTask`** - the exact same split
   Put-away already established: `WarehouseTask` remains the canonical "what/where/qty" execution record;
   `CrossDockTask` owns only what is specific to cross-docking - the three-way confirmation, Exception
   handling, and the two traceability references.
2. **`WarehouseTaskType` gains a new `CrossDock` value** (additive to the existing `PutAway`/`Picking`/
   `Movement`/`Replenishment` enum, no existing value renumbered) requiring **both** a Source and a
   Destination Bin - the identical requirement shape `Movement`/`Replenishment` already have, since a cross
   dock move is structurally a Bin-to-Bin move within one Warehouse, just with a business-meaningful reason
   attached (Receiving → Staging/Shipping) rather than a generic relocation.
3. **Manual Identification only this sprint.** `CreateCrossDockTaskCommand` requires the caller to supply
   both `SourceBinId` and `DestinationBinId` explicitly - **no** automatic Goods-Receipt-to-Shipment-demand
   matching engine is built. Building one honestly would require a live trigger this platform doesn't have
   yet (Purchase's `GoodsReceipt` posts straight to Inventory via `IInventoryPostingService` and creates no
   `WarehouseTask` at all today - confirmed, not a gap this sprint closes). Inventing a matching algorithm
   without a real event to react to would be exactly the kind of demo code CLAUDE.md forbids; this is
   deferred honestly (see "Integration Points"), mirroring this platform's repeated "documented gap, not
   silently invented" convention.
4. **Bin Type is validated at Create, not left to convention**: `SourceBinId` must resolve to a Bin whose
   `BinType == Receiving` (`CROSS_DOCK_SOURCE_MUST_BE_RECEIVING`); `DestinationBinId` must resolve to a Bin
   whose `BinType` is `Staging` or `Shipping` (`CROSS_DOCK_DESTINATION_MUST_BE_STAGING_OR_SHIPPING`); both
   must be `Active` and belong to the command's own `WarehouseId` (reuses the existing same-module
   `IBinRepository`/`IWarehouseValidationService`, unchanged). This is the first Warehouse Management feature
   to validate `BinType` itself as a business rule, not just existence/status - Cross Dock's entire reason to
   exist depends on the physical semantics of which Bin is which.
5. **Confirmation reuses Put-away's own three independent facts, extended by one.** Put-away tracks a Bin
   confirmation and an Item confirmation; Cross Dock tracks **three** - Source Bin, Item, and Destination Bin
   - since a cross dock move has two physical endpoints, not one. All three are always Directed (both Bins
   were explicitly assigned at Create, unlike Put-away's Manual-strategy option - there is no "Manual cross
   dock," so `IsDirected` is not a field on this aggregate at all): a Source or Destination Bin confirmation
   that doesn't match the Task's own recorded Bin flags an Exception (`CROSS_DOCK_SOURCE_BIN_MISMATCH`/
   `CROSS_DOCK_DESTINATION_BIN_MISMATCH`); an Item confirmation whose Product doesn't match is rejected
   outright (`CROSS_DOCK_PRODUCT_MISMATCH`, mirrors Picking's own Business Rule 6 distinction between a hard
   Product rejection and a Bin-mismatch Exception); Lot/Batch/Serial, where the Task itself carries an
   expected value, must match (blank expected = auto-match, mirrors Put-away's own Business Rule 5 exactly).
   `Status` reaches `Confirmed` only once all three facts are recorded without a mismatch.
6. **Exception Handling**: any mismatch moves `CrossDockTask` to `Exception` with a reason.
   `ResolveCrossDockExceptionCommand` clears it and discards all three confirmations, returning to the
   pre-confirmation state - mirrors Put-away's own Business Rule 6 exactly (a fresh three-way confirmation is
   always required after resolving, never a partial carry-over).
7. **Completion**: `CompleteCrossDockTaskCommand` requires `Status == Confirmed`, transitions to `Completed`,
   and - in the same handler, same module, no HTTP hop - completes the linked `WarehouseTask`. **Never calls
   Inventory's Posting Service** - identical reasoning to every prior execution feature's own guarantee: a
   Bin-to-Bin move within one Warehouse has no Warehouse-level On-Hand effect to post, since Inventory's
   Stock Ledger has no Bin-level granularity yet (the same gap every Phase 6 spec has now documented six
   times).
8. **Cross Dock never writes to `PickList`/`PickListLine`, even when `DemandReferenceType` happens to
   reference one.** This mirrors Wave's own Business Rule 6/8 discipline exactly (Release/Cancel never touch
   a member Pick List) applied to Cross Dock's own demand-traceability field: `DemandReferenceType`/
   `DemandReferenceId` are plain descriptive strings/Guids, exactly like `WarehouseTask`'s pre-existing
   `SourceReferenceType`/`SourceReferenceId` convention - **never validated, never dereferenced, never
   written to**. If a cross-docked quantity was going to be satisfied by an existing `PickListLine`, a
   Supervisor must separately reconcile that Line through Picking's own existing `ShortPickPickListLine`/
   `ReportPickException` actions - an explicitly accepted operational gap, not solved by this sprint (mirrors
   Wave's own documented "stuck Wave" gap - same category of limitation, same honest treatment).
9. **Cancel**: available from any non-terminal `Status` (`Identified`/`Confirmed`/`Exception`, not
   `Completed`) - mirrors `WarehouseTask`'s own permissive Cancel window (broader than Picking's narrow
   Pending-only window, since Cross Dock - like Put-away - has no accumulating partial-quantity state to
   protect).
10. **History**: mirrors Wave's/Warehouse Task's own mechanism exactly - `CrossDockHistoryEventHandler`
    writes a `CrossDockHistoryEntry` row per domain event (`Created`/`SourceBinConfirmed`/`ItemConfirmed`/
    `DestinationBinConfirmed`/`ExceptionFlagged`/`ExceptionResolved`/`Completed`/`Cancelled`), read back via
    `GetCrossDockTaskHistoryQuery`.
11. **RF Integration - subscribes to `RfScanCommandDispatched`, reused unchanged.**
    `CrossDockRfScanConfirmationHandler` filters `TargetEntityType == "WarehouseManagement.CrossDockTask"`,
    infers Bin-vs-Item scan role via the exact same `ParsedFields` heuristic Put-away established (a `GTIN`
    key = Item scan; otherwise a `Value` key = Bin scan), and re-dispatches to the same
    `ConfirmCrossDockSourceBinCommand`/`ConfirmCrossDockItemCommand`/`ConfirmCrossDockDestinationBinCommand`
    a manual UI action would call. Since a Bin scan alone cannot say *which* of the two Bins (Source or
    Destination) was scanned, the handler resolves it by comparing the scanned Bin's own Id against the
    Task's recorded `SourceBinId`/`DestinationBinId` and dispatching to whichever matches (an unmatched Bin
    scan is treated as a Source-Bin-confirmation attempt by convention, so it still surfaces the correct
    Exception rather than being silently dropped) - the one genuinely new piece of scan-routing logic this
    sprint adds, since every prior RF consumer only ever had one Bin to confirm. RF Device continues to only
    dispatch events; this sprint adds no new dependency on Barcode Foundation beyond what RF Device already
    has.
12. **No Workflow-module approval routing** - mirrors every prior Phase 6 sprint's own "no Workflow"
    decision.

## Constraints

- `CrossDockTask.WarehouseTaskId` is immutable after Create; the linked `WarehouseTask` must already exist,
  have `TaskType == CrossDock`, and belong to the same Company.
- `SourceBinId`/`DestinationBinId` are immutable after Create (mirrors Put-away's own `SuggestedBinId`
  immutability) - a Bin correction is Cancel-and-recreate.
- This sprint introduces **no** new cross-module HTTP port - reuses `IWarehouseValidationService`/
  `IProductValidationService`/`IBinRepository` completely unchanged. The only new cross-module surface is
  the already-shared `RfScanCommandDispatched` notification, consumed exactly as every prior execution
  feature already consumes it.
- Cross Dock never calls Purchase's or Sales' APIs directly - `SourceReferenceType`/`DemandReferenceType`
  are plain strings, never resolved cross-module (Constraints mirror Business Rule 8/`WarehouseTask`'s own
  polymorphic-reference convention).

## Dependencies

- Bin (`IBinRepository`, reused unchanged - same module, direct DI; `BinType` now inspected as a business
  rule for the first time).
- Warehouse Task (`IWarehouseTaskRepository`, reused unchanged; `WarehouseTaskType` gains the additive
  `CrossDock` value).
- `IWarehouseValidationService`/`IProductValidationService` (reused unchanged).
- RF Device Foundation, indirectly, via the existing shared `RfScanCommandDispatched` notification - no
  project reference to `ERP.Modules.RfDevice.*`.
- Audit (`IAuditableCommand` on every command).
- Permission module (new `WarehouseManagement.CrossDock.*` permissions).
- Explicitly **not** a dependency: Inventory's Posting Service, Purchase's `GoodsReceipt`, Sales' `Shipment`/
  `PickList` (only plain-string/Guid traceability pass-through, never dereferenced).

## Workflow

```
(Create - explicit Source/Destination Bin, both BinType-validated) --> Identified
Identified --(Source Bin confirmed, matches)--> Identified (awaiting Item/Destination)
Identified --(Item confirmed, matches)--> Identified (awaiting Source/Destination)
Identified --(Destination Bin confirmed, matches)--> Identified (awaiting remaining facts)
Identified --(all three confirmed, no mismatch)--> Confirmed
Identified --(any mismatch)--> Exception
Exception --ResolveException--> Identified (all three confirmations cleared)
Confirmed --Complete--> Completed (also completes the linked WarehouseTask)
Identified/Confirmed/Exception --Cancel--> Cancelled
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `WarehouseManagement.CrossDock.Create` | Create a Cross Dock Task |
| `WarehouseManagement.CrossDock.Read` | Read/search Cross Dock Tasks and History |
| `WarehouseManagement.CrossDock.ConfirmSourceBin` | Confirm the Source (Receiving) Bin |
| `WarehouseManagement.CrossDock.ConfirmItem` | Confirm the Product/Lot/Batch/Serial |
| `WarehouseManagement.CrossDock.ConfirmDestinationBin` | Confirm the Destination (Staging/Shipping) Bin |
| `WarehouseManagement.CrossDock.ResolveException` | Clear a flagged Exception |
| `WarehouseManagement.CrossDock.Complete` | Complete a Confirmed Cross Dock Task |
| `WarehouseManagement.CrossDock.Cancel` | Cancel a non-terminal Cross Dock Task |

RF-scan-driven confirmation reuses these same command handlers internally - no separate "confirm via scan"
permission, mirroring every prior execution feature.

## Required Data

CrossDockTask: `Id`, `TenantId`, `CompanyId`, `WarehouseTaskId`, `SourceBinId`, `DestinationBinId`, `Status`,
`IsSourceBinConfirmed`, `IsItemConfirmed`, `IsDestinationBinConfirmed`, `ConfirmedLotNumber`/
`ConfirmedBatchNumber`/`ConfirmedSerialNumbers` (nullable), `ExceptionReason` (nullable),
`SourceReferenceType`/`SourceReferenceId` (nullable), `DemandReferenceType`/`DemandReferenceId` (nullable),
`Remark`, `CreatedAt`/`By`, `UpdatedAt`/`By`, `RowVersion`.

`WarehouseTaskType` gains `CrossDock = 4` (additive).

## API Candidates

- `POST /api/v1/warehouse-management/cross-dock-tasks`
- `GET /api/v1/warehouse-management/cross-dock-tasks`
- `GET /api/v1/warehouse-management/cross-dock-tasks/{id}`
- `GET /api/v1/warehouse-management/cross-dock-tasks/{id}/history`
- `POST /api/v1/warehouse-management/cross-dock-tasks/{id}/confirm-source-bin`
- `POST /api/v1/warehouse-management/cross-dock-tasks/{id}/confirm-item`
- `POST /api/v1/warehouse-management/cross-dock-tasks/{id}/confirm-destination-bin`
- `POST /api/v1/warehouse-management/cross-dock-tasks/{id}/resolve-exception`
- `POST /api/v1/warehouse-management/cross-dock-tasks/{id}/complete`
- `POST /api/v1/warehouse-management/cross-dock-tasks/{id}/cancel`

## Database Candidates

`warehouse_management.CrossDockTask` / `warehouse_management.CrossDockHistoryEntry` - same schema, same-module
FK to `WarehouseTask` only, no cross-module FK.

## Acceptance Criteria

- Given a `Receiving` Bin and a `Staging` Bin, when Created, then a linked `WarehouseTask`
  (`TaskType == CrossDock`) exists with matching Source/Destination Bins.
- Given a `SourceBinId` whose Bin is `BinType == Storage`, when Created, then
  `CROSS_DOCK_SOURCE_MUST_BE_RECEIVING` is thrown.
- Given a `DestinationBinId` whose Bin is `BinType == Receiving`, when Created, then
  `CROSS_DOCK_DESTINATION_MUST_BE_STAGING_OR_SHIPPING` is thrown.
- Given all three confirmations recorded without mismatch, then `Status == Confirmed`; given Complete is
  then called, then `Status == Completed` and the linked `WarehouseTask.Status == Completed`.
- Given a Source Bin confirmation with a different Bin than recorded, then `Status == Exception` with
  `CROSS_DOCK_SOURCE_BIN_MISMATCH`.
- Given an Item confirmation with a different Product than the Task's own `ProductId`, then
  `CROSS_DOCK_PRODUCT_MISMATCH` is thrown and no state changes.
- Given an `RfScanCommandDispatched` notification whose `TargetEntityType ==
  "WarehouseManagement.CrossDockTask"` and a `Value` field matching the Task's `DestinationBinId`, then
  `ConfirmCrossDockDestinationBinCommand` is invoked (not Source).
- Given a `CrossDockTask` belonging to another Company, when read/confirmed/completed by a caller in a
  different Company, then `EntityNotFoundException` is thrown.

## Edge Cases

- A Bin scan whose Code matches neither the Task's `SourceBinId` nor `DestinationBinId`: treated as a
  Source-Bin-confirmation attempt by convention (Business Rule 11), surfacing `CROSS_DOCK_SOURCE_BIN_MISMATCH`
  rather than being silently dropped - an operator scanning the wrong Bin entirely still gets a visible
  Exception, not silence.
- Resolving an Exception when only one or two of the three facts were ever confirmed: still simply resets to
  `Identified`, discarding whatever partial confirmations existed - harmless, mirrors Put-away's own
  identical Edge Case.
- A `RfScanCommandDispatched` notification whose `TargetEntityType` is anything other than
  `"WarehouseManagement.CrossDockTask"`, or whose `TargetEntityId` does not resolve: silently ignored.

## Unit Test

- `CrossDockTaskTests`: Create guards, three-way confirmation Directed-mismatch handling (Source/Item/
  Destination each independently), Product-mismatch rejection, Exception resolution clearing all three
  confirmations, Complete guard, Cancel guard (non-terminal only).

## Integration Test

- `CrossDockTaskRepositoryTests`: round-trip persistence.
- `CrossDockPermissionTests`: reflection-based, all 8 permissions.
- `CrossDockCompanyGuardTests`: cross-company isolation.
- `CrossDockPipelineEndToEndTests`: BinType validation at Create (both positive and rejection cases); full
  Create → ConfirmSourceBin → ConfirmItem → ConfirmDestinationBin → Confirmed → Complete lifecycle asserting
  the linked `WarehouseTask` also reaches `Completed`; each of the three mismatch→Exception paths;
  ResolveException reset; Cancel from each non-terminal state.
- `CrossDockRfScanIntegrationTests`: publishes a real `RfScanCommandDispatched` notification (GTIN-shaped and
  two Value-shaped payloads - one matching Source, one matching Destination) through MediatR and asserts the
  correct Confirm command executed.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `CrossDock/` folder inside the existing `ERP.Modules.WarehouseManagement.*` projects, sibling to `Bins/`,
`WarehouseTasks/`, `PutAway/`, `Picking/`, `Waves/` - same module, same schema, direct same-module reference
to `Bin`/`IBinRepository`/`WarehouseTask`/`IWarehouseTaskRepository` (no HTTP hop). `WarehouseTaskType` gains
`CrossDock = 4`; `WarehouseTask.ValidateBinRequirement` gains one additive `case` requiring both Bins
(identical body to the existing `Movement`/`Replenishment` case - could share the same `case` label).

## Aggregate shape

| CrossDockTask (`CompanyOwnedAggregateRoot<Guid>`, `warehouse_management` schema) | |
|---|---|
| WarehouseTaskId | Guid, immutable, same-module FK to `WarehouseTask` |
| SourceBinId / DestinationBinId | Guid / Guid, both immutable |
| Status | `CrossDockTaskStatus`: Identified=0, Confirmed=1, Exception=2, Completed=3, Cancelled=4 |
| IsSourceBinConfirmed / IsItemConfirmed / IsDestinationBinConfirmed | bool / bool / bool |
| ConfirmedLotNumber / ConfirmedBatchNumber / ConfirmedSerialNumbers | string? / string? / string? |
| ExceptionReason | string? |
| SourceReferenceType / SourceReferenceId | string? / Guid? |
| DemandReferenceType / DemandReferenceId | string? / Guid? |
| Remark | string? |

No owned child entities - flat, same shape discipline as `Bin`/`WarehouseTask`/`PutAwayTask`.

## CQRS shape

Commands: `CreateCrossDockTaskCommand`, `ConfirmCrossDockSourceBinCommand`, `ConfirmCrossDockItemCommand`,
`ConfirmCrossDockDestinationBinCommand`, `ResolveCrossDockExceptionCommand`, `CompleteCrossDockTaskCommand`,
`CancelCrossDockTaskCommand`. Queries: `GetCrossDockTaskByIdQuery`, `SearchCrossDockTasksQuery`,
`GetCrossDockTaskHistoryQuery`.

## Cross-module event subscription

`CrossDockRfScanConfirmationHandler : INotificationHandler<RfScanCommandDispatched>` (Application layer,
referencing only `ERP.BuildingBlocks.Application.RfDevice`, never `ERP.Modules.RfDevice.*`) - filters
`TargetEntityType`, resolves the Task, inspects `ParsedFields` for a `GTIN` key (Item) vs. a `Value` key
(Bin - then further resolved to Source vs. Destination by comparing the scanned Bin's own Id against the
Task's two recorded Bin Ids, Business Rule 11), re-dispatches via `ISender`.

## Module boundary confirmation

Zero new cross-module ports. `module-boundary-standard.md`'s "Warehouse Management Module" section gains
"Cross Dock (Receiving→Staging/Shipping moves, groups no Pick Lists, never writes to PickList/PickListLine)"
under Owns - no change to its May Read/Write/Never Updates lists.

## Integration Points (future sprints, not built now)

- Automatic Cross Dock opportunity identification (matching an incoming Goods Receipt line against
  outstanding Shipment/Pick List demand in real time) requires Purchase's `GoodsReceipt` to first create a
  `WarehouseTask`/publish an event Warehouse Management can react to - neither exists today (Goods Receipt
  posts straight to Inventory). A future sprint could add this the same way Put-away's own "Integration
  Points" already proposed a `GoodsReceiptWorkflowOutcomeHandler` calling into Warehouse Management.
- Reconciling a `DemandReferenceType`/`DemandReferenceId` pointing at a `PickListLine` back onto that Line
  (auto-Short-Picking it once the Cross Dock Task completes) is deliberately not built (Business Rule 8) -
  a future sprint could subscribe to `CrossDockTaskCompleted` from Picking's own module the same way Wave
  subscribes to `PickListCompleted`, calling `ShortPickPickListLineCommand` automatically.
- With Cross Dock complete, all named Phase 6 features from MODULES.md's own Warehouse Management list have
  now been implemented in some form (Picking/Packing/Loading/Put Away/Dock/Bin Location/Wave Picking/Cross
  Dock/Warehouse Task/Barcode/RF Device) except Packing/Loading/Dock, which remain informally represented
  inside Sales' own Shipment Detail screen, per this phase's original Objective statement - out of scope for
  this sprint, tracked in Backlog if ever promoted to their own sprint.

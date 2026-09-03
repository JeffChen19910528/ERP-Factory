# Picking

## Business Goal

Turn a Shipment's own "which Products, how much, from where" into a directed or manual, confirmable,
short-pick-aware, exception-aware physical picking process - closing the loop between Sales' `Shipment`
aggregate (whose `Status = Picking` / `GeneratePickList()` / `ConfirmPicking()` already exist but are today
purely self-contained, with no actual Warehouse execution behind them), Bin / Location Management, Warehouse
Task's own `Picking` `TaskType` (created in the Warehouse Task sprint but never fleshed out with
confirmation/short-pick/exception logic - the exact same "modeled but not yet operated" gap Put-away closed
for the `PutAway` `TaskType`), Barcode Foundation, and RF Device Foundation. This is Phase 6's fourth
business-feature sprint and the platform's **first real cross-module orchestration in the other direction**:
every prior Phase 6 sprint only ever *read* another module (`IWarehouseValidationService`/
`IProductValidationService`); Picking Completion must *write back* to Sales (`Shipment.ConfirmPicking()`) -
this is deliberately structured as an outbound HTTP call through a new Warehouse-owned port, never a shared
DbContext or direct repository reference, per `module-boundary-standard.md`.

## Actors

- **Warehouse Supervisor** - creates a Pick List for a Shipment already in `Picking` status, choosing a
  Picking Strategy; reports/resolves flagged Exceptions; performs Short Pick when a line cannot be fully
  fulfilled.
- **Warehouse Staff** - scans (via an RF handheld) or manually confirms the Source Bin and the item
  (Product/Lot/Batch/Serial) being picked, and the quantity actually picked; completes the Pick List once
  every line reaches a terminal per-line outcome.
- **RF Device Foundation** - the source of `RfScanCommandDispatched` when a handheld's scan has been
  successfully parsed by Barcode Foundation (same shared notification Put-away already consumes).
- **Sales module** - owns the `Shipment` aggregate this feature reads from (to create a Pick List) and writes
  back to (to confirm picking is done). Picking never touches Sales' database directly.

## Preconditions

- Bin / Location Management, Warehouse Task, Barcode Foundation, RF Device Foundation, and Put-away (this
  session's five prior Phase 6 sprints) are all complete - verified before starting.
- `WarehouseTask`'s own `Picking` `TaskType` already models the Bin requirement (Source Bin required,
  Destination Bin not required - `WarehouseTask.ValidateBinRequirement`) - reused unchanged.
- A Sales `Shipment` already exists with `Status == Picking` (set by Sales' own pre-existing
  `POST /api/v1/sales/shipments/{id}/pick-list` / `GeneratePickListCommand` - **not** orchestrated by this
  feature; a Warehouse Supervisor triggers that Sales action first, exactly as today, then separately creates
  a Warehouse Management Pick List against the same Shipment).

## Input

- **Create Pick List**: `ShipmentId`, `PickingStrategy` (`Directed`/`Manual`), optional `ZoneCode` (Directed
  bin-suggestion hint, mirrors Put-away's `ZoneBased` strategy). Lines are never hand-typed - derived from the
  referenced Shipment's own `ShipmentLine`s (`ProductId`, `Quantity`) via the same-module
  `IShipmentReadService` HTTP port (Business Rule 2).
- **Confirm Pick Line** (partial or full): `PickListLineId`, confirmed `SourceBinId` (by Code) or typed Bin
  Code, `Quantity` picked *this call*, optional `LotNumber`/`BatchNumber`/`SerialNumbers` - either typed
  manually (a direct API call) or arriving automatically via a parsed RF scan.
- **Short Pick**: `PickListLineId`, `ShortPickReason` - an explicit "I cannot pick the remaining quantity"
  declaration.
- **Report Exception** / **Resolve Exception**: `PickListLineId`, `ExceptionReason` (report) or no payload
  (resolve - an actor decision to accept the confirmed reality and retry).
- **Complete Pick List**: no payload - requires every Line already in a terminal state.

## Business Rules

1. **`PickList`/`PickListLine` is a Company-owned aggregate** (`Domain/Picking/`, sibling to `Bin`/
   `WarehouseTask`/`PutAway` inside the same `ERP.Modules.WarehouseManagement.*` projects). Unlike Put-away
   (a thin companion to one pre-existing `WarehouseTask`), Picking is naturally a **header-and-lines
   document** - one Shipment maps to one Pick List, one Shipment Line maps to one `PickListLine`. Each
   `PickListLine`, at Create time, spawns exactly one linked `WarehouseTask` (`TaskType = Picking`,
   `SourceBinId` = the line's own `SuggestedBinId`, `ProductId`, `Quantity` = `RequestedQuantity`) - the same
   "generic execution record, business-feature-specific companion state" split Put-away already established,
   just inverted (the companion here is the aggregate root; `WarehouseTask` is the child reference).
2. **Pick List Lines are always derived, never hand-typed** - `CreatePickListCommandHandler` loads the
   Shipment's own lines via a new same-module `IShipmentReadService` HTTP port (`GET
   /api/v1/sales/shipments/{id}`), one `PickListLine` per `ShipmentLine` (`ShipmentLineId`, `ProductId`,
   `RequestedQuantity` copied verbatim - mirrors RFQ's own `RfqLineDerivation` precedent of deriving lines
   from a source document rather than accepting caller-supplied ones). **One Pick List per Shipment**
   (`ShipmentId` immutable, unique) - re-picking a Shipment (e.g. after a Cancel) requires a new Shipment, not
   a second Pick List against the same one.
3. **Picking Strategy decides each Line's Suggested Bin at Create time**:
   - `Directed`: the first `Active` Bin of `BinType` `Picking`/`Storage` in the Shipment's own `WarehouseId`,
     optionally filtered to the caller-supplied `ZoneCode` - the same documented proxy-for-real-location
     Put-away's own `NearestEmptyBin`/`ZoneBased` strategies already use (`BinSuggestionPolicy`, reused
     unchanged), since **no Bin-level Inventory quantity exists yet** (Warehouse Task's own Business Rule 7,
     Bin / Location Management's own Business Rule 6 - this platform genuinely cannot yet answer "which Bin
     actually holds this Product's stock"; Directed Picking here directs to *a* plausible Bin of the right
     type, not provably *the* Bin with available stock - see "Integration Points"). `IsDirected = true` on
     every resulting `PickListLine`.
   - `Manual`: `SuggestedBinId` is left null at Create time - the picker chooses which Bin to pick from on the
     floor, and whatever Bin is confirmed is accepted without a mismatch check (`IsDirected = false`).
   This is what distinguishes **Directed Picking** from **Manual Picking** - one `PickingStrategy` field on
   the header, applied uniformly to every derived Line, not two different command types (mirrors Put-away's
   own `IsDirected` reasoning exactly).
4. **Partial Picking and Short Pick are the same underlying mechanism**: `ConfirmPickListLineCommand` may be
   called more than once per Line, each call adding its own `Quantity` to `PickedQuantity` (never exceeding
   `RequestedQuantity` - `PICK_QUANTITY_EXCEEDS_REQUESTED`). A Line reaches `Picked` only once
   `PickedQuantity == RequestedQuantity`. **Short Pick** (`ShortPickPickListLineCommand`) is the explicit,
   separate action that freezes a Line at whatever `PickedQuantity` it has already reached (including zero) as
   a terminal `ShortPicked` outcome, with a required `ShortPickReason` - the only way a Line can reach a
   terminal state without fulfilling its full `RequestedQuantity`. Partial Picking without ever calling Short
   Pick simply leaves a Line `InProgress` indefinitely (Pick List Completion blocks on it - Business Rule 8).
5. **Bin confirmation**: the confirmed Bin (found by Code, scoped to the Shipment's own Warehouse via the
   same-module `IBinRepository`) is compared against the Line's `SuggestedBinId`.
   - If `IsDirected` and the confirmed Bin differs from `SuggestedBinId`: the Line is flagged `Exception`
     (`PICK_BIN_MISMATCH`) - Directed Picking must go exactly where directed, mirroring Put-away's own
     Business Rule 4 exactly.
   - If not `IsDirected` (Manual), or `SuggestedBinId` is null: any confirmed Bin is accepted and recorded.
6. **Item confirmation has no upstream "expected" value to compare against, unlike Put-away.** `ShipmentLine`
   carries only `ProductId`/`Quantity` - Sales does not commit to a specific Lot/Batch/Serial before picking
   (no per-lot reservation exists on `Shipment`/`ShipmentLine` today). Confirmed `LotNumber`/`BatchNumber`/
   `SerialNumbers` are therefore **recorded as fact, not validated as a match** - whatever the picker
   scans/types is trusted as "this is what was physically picked" (last-scan-wins on repeated confirmations
   for the same Line, mirroring Put-away's own Edge Case). **Product is always validated**: a confirmation
   whose scanned/typed Product does not match `PickListLine.ProductId` is rejected outright
   (`PICK_PRODUCT_MISMATCH`) - picking the wrong Product is never silently accepted, the one hard validation
   Barcode scanning must perform here (see also "Barcode scan shall validate" in the sprint's own
   instructions - Product and Quantity are structurally enforced by this aggregate; Shipment/Source Bin are
   enforced by Application-layer loads/`IBinRepository` lookups before the aggregate method is ever called;
   Lot/Batch/Serial are captured, not enforced, per this Business Rule).
7. **Exception Handling covers two distinct triggers**: (a) a **system-detected** Bin mismatch under Directed
   Picking (Business Rule 5, automatic); (b) a **staff-reported** blocking issue via
   `ReportPickExceptionCommand` (e.g. `"PICK_STOCK_NOT_FOUND"`, `"PICK_DAMAGED_GOODS"` - free-form reason
   codes, this feature does not enumerate a closed set) for anything the floor encounters that isn't a simple
   quantity shortfall (that's Short Pick, Business Rule 4). Either trigger moves the Line to `Exception`. A
   Supervisor calls `ResolvePickListLineExceptionCommand` to clear it, which **discards** any partial
   confirmation on that Line (`ConfirmedBinId`/`ConfirmedLotNumber`/`ConfirmedBatchNumber`/
   `ConfirmedSerialNumbers` reset to null) and returns it to `Pending` - `PickedQuantity` accumulated from
   *prior successful* confirm calls is **not** discarded (unlike Put-away, where Exception resets the whole
   confirmation pair; here, a mismatch on attempt N of a multi-call partial pick must not erase attempts
   1..N-1's already-good quantity) - a deliberate, documented divergence from Put-away's own Business Rule 6.
8. **Picking Completion**: `CompletePickListCommand` requires every `PickListLine` to already be in a
   terminal per-line state (`Picked` or `ShortPicked` - **not** `Pending`/`InProgress`/`Exception`), else
   `BusinessRuleViolationException` (`PICK_LIST_HAS_INCOMPLETE_LINES`). On success: `PickList.Status =
   Completed`; every Line's own linked `WarehouseTask.Complete()` is called in the same handler (same module,
   no HTTP hop, mirrors Put-away's own same-handler `WarehouseTask` completion); and - the one new direction
   of cross-module call this feature introduces - a new `IShipmentPickingService.ConfirmPickingAsync(shipmentId)`
   HTTP port calls Sales' own pre-existing `PATCH /api/v1/sales/shipments/{id}/confirm-picking`
   (`ConfirmPickingCommand`, `Picking` → `Packing`). **This never calls Inventory's Posting Service** -
   identical reasoning to Warehouse Task's/Put-away's own guarantee: no Bin-level On-Hand tracking exists to
   post against; whatever Warehouse-level quantity effect the Shipment itself eventually causes remains
   Sales'/Inventory's own concern at Ship time, outside this feature's scope. **"Shipment status changes only
   after Picking completion"** is satisfied structurally - nothing in this feature calls Sales' `confirm-picking`
   endpoint before every Line is terminal, and Sales' own `Picking` → `Packing` transition is the *only* Shipment
   write this module ever performs.
9. **RF Integration - Picking subscribes to `RfScanCommandDispatched`, never the reverse.** Reuses the exact
   shared notification and subscription shape Put-away's own Business Rules 8-11 established
   (`ERP.BuildingBlocks.Application.RfDevice.RfScanCommandDispatched`, filtered on
   `TargetEntityType == "WarehouseManagement.PickListLine"`, `TargetEntityId` resolving to a `PickListLine`).
   Scan-role inference mirrors Put-away's own heuristic (`ParsedFields` containing a `GTIN` key = an Item
   scan → `ConfirmPickListLineCommand`'s Product/Lot/Batch/Serial fields; any other scan = a Bin scan → the
   same command's Bin field) with one addition Put-away didn't need: **Quantity**. If `ParsedFields` carries a
   numeric GS1 Application Identifier 30 ("Variable Count") value, that value is used as the confirmed
   `Quantity`; otherwise each scan event defaults to `Quantity = 1` (a picker scans the same item N times for
   N units) - a documented, deliberate simplification, not a Barcode Foundation change. Manual confirmation
   (typing a Bin Code / Quantity / Lot / Batch / Serial directly) and RF-scan confirmation share the exact
   same `ConfirmPickListLineCommand`/`ShortPickPickListLineCommand` handlers - no duplicated confirmation
   logic between the automated and manual paths, mirroring Put-away's own Business Rule 11.
10. **No Workflow-module approval routing** - mirrors every prior Phase 6 sprint's own "no Workflow"
    decision (Bin, Warehouse Task, Put-away); Picking's own explicit per-line Status state machine plus
    Exception handling is what satisfies this platform's general "Workflow Integration"
    Definition-of-Completion line item here.
11. **Cancel**: `PickList` may be Cancelled only while `Status == Pending` (no Line yet confirmed/started) -
    once any Line has recorded a confirmation, cancelling requires cancelling the underlying Shipment instead
    (out of this feature's scope - Sales' own `Cancel Shipment` action already exists). This is a narrower
    Cancel window than `WarehouseTask`'s own "Cancel from any non-terminal state," a deliberate restriction
    since a Pick List's per-line `WarehouseTask`s are already `InProgress`/linked to real picked quantity by
    that point and an uncoordinated Cancel would leave partially-picked stock state inconsistent with the
    Shipment's own `Picking` status.

## Constraints

- `PickList.ShipmentId` is immutable after Create; the referenced Shipment must exist, belong to the same
  Company, and have `Status == Picking` at Create time (validated via the new `IShipmentReadService`, not
  re-validated on every subsequent Line action).
- `PickList.PickingStrategy` is immutable after Create - a strategy change is Cancel-and-recreate (mirrors
  Put-away's own `Strategy` immutability), available only within the narrow Cancel window (Business Rule 11).
- `PickListLine.WarehouseTaskId` is set once, at Create, and is never null afterward, immutable thereafter.
- This sprint introduces exactly **one** new cross-module HTTP port pair: `IShipmentReadService` (read, used
  at Create) and `IShipmentPickingService` (write, used at Complete) - both new, Warehouse-owned,
  module-local copies per the established no-shared-library convention, both backed by Sales' own already
  existing public REST endpoints (no new Sales endpoint required). `IWarehouseValidationService`/
  `IProductValidationService`/`IBinRepository`/`IBinSearchReadStore`/`IWarehouseTaskRepository` are all reused
  unchanged from prior Phase 6 sprints.
- `module-boundary-standard.md`'s "Sales Module" section is missing `Shipment` under its own "Owns" list
  (only `ShipmentRequest` is listed, even though a public `Shipment` API already exists and is documented
  under "Public APIs") - a pre-existing documentation gap, not introduced by this feature, called out here so
  the Architecture step corrects it alongside adding Warehouse Management's own new "May Read: Sales
  (Shipment)" line.

## Dependencies

- Bin (`IBinRepository`/`IBinSearchReadStore`, reused unchanged - same module, direct DI).
- Warehouse Task (`IWarehouseTaskRepository`, reused unchanged - same module, direct DI; one `WarehouseTask`
  created per `PickListLine` at Create time).
- Put-away's `BinSuggestionPolicy` (Domain service) - reused unchanged for Directed Picking's Bin suggestion
  (same "first Active candidate, optionally Zone-filtered" logic, no new policy needed).
- `IWarehouseValidationService`/`IProductValidationService` (reused unchanged from Bin/Warehouse
  Task/Put-away).
- **New**: `IShipmentReadService`/`IShipmentPickingService` (Warehouse-owned HTTP ports to Sales' public
  Shipment API).
- RF Device Foundation, indirectly, via the existing shared
  `ERP.BuildingBlocks.Application.RfDevice.RfScanCommandDispatched` notification - **no** project reference
  to `ERP.Modules.RfDevice.*` anywhere (reused unchanged from Put-away).
- Audit (`IAuditableCommand` on every command).
- Permission module (new `WarehouseManagement.Picking.*` permissions).
- Explicitly **not** a dependency: Inventory's Posting Service, Sales' `SalesOrder`/`InventoryReservation`
  aggregates directly (only `Shipment`, via the two new ports above).

## Workflow

Header (`PickList`):

```
(Create - Shipment must be Status=Picking) --> Pending
Pending --(first Line confirmation)--> InProgress
Pending --Cancel--> Cancelled
InProgress --(every Line terminal: Picked or ShortPicked)--> Completed (calls Sales confirm-picking)
```

Per-Line (`PickListLine`):

```
(Create, strategy resolves a Suggested Bin for Directed, null for Manual) --> Pending
Pending/InProgress --(partial or full Confirm, no mismatch)--> InProgress (if PickedQuantity < Requested)
                                                              --> Picked (if PickedQuantity == Requested)
Pending/InProgress --(Bin mismatch under Directed, or Product mismatch)--> Exception
Pending/InProgress --ReportException--> Exception
Pending/InProgress/Exception --ShortPick--> ShortPicked (terminal, PickedQuantity frozen)
Exception --ResolveException--> Pending (prior successful PickedQuantity retained)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `WarehouseManagement.Picking.Create` | Create a Pick List from a Shipment |
| `WarehouseManagement.Picking.Read` | Read/search Pick Lists and Lines |
| `WarehouseManagement.Picking.Confirm` | Confirm a Line's Bin/Item/Quantity (manual path) |
| `WarehouseManagement.Picking.ShortPick` | Short Pick a Line |
| `WarehouseManagement.Picking.ReportException` | Report a Line Exception |
| `WarehouseManagement.Picking.ResolveException` | Clear a flagged Line Exception |
| `WarehouseManagement.Picking.Complete` | Complete a Pick List (all Lines terminal) |
| `WarehouseManagement.Picking.Cancel` | Cancel a Pending Pick List |

RF-scan-driven confirmation reuses `Confirm`'s own command handler internally - no separate "confirm via
scan" permission exists; the RF Device scan submission itself is already gated by `RfDevice.Scan.Submit`/
`.Sync`, mirroring Put-away's own precedent exactly.

## Required Data

PickList: `Id`, `TenantId`, `CompanyId`, `ShipmentId`, `WarehouseId`, `PickingStrategy`, `Status`, `Remark`,
`CreatedAt`/`By`, `UpdatedAt`/`By`, `RowVersion`.

PickListLine (owned entity of PickList): `Id`, `ShipmentLineId`, `ProductId`, `RequestedQuantity`,
`PickedQuantity`, `SuggestedBinId` (nullable), `IsDirected`, `WarehouseTaskId`, `LineStatus`,
`ConfirmedBinId` (nullable), `ConfirmedLotNumber`/`ConfirmedBatchNumber`/`ConfirmedSerialNumbers` (all
nullable), `ShortPickReason` (nullable), `ExceptionReason` (nullable).

## API Candidates

- `POST /api/v1/warehouse-management/pick-lists`
- `GET /api/v1/warehouse-management/pick-lists`
- `GET /api/v1/warehouse-management/pick-lists/{id}`
- `POST /api/v1/warehouse-management/pick-lists/{id}/lines/{lineId}/confirm`
- `POST /api/v1/warehouse-management/pick-lists/{id}/lines/{lineId}/short-pick`
- `POST /api/v1/warehouse-management/pick-lists/{id}/lines/{lineId}/report-exception`
- `POST /api/v1/warehouse-management/pick-lists/{id}/lines/{lineId}/resolve-exception`
- `POST /api/v1/warehouse-management/pick-lists/{id}/complete`
- `POST /api/v1/warehouse-management/pick-lists/{id}/cancel`

No new Sales endpoint required - `GET /api/v1/sales/shipments/{id}` and
`PATCH /api/v1/sales/shipments/{id}/confirm-picking` already exist and are reused as-is.

## Database Candidates

`warehouse_management.PickList` / `warehouse_management.PickListLine` - same schema as `Bin`/`WarehouseTask`/
`PutAwayTask`, no cross-module FK to Sales (`ShipmentId`/`ShipmentLineId` are loosely-validated Guids, per
`module-boundary-standard.md`); same-module FK from `PickListLine` to `WarehouseTask`.

## Acceptance Criteria

- Given a Shipment with `Status == Picking` and 2 lines, when a Pick List is Created with `Directed`
  strategy, then 2 `PickListLine`s and 2 linked `WarehouseTask`s (`TaskType = Picking`) exist, each Line's
  `SuggestedBinId` set and `IsDirected == true`.
- Given a Directed Line, when Confirm is called with a different Bin's Code than suggested, then the Line
  moves to `Exception` with `PICK_BIN_MISMATCH`.
- Given a Manual Line (`SuggestedBinId == null`), when Confirm is called with any Bin, then no mismatch is
  raised and `ConfirmedBinId` reflects the actual scan.
- Given a Line with `RequestedQuantity == 10`, when Confirm is called twice with `Quantity = 6` then
  `Quantity = 4`, then `PickedQuantity == 10` and `LineStatus == Picked` after the second call (Partial
  Picking accumulates correctly).
- Given a Line with `RequestedQuantity == 10` and `PickedQuantity == 4`, when Short Pick is called with a
  reason, then `LineStatus == ShortPicked`, `PickedQuantity` remains `4`, and the Line counts as terminal for
  Pick List Completion purposes.
- Given a Pick List with at least one Line still `Pending`/`InProgress`/`Exception`, when Complete is called,
  then `BusinessRuleViolationException` (`PICK_LIST_HAS_INCOMPLETE_LINES`) is thrown and Sales' Shipment is
  never called.
- Given every Line `Picked` or `ShortPicked`, when Complete is called, then `PickList.Status == Completed`,
  every linked `WarehouseTask.Status == Completed`, and Sales' `PATCH .../confirm-picking` was called exactly
  once for the Pick List's own `ShipmentId`.
- Given an `RfScanCommandDispatched` notification whose `TargetEntityType ==
  "WarehouseManagement.PickListLine"` and `ParsedFields` contains a `GTIN` key, then
  `ConfirmPickListLineCommand` is invoked with the Product/Lot/Batch/Serial fields populated (not the Bin
  field).
- Given a `PickList`/`PickListLine` belonging to another Company, when read/confirmed/completed by a caller
  in a different Company, then `EntityNotFoundException` is thrown.

## Edge Cases

- A Line confirmed with a Product that does not match `PickListLine.ProductId`: rejected as
  `PICK_PRODUCT_MISMATCH` before any quantity/Bin/Lot recording happens - never partially applied.
- A confirm call whose `Quantity` would push `PickedQuantity` above `RequestedQuantity`: rejected
  (`PICK_QUANTITY_EXCEEDS_REQUESTED`), no partial application of the excess (the caller must Confirm the
  correct remaining amount, or explicitly Short Pick the shortfall/overage exception through a Supervisor
  decision rather than this Line silently over-fulfilling).
- Two Item scans in a row for the same Line with no Bin scan between them (RF path): the second Item
  confirmation overwrites `ConfirmedLotNumber`/`ConfirmedBatchNumber`/`ConfirmedSerialNumbers`
  (last-scan-wins), mirroring Put-away's own identical Edge Case; `PickedQuantity` still only accumulates by
  the scan's own Quantity contribution, never double-counted by a repeated Lot/Batch/Serial scan alone.
- Resolving an Exception restores `Pending`, not `InProgress`, even if `PickedQuantity > 0` already - the
  Line's own displayed Status always reflects "needs another confirmation attempt," while the already-banked
  `PickedQuantity` is preserved underneath (Business Rule 7).
- A `RfScanCommandDispatched` notification whose `TargetEntityType` is anything other than
  `"WarehouseManagement.PickListLine"`, or whose `TargetEntityId` does not resolve to an existing
  `PickListLine`: silently ignored (mirrors Put-away's own identical handling - not every scan on the
  platform targets Picking).
- `CompletePickListCommand` succeeding on every Line/`WarehouseTask` locally but Sales' `confirm-picking` call
  failing (network/HTTP error): the transaction is not committed - `PickList.Status` remains `InProgress`
  (not `Completed`), safe to retry Complete once Sales is reachable again. This mirrors Purchase's own
  "partial-posting failure leaves the document non-terminal, safe to retry" precedent (Goods Receipt/Purchase
  Return), applied here to an outbound call instead of Inventory's idempotent posting endpoint - retrying
  Complete calls Sales' `confirm-picking` again, which is itself idempotent (a Shipment already in `Packing`
  simply stays there / returns a no-op, per Sales' own existing status-guard convention on every transition
  command in this platform).

## Unit Test

- `PickListTests`: Create guards (Shipment must be `Picking` status - validated at Application layer, not
  reflected in the Domain constructor itself, which only guards `ShipmentId`/at-least-one-Line), Cancel guard
  (`Status == Pending` only).
- `PickListLineTests`: Bin confirmation Directed/Manual mismatch handling, Product-mismatch rejection,
  Quantity accumulation and over-Requested rejection, Short Pick guard clauses, Exception
  report/resolve (including `PickedQuantity` retention across Resolve), Line-terminal-state detection.

## Integration Test

- `PickListRepositoryTests`: round-trip persistence including owned `PickListLine` collection.
- `PickingPermissionTests`: reflection-based policy assertions for all 8 permissions.
- `PickingCompanyGuardTests`: cross-company isolation.
- `PickListPipelineEndToEndTests`: Create (Directed and Manual) → Confirm (partial then full) → Picked →
  Complete (asserting linked `WarehouseTask`s reach `Completed` and Sales' `IShipmentPickingService` was
  invoked exactly once); Directed Bin-mismatch Exception; Product-mismatch rejection; Short Pick path;
  Complete blocked while a Line is non-terminal; ResolveException retains prior `PickedQuantity`.
- `PickRfScanIntegrationTests`: publishes a real `RfScanCommandDispatched` notification (GTIN-shaped and
  Value-shaped payloads, including one with a GS1 AI 30 Quantity field) through MediatR and asserts the
  correct fields were populated on the resulting `ConfirmPickListLineCommand` and the `PickListLine` state
  updated - proving the cross-module event subscription works end-to-end, mirroring
  `PutAwayRfScanIntegrationTests`.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Picking/` folder inside the existing `ERP.Modules.WarehouseManagement.*` projects, sibling to `Bins/`,
`WarehouseTasks/`, `PutAway/` - same module, same schema, direct same-module reference to
`Bin`/`IBinRepository`/`IBinSearchReadStore`/`WarehouseTask`/`IWarehouseTaskRepository`/`BinSuggestionPolicy`
(no HTTP hop for any of those). Two new cross-module HTTP ports live in
`Application/Common/Ports/IShipmentReadService.cs` and `IShipmentPickingService.cs`, implemented in
`Infrastructure/ExternalServices/HttpShipmentReadService.cs` /
`HttpShipmentPickingService.cs` - same pattern as `HttpWarehouseValidationService`/
`HttpProductValidationService`, calling Sales' already-existing public REST endpoints.

## Aggregate shape

| PickList (`CompanyOwnedAggregateRoot<Guid>`, `warehouse_management` schema) | |
|---|---|
| ShipmentId | Guid, immutable, unique per Company |
| WarehouseId | Guid, immutable (copied from the Shipment at Create) |
| PickingStrategy | `PickingStrategy`: Directed=0, Manual=1 - immutable |
| Status | `PickListStatus`: Pending=0, InProgress=1, Completed=2, Cancelled=3 |
| Remark | string? |
| Lines | owned `IReadOnlyCollection<PickListLine>` |

| PickListLine (owned entity, not its own aggregate root) | |
|---|---|
| ShipmentLineId | Guid, immutable |
| ProductId | Guid, immutable |
| RequestedQuantity | decimal, immutable |
| PickedQuantity | decimal, mutable (accumulates) |
| SuggestedBinId | Guid?, set at Create per strategy |
| IsDirected | bool, immutable |
| WarehouseTaskId | Guid, set at Create, immutable thereafter |
| LineStatus | `PickListLineStatus`: Pending=0, InProgress=1, Picked=2, ShortPicked=3, Exception=4 |
| ConfirmedBinId / ConfirmedLotNumber / ConfirmedBatchNumber / ConfirmedSerialNumbers | Guid? / string? / string? / string? |
| ShortPickReason / ExceptionReason | string? / string? |

Same shape discipline as `GoodsReceipt`/`GoodsReceiptLine` (Purchase) - the first Warehouse Management
aggregate to use an owned-child-collection shape rather than `Bin`/`WarehouseTask`/`PutAwayTask`'s flat
shape, because Picking is inherently a one-header-many-lines document sourced from another document
(`Shipment`), exactly like Purchase's own receipt/return documents are sourced from theirs.

## Domain services

`BinSuggestionPolicy` (Domain, already exists under `PutAway/`) is reused unchanged for Directed Picking's
per-Line Bin suggestion - no new policy class. `PickListLine`'s own quantity-accumulation and per-Line status
transition logic lives directly on the entity (mirrors `PutAwayTask`'s own self-contained transition
methods), not a separate service.

## CQRS shape

Commands: `CreatePickListCommand`, `ConfirmPickListLineCommand`, `ShortPickPickListLineCommand`,
`ReportPickExceptionCommand`, `ResolvePickListLineExceptionCommand`, `CompletePickListCommand`,
`CancelPickListCommand`. Queries: `GetPickListByIdQuery`, `SearchPickListsQuery`.

## Cross-module event subscription

`PickRfScanConfirmationHandler : INotificationHandler<RfScanCommandDispatched>` (Application layer,
referencing only `ERP.BuildingBlocks.Application.RfDevice`, never `ERP.Modules.RfDevice.*`) - filters by
`TargetEntityType == "WarehouseManagement.PickListLine"`, resolves the `PickListLine` by `TargetEntityId`,
inspects `ParsedFields` for a `GTIN` key (Item scan) vs. any other shape (Bin scan) exactly like
`PutAwayRfScanConfirmationHandler`, additionally reading an optional GS1 AI 30 quantity field, and
re-dispatches via `ISender` to `ConfirmPickListLineCommand` - zero duplicated confirmation logic between the
automated and manual paths.

## Cross-module outbound call (new direction)

`IShipmentReadService.GetShipmentAsync(shipmentId)` → `GET /api/v1/sales/shipments/{id}` (Create-time line
derivation and Status guard). `IShipmentPickingService.ConfirmPickingAsync(shipmentId)` →
`PATCH /api/v1/sales/shipments/{id}/confirm-picking` (Complete-time). Both are plain HTTP-client
Infrastructure adapters behind Application-owned interfaces, called from
`CreatePickListCommandHandler`/`CompletePickListCommandHandler` respectively - no shared library, no shared
DbContext, satisfying `module-boundary-standard.md`'s "never a shared repository reference across modules"
rule for the platform's first Warehouse-Management-writes-to-Sales interaction.

## Module boundary confirmation

`module-boundary-standard.md`'s "Warehouse Management Module" section gains "Picking" under Owns and "Sales
(Shipment, read-only + one status-confirmation write)" under May Read/Write; its own "Never Updates" list
keeps `Inventory`, `Purchase`, `Finance` unchanged (still never touched) and is clarified to read "never
updates Sales' Shipment fields directly - only via `IShipmentPickingService`'s single documented
transition." The "Sales Module" section's own "Owns" list gains the previously-missing `Shipment` entry
(Constraints section, pre-existing gap). Zero new cross-module ports beyond the two documented above; zero
project reference from `WarehouseManagement.*` to `ERP.Modules.Sales.*` or `ERP.Modules.RfDevice.*` (both
confirmed via direct grep once implemented).

## Integration Points (future sprints, not built now)

- Bin-level Inventory quantity tracking (the same gap Bin / Location Management, Warehouse Task, and
  Put-away's own specs already deferred) would let Directed Picking's Bin suggestion be provably correct
  ("the Bin that actually holds this Product's stock") instead of today's BinType/Zone proxy. Not built this
  sprint.
- A `Product ↔ GTIN` mapping does not exist anywhere in this platform (same gap Put-away's own Integration
  Points documented) - Item confirmation records whatever Lot/Batch/Serial is scanned but cannot validate the
  scanned GTIN is truly *this* Product's own GTIN beyond the Product-code match itself.
- Wave Picking (grouping multiple Shipments/Pick Lists into one coordinated release) and Cross Dock remain
  the two still-unstarted Phase 6 features after this sprint - this feature's `PickList` is deliberately
  scoped to exactly one Shipment, not a multi-Shipment wave, leaving Wave Picking free to compose multiple
  single-Shipment `PickList`s later rather than needing to redesign this aggregate.

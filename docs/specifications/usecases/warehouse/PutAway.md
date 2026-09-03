# Put-away

## Business Goal

Turn the physical act of shelving newly received (or otherwise relocated) stock into a directed,
confirmable, exception-aware process - closing the loop between Bin / Location Management, Warehouse Task's
own `PutAway` `TaskType` (created but not yet fleshed out with suggestion/confirmation logic), Barcode
Foundation, and RF Device Foundation. This is the **first real business-feature consumer** in this
platform's Foundation lineage: it both reuses the existing `Bin`/`WarehouseTask` aggregates in-module and,
for the first time, subscribes across module boundaries to a Foundation-sprint event
(`RfScanCommandDispatched`) that had no consumer until now.

## Actors

- **Warehouse Supervisor** - creates a Put-away Task (optionally from a Goods Receipt), choosing a
  Put-away Strategy; resolves flagged Exceptions.
- **Warehouse Staff** - scans (via an RF handheld) or manually confirms the Destination Bin and the
  item (Product/Lot/Batch/Serial) being put away; completes the task once confirmed.
- **RF Device Foundation** - the source of `RfScanCommandDispatched` when a handheld's scan has been
  successfully parsed by Barcode Foundation.
- **Barcode Foundation** - already integrated by RF Device (Put-away has no direct dependency on it at all -
  see Business Rule 8).

## Preconditions

- Bin / Location Management, Warehouse Task, Barcode Foundation, and RF Device Foundation (this session's
  four prior Phase 6 sprints) are all complete - verified before starting.
- `WarehouseTask`'s own `PutAway` `TaskType` already models the Bin requirement (Destination Bin required,
  Source Bin optional) - reused unchanged.

## Input

- **Create**: `WarehouseId`, `ProductId`, `Quantity`, optional `LotNumber`/`BatchNumber`/`SerialNumbers`,
  `PutAwayStrategy` (`FixedBin`/`NearestEmptyBin`/`ZoneBased`/`Manual`), an explicit `DestinationBinId` (only
  required for `FixedBin`/`Manual`; computed by strategy for `NearestEmptyBin`/`ZoneBased`), optional
  `ZoneCode` (for `ZoneBased`), optional `SourceReferenceType`/`SourceReferenceId` (e.g.
  `"Purchase.GoodsReceipt"` + its id).
- **Confirm Bin** / **Confirm Item**: either typed manually (a direct API call) or arriving automatically via
  a parsed RF scan.
- **Resolve Exception**: an actor decision to accept the confirmed reality and retry.

## Business Rules

1. **`PutAwayTask` is a Company-owned aggregate** (`Domain/PutAway/`, sibling to `Bin`/`WarehouseTask` inside
   the same `ERP.Modules.WarehouseManagement.*` projects), a **thin companion** to an existing `WarehouseTask`
   (`WarehouseTaskId`, immutable, same-module reference, no HTTP hop) - not a duplicate of it.
   `WarehouseTask` remains the canonical "what/where/qty" execution record for **every** `TaskType`;
   `PutAwayTask` owns only the concerns specific to Put-away: `Strategy`, `SuggestedBinId`, `IsDirected`,
   confirmation state, and Exception handling.
2. **Put-away Strategy decides the Suggested Bin at Create time - always, for every strategy**:
   - `FixedBin`: the caller's own explicit `DestinationBinId` is used verbatim (`IsDirected = true`).
   - `NearestEmptyBin`: the first `Active` Bin of `BinType` `Storage`/`Picking` in the Warehouse, ordered by
     `Code` - a documented proxy for real distance, since no physical layout/coordinate model exists in this
     platform (`IsDirected = true`).
   - `ZoneBased`: the first `Active` Bin in the Warehouse whose `ZoneCode` matches the caller-supplied
     `ZoneCode` (`IsDirected = true`).
   - `Manual`: the caller's own explicit `DestinationBinId` is used verbatim, but `IsDirected = false` - a
     Supervisor's initial best guess, which the operator on the floor may override at confirmation time
     without it being flagged as an Exception (Business Rule 5).
   Every strategy therefore always yields a concrete Bin at Create time - `WarehouseTask`'s own existing
   "PutAway requires a Destination Bin" invariant (Warehouse Task's Business Rule 2) is satisfied
   structurally, never bypassed. **Directed Put-away** = `IsDirected: true` (`FixedBin`/`NearestEmptyBin`/
   `ZoneBased`); **Manual Put-away** = `IsDirected: false` (`Manual`) - this is what distinguishes the two
   named capabilities, not two different command types.
3. **Confirmation requires two independent facts, tracked separately**: a **Bin confirmation** (the operator
   is physically at the correct shelf) and an **Item confirmation** (the operator is holding the correct
   Product/Lot/Batch/Serial). `PutAwayTask` reaches `Confirmed` only once **both** are recorded without a
   mismatch.
4. **Bin confirmation**: the confirming Bin (found by its `Code`, scoped to the Task's own Warehouse via the
   same-module `IBinRepository`) is compared against `SuggestedBinId`.
   - If `IsDirected` and the confirmed Bin differs from `SuggestedBinId`: `BusinessRuleViolationException`
     surfaces as an Exception (`PUT_AWAY_BIN_MISMATCH`) - Directed Put-away must go exactly where directed.
   - If not `IsDirected` (Manual): a different Bin than suggested is accepted and recorded as
     `ConfirmedBinId` - **not** an Exception; a Manual suggestion is a starting guess, not a mandate.
5. **Item confirmation**: the scanned/typed `LotNumber`/`BatchNumber`/`SerialNumbers` are compared (trimmed,
   case-insensitive) against the underlying `WarehouseTask`'s own recorded values - **any** field the
   `WarehouseTask` itself left blank has no expectation and always matches; any field it does carry must
   match exactly. A mismatch on **any** carried field is always an Exception (`PUT_AWAY_ITEM_MISMATCH`),
   regardless of `IsDirected` - putting away the wrong item is never acceptable, unlike a Bin substitution.
   Confirming *a* Product barcode is itself always evidence enough that an item was actually scanned; this
   platform has no `Product ↔ GTIN` mapping to validate the GTIN itself against (a real gap, not silently
   invented - see "Integration Points").
6. **Exception Handling**: either mismatch moves `PutAwayTask` to `Exception` with a reason. A Supervisor
   calls `ResolvePutAwayExceptionCommand` to clear it, which **discards** any partial confirmation and
   returns the Task to its pre-confirmation state (`Suggested`) - a fresh Bin+Item confirmation pair is
   always required after resolving, never a partial carry-over.
7. **Put-away Completion**: `CompletePutAwayTaskCommand` requires `PutAwayTask.Status == Confirmed`,
   transitions it to `Completed`, and - in the same Application-layer handler, same module, no HTTP hop -
   calls the linked `WarehouseTask`'s own existing `Complete()` method. **This never calls Inventory's
   Posting Service** - identical reasoning to Warehouse Task's own Business Rule 7: a Bin-to-Bin/dock-to-Bin
   move within one Warehouse has no Warehouse-level On-Hand effect to post; "Inventory Posting remains
   inside Inventory" is satisfied structurally (no Inventory-shaped port is ever injected into any handler
   in this feature, exactly like Warehouse Task's own guarantee).
8. **RF Integration - Put-away subscribes to `RfScanCommandDispatched`, never the reverse.** RF Device
   Foundation's own architecture rule is "RF only dispatches commands" - it has no knowledge that Put-away
   exists. To let a business feature subscribe to that event **without** taking a project reference on
   `ERP.Modules.RfDevice.Domain` (this platform's strict no-shared-library convention), a new shared
   notification, `ERP.BuildingBlocks.Application.RfDevice.RfScanCommandDispatched`, is introduced - the
   **exact same pattern** `ApprovalOutcomeAnnounced` already established for Workflow → any business module
   (`src/Shared/ERP.BuildingBlocks.Application/Workflow/ApprovalOutcomeAnnounced.cs`'s own doc comment: "so
   that any business module can react ... without taking a compile-time dependency on Workflow.Domain").
   RF Device's `SubmitScanCommandCommand`/`SyncScanCommandsCommand` handlers, after their own
   `SaveChangesAsync`, now additionally publish this shared notification directly via MediatR's `IPublisher`
   whenever a scan reaches `Dispatched` - a small, additive extension of RF Device's own already-built
   dispatch step (RF Device's internal, module-local `RfScanCommandDispatched` domain event is unchanged and
   untouched). This is the first time in this platform's history a Foundation sprint's own "no consumer yet"
   event gains a real consumer - see each Foundation module's own README "Integration Points" section, now
   partially closed for RF Device.
9. **RF Device also gains an optional `TargetEntityId` (Guid?)** alongside its existing `TargetEntityType`
   (string?) - a small, additive, backward-compatible column (mirroring this platform's own repeated
   "optional trailing field" rollout pattern - `UnitCost`, `CurrencyId`, `BatchNumber`-on-Issue, etc.).
   Without it, a scan could say *what kind* of entity it targets but never *which one* - insufficient for
   Put-away (or any future consumer) to correlate a scan back to one specific Task. `SubmitScanCommand`/
   `SyncScanCommands` callers now pass `TargetEntityType = "WarehouseManagement.PutAwayTask"` and
   `TargetEntityId = <PutAwayTask.Id>` when scanning against a specific Put-away Task.
10. **Scan-role is inferred from the parsed fields' own shape, not carried explicitly** - a scan whose
    `ParsedFields` contains a `GTIN` key is treated as an Item scan (GS1); any other scan (a single `Value`
    key - EAN13/Code128/QR) is treated as a Bin scan (a Bin's own printed location label is a plain code, not
    a GS1 product barcode). This is a deliberate, documented heuristic contained entirely inside Put-away's
    own event handler - no further RF Device or Barcode changes are needed to support it.
11. **Manual confirmation and RF-scan confirmation share one code path.** `ConfirmPutAwayBinCommand`/
    `ConfirmPutAwayItemCommand` are public commands an operator's UI can call directly (typing a Bin Code, or
    a supervisor keying in a Lot/Batch/Serial as a fallback when RF hardware is unavailable); the
    `RfScanCommandDispatched` subscriber is a thin translator that re-dispatches to the **same** two commands
    via `ISender`. No confirmation logic is duplicated between the automated and manual paths.
12. **No Workflow-module approval routing** - mirrors every prior Phase 6 sprint's own "no Workflow"
    decision (Bin, Warehouse Task); Put-away's own explicit Status state machine plus Exception handling is
    what satisfies this platform's general "Workflow Integration" Definition-of-Completion line item here.

## Constraints

- `PutAwayTask.WarehouseTaskId` is immutable after Create; the linked `WarehouseTask` must already exist,
  have `TaskType == PutAway`, and belong to the same Company.
- `PutAwayTask.Strategy`/`IsDirected` are immutable after Create - a strategy change is Cancel-and-recreate
  (mirrors `WarehouseTask.TaskType`'s own immutability reasoning).
- This sprint introduces **no** new cross-module HTTP port beyond what already exists
  (`IWarehouseValidationService`/`IProductValidationService`, both reused unchanged) - the only new
  cross-module surface is the shared `RfScanCommandDispatched` notification, consumed entirely in-process
  via MediatR, never HTTP.

## Dependencies

- Bin (`IBinRepository`, extended with one new `GetByCodeAsync` lookup - same module, direct DI).
- Warehouse Task (`IWarehouseTaskRepository`, reused unchanged - same module, direct DI).
- `IWarehouseValidationService`/`IProductValidationService` (reused unchanged from the Bin/Warehouse Task
  sprints).
- RF Device Foundation, indirectly, via the new shared `ERP.BuildingBlocks.Application.RfDevice.
  RfScanCommandDispatched` notification - **no** project reference to `ERP.Modules.RfDevice.*` anywhere.
- Audit (`IAuditableCommand` on every command).
- Permission module (new `WarehouseManagement.PutAway.*` permissions).
- Explicitly **not** a dependency: Inventory's Posting Service, Purchase's Goods Receipt aggregate (only its
  plain-string `SourceReferenceType`/`Id` pass-through via the underlying `WarehouseTask`).

## Workflow

```
(Create, strategy resolves a Suggested Bin) --> Suggested
Suggested --(Bin confirmed, matches or Manual)--> Suggested (awaiting Item)
Suggested --(Item confirmed, matches)--> Suggested (awaiting Bin)
Suggested --(both Bin and Item confirmed, no mismatch)--> Confirmed
Suggested --(Bin mismatch under Directed, or Item mismatch)--> Exception
Exception --ResolveException--> Suggested (confirmations cleared)
Confirmed --Complete--> Completed (also completes the linked WarehouseTask)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `WarehouseManagement.PutAway.Create` | Create a Put-away Task |
| `WarehouseManagement.PutAway.Read` | Read/search Put-away Tasks |
| `WarehouseManagement.PutAway.ConfirmBin` | Confirm the Destination Bin (manual path) |
| `WarehouseManagement.PutAway.ConfirmItem` | Confirm the Product/Lot/Batch/Serial (manual path) |
| `WarehouseManagement.PutAway.ResolveException` | Clear a flagged Exception |
| `WarehouseManagement.PutAway.Complete` | Complete a Confirmed Put-away Task |

RF-scan-driven confirmation reuses these same command handlers internally - no separate "confirm via scan"
permission exists; the RF Device scan submission itself is already gated by `RfDevice.Scan.Submit`/`.Sync`.

## Required Data

PutAwayTask: `Id`, `TenantId`, `CompanyId`, `WarehouseTaskId`, `Strategy`, `SuggestedBinId`, `IsDirected`,
`Status`, `ConfirmedBinId` (nullable), `ConfirmedLotNumber`/`ConfirmedBatchNumber`/`ConfirmedSerialNumbers`
(all nullable), `ExceptionReason` (nullable), `CreatedAt`/`By`, `UpdatedAt`/`By`, `RowVersion`.

RF Device's `RfScanCommand` gains one additive column: `TargetEntityId` (`Guid?`).

## API Candidates

- `POST /api/v1/warehouse-management/put-away-tasks`
- `GET /api/v1/warehouse-management/put-away-tasks`
- `GET /api/v1/warehouse-management/put-away-tasks/{id}`
- `POST /api/v1/warehouse-management/put-away-tasks/{id}/confirm-bin`
- `POST /api/v1/warehouse-management/put-away-tasks/{id}/confirm-item`
- `POST /api/v1/warehouse-management/put-away-tasks/{id}/resolve-exception`
- `POST /api/v1/warehouse-management/put-away-tasks/{id}/complete`

## Database Candidates

`warehouse_management.PutAwayTask` - same schema as `Bin`/`WarehouseTask`, no cross-module FK; same-module
FK to `WarehouseTask` only. `rf_device.RfScanCommand` gains the additive `TargetEntityId` column.

## Acceptance Criteria

- Given `NearestEmptyBin` strategy and at least one Active Storage Bin in the Warehouse, when Created, then
  `SuggestedBinId` is set and the linked `WarehouseTask.DestinationBinId` equals it.
- Given a Directed Put-away Task, when Confirm Bin is called with a different Bin's Code than suggested,
  then the Task moves to `Exception` with `PUT_AWAY_BIN_MISMATCH`.
- Given a Manual Put-away Task, when Confirm Bin is called with a different Bin's Code than suggested, then
  the Task remains on the path to `Confirmed` (no Exception) and `ConfirmedBinId` reflects the actual scan.
- Given a Task whose `WarehouseTask.LotNumber == "LOT-1"`, when Confirm Item is called with `"LOT-2"`, then
  the Task moves to `Exception` with `PUT_AWAY_ITEM_MISMATCH`.
- Given both Bin and Item confirmed without mismatch, then `Status == Confirmed`; given `Complete` is then
  called, then `Status == Completed` and the linked `WarehouseTask.Status == Completed`.
- Given an `RfScanCommandDispatched` notification whose `TargetEntityType == "WarehouseManagement.PutAwayTask"`
  and `ParsedFields` contains a `GTIN` key, then `ConfirmPutAwayItemCommand` is invoked (not ConfirmBin).
- Given a `PutAwayTask` belonging to another Company, when read/confirmed/completed by a caller in a
  different Company, then `EntityNotFoundException` is thrown.

## Edge Cases

- A `RfScanCommandDispatched` notification whose `TargetEntityType` is anything other than
  `"WarehouseManagement.PutAwayTask"`, or whose `TargetEntityId` does not resolve to an existing
  `PutAwayTask`: silently ignored (not every scan on the platform is a Put-away confirmation).
- Resolving an Exception when neither Bin nor Item was ever confirmed (a Bin-only or Item-only partial
  state entering Exception is not possible under this design - only a comparison failure enters Exception,
  and a comparison only happens once a value is supplied): still simply resets to `Suggested`, a no-op in
  practice for that path but harmless.
- Two Product barcodes scanned in a row with no Bin scan between them: the second Item confirmation simply
  overwrites the first (last-scan-wins) - no history is kept of intermediate mis-scans beyond the Exception
  state if one was triggered.

## Unit Test

- `PutAwayTaskTests`: Create guards, Bin confirmation Directed/Manual mismatch handling, Item confirmation
  mismatch handling, Exception resolution clearing state, Complete guard (`Status == Confirmed` required).
- `BinSuggestionPolicyTests`: `FixedBin`/`NearestEmptyBin`/`ZoneBased`/`Manual` selection logic.

## Integration Test

- `PutAwayTaskRepositoryTests`: round-trip persistence.
- `PutAwayPermissionTests`: reflection-based policy assertions for all 6 permissions.
- `PutAwayCompanyGuardTests`: cross-company isolation.
- `PutAwayPipelineEndToEndTests`: Create (each strategy) → Confirm Bin → Confirm Item → Confirmed →
  Complete (asserting the linked real `WarehouseTask` also reaches `Completed`); Directed Bin-mismatch
  Exception; Manual Bin-substitution non-Exception; Item-mismatch Exception; ResolveException reset.
- `PutAwayRfScanIntegrationTests`: publishes a real `RfScanCommandDispatched` notification (GTIN-shaped and
  Value-shaped payloads) through MediatR and asserts the correct Confirm command executed and the
  `PutAwayTask` state updated - proving the cross-module event subscription actually works end-to-end.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `PutAway/` folder inside the existing `ERP.Modules.WarehouseManagement.*` projects, sibling to `Bins/`
and `WarehouseTasks/` - same module, same schema, direct same-module reference to
`Bin`/`IBinRepository`/`WarehouseTask`/`IWarehouseTaskRepository` (no HTTP hop).

RF Device changes: `ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand` gains `TargetEntityId` (Guid?);
`SubmitScanCommandCommand`/`SyncScanCommandsCommand` handlers gain a `IPublisher` dependency and publish the
new shared notification. New migration `AddTargetEntityId` on RF Device's own `rf_device` schema.

New shared contract: `ERP.BuildingBlocks.Application.RfDevice.RfScanCommandDispatched(RfScanCommandId,
TenantId, CompanyId, DeviceId, SessionId, TargetEntityType, TargetEntityId, RawValue, Symbology,
ParsedFields)` : `INotification` - lives in BuildingBlocks (not RF Device's own Domain), mirroring
`ApprovalOutcomeAnnounced`'s own placement rationale exactly, so any business module can subscribe without a
compile-time dependency on `ERP.Modules.RfDevice.Domain`.

## Aggregate shape

| PutAwayTask (`CompanyOwnedAggregateRoot<Guid>`, `warehouse_management` schema) | |
|---|---|
| WarehouseTaskId | Guid, immutable, same-module FK to `WarehouseTask` |
| Strategy | `PutAwayStrategy`: FixedBin=0, NearestEmptyBin=1, ZoneBased=2, Manual=3 - immutable |
| SuggestedBinId | Guid, immutable |
| IsDirected | bool, immutable |
| Status | `PutAwayTaskStatus`: Suggested=0, Confirmed=1, Exception=2, Completed=3 |
| ConfirmedBinId | Guid? |
| ConfirmedLotNumber / ConfirmedBatchNumber / ConfirmedSerialNumbers | string? / string? / string? |
| ExceptionReason | string? |

No owned child entities - a flat aggregate, same shape discipline as `Bin`/`WarehouseTask`.

## Domain services (pure, I/O-free - `Domain/PutAway/`)

`IBinSuggestionPolicy`/`BinSuggestionPolicy` - given a `PutAwayStrategy`, an already-loaded list of candidate
Bin projections (`Id`, `Code`, `ZoneCode`, `Status`, `BinType`), an optional caller `ZoneCode`, and an
optional explicit `Guid` Bin id, returns the suggested `Guid?`. The Application layer loads candidates via
the existing `IBinSearchReadStore` (same module, already built) before calling this pure function - no I/O
inside the policy itself.

## CQRS shape

Commands: `CreatePutAwayTaskCommand`, `ConfirmPutAwayBinCommand`, `ConfirmPutAwayItemCommand`,
`ResolvePutAwayExceptionCommand`, `CompletePutAwayTaskCommand`. Queries: `GetPutAwayTaskByIdQuery`,
`SearchPutAwayTasksQuery`.

## Cross-module event subscription

`PutAwayRfScanConfirmationHandler : INotificationHandler<RfScanCommandDispatched>` (Application layer,
referencing only `ERP.BuildingBlocks.Application.RfDevice`, never `ERP.Modules.RfDevice.*`) - filters by
`TargetEntityType`, resolves the `PutAwayTask` by `TargetEntityId`, inspects `ParsedFields` for a `GTIN` key
to decide Bin vs. Item confirmation (Business Rule 10), and re-dispatches via `ISender` to the same
`ConfirmPutAwayBinCommand`/`ConfirmPutAwayItemCommand` an operator's manual UI action would call (Business
Rule 11) - zero duplicated confirmation logic between the automated and manual paths.

## Module boundary confirmation

Zero new cross-module ports beyond the two already reused. The one new cross-module dependency is the
shared `RfScanCommandDispatched` notification (BuildingBlocks-hosted, in-process MediatR only) - no project
reference to `ERP.Modules.RfDevice.*` anywhere in WarehouseManagement's `.csproj` files, confirmed via direct
grep. `module-boundary-standard.md`'s existing "Warehouse Management Module" section is extended with
"Put-away" under Owns.

## Integration Points (future sprints, not built now)

- A future Purchase sprint could have `GoodsReceiptWorkflowOutcomeHandler` call
  `POST /api/v1/warehouse-management/put-away-tasks` once a Receipt posts, supplying
  `SourceReferenceType = "Purchase.GoodsReceipt"` - not built this sprint (mirrors Warehouse Task's own
  identical "Integration Points" deferral one sprint ago).
- A `Product ↔ GTIN` mapping does not exist anywhere in this platform - Item confirmation validates
  Lot/Batch/Serial against `WarehouseTask`'s own values but cannot yet validate that the scanned GTIN is
  truly *this* Product's own GTIN. Deferred until Product gains a GTIN field.
- RF Device's own internal, module-local `RfScanCommandDispatched` domain event remains unconsumed by
  anything - only the new shared BuildingBlocks notification is subscribed to. A future sprint could wire
  the internal event to something RF-Device-specific (e.g. its own Task History-style projection) if ever
  needed.

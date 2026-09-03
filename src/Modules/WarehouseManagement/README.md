# Warehouse Management Module

Owns Phase 6's Warehouse Management scope. This first sprint delivers **Bin / Location Management** only —
`MODULES.md`'s "Warehouse Management" section also lists Picking, Packing, Loading, Put Away, Dock, Wave
Picking, Cross Dock, Warehouse Task, Barcode, and RF Device, all of which remain Backlog for later Phase 6
sprints (see `PROGRESS.md`/`BACKLOG.md`).

This is a **Foundation** sprint, following the exact "minimal capability shipped standalone, ahead of its
consumers" precedent Phase 3.5 (Attachment Foundation) and Phase 4.5 (Inventory Stock Ledger Foundation)
already established: Inventory/Purchase do not reference Bin at all this sprint. See
`docs/specifications/usecases/warehouse/BinLocationManagement.md` for the full Business Analysis, including
the "Integration Points" section describing exactly what a future Inventory/Purchase sprint would need to
add to consume this module.

## Why Zone/Aisle/Rack/Shelf are not their own aggregates

None of this sprint's business requirements ask for an independent lifecycle/status/capacity for a Zone,
Aisle, Rack, or Shelf by itself — only `Bin` needs Status/Capacity/Type/Availability. Promoting all four
levels to their own aggregates (as this platform did for Lot/Batch/Serial Number, each of which *does* need
independent status/reservation/history) would be over-engineering: four extra tables and CRUD surfaces
whose only real consumer is "compose a location path for a Bin." Instead, `Bin` carries `ZoneCode`/
`AisleCode`/`RackCode`/`ShelfCode` as four required, independently-indexed string columns — structured and
queryable, but not separately persisted reference data. Promoting any one of them later (if a concrete
requirement needs Zone-level capacity/blocking/workflow independent of any single Bin) is a small, additive
change, not blocked by this decision.

This is a **different concept** from MasterData's pre-existing `Warehouse.Zones` (`WarehouseZone`: `Code`/
`Name` only, "a lightweight nod to sub-warehouse zoning ... without taking on full WMS scope in Master
Data") — the two are deliberately left unmerged; see the spec's "Relationship to MasterData WarehouseZone".

## Aggregate

**`Bin`** (Company-owned, `warehouse_management` schema) — `WarehouseId` (validated, immutable after
Create), `Code` (unique per Warehouse, immutable), `ZoneCode`/`AisleCode`/`RackCode`/`ShelfCode` (required,
immutable location path), `BinType` (Storage/Picking/Staging/Receiving/Shipping/Quarantine/Damage/Returns),
`Status` (Active/Blocked/Full/Maintenance/Inactive — only `Active` is Available), `CapacityMaxQuantity`/
`CapacityUnitOfMeasure` (both optional, mutable, descriptive only), `Remark`. No owned child entities — a
flat aggregate. **Bin never owns inventory quantities** (hard architecture constraint) - no on-hand/
reserved/available-quantity field exists anywhere on it; Inventory's Stock Ledger remains the sole source
of truth for quantities, and this module does not reference Inventory at all this sprint.

`IsAvailable` is a **Status-derived computed property**, not a stored field — `true` iff `Status == Active`.
A quantity-aware Availability (weighing actual on-hand against `CapacityMaxQuantity`) cannot be built
truthfully until a future Inventory sprint adds an optional `BinId` reference; this sprint's definition is
an honest interim one, documented as such in the spec (Business Rule 6).

Status transitions are explicit commands (`Activate`/`Block`/`SetUnderMaintenance`/`MarkFull`/`Deactivate`),
never a raw enum setter. `Delete` is blocked unless the Bin is already `Inactive`
(`BIN_MUST_BE_INACTIVE_TO_DELETE`) — a structural guard only; once a future sprint wires Inventory/Purchase
to reference `BinId`, that sprint must add its own "still referenced" check before Delete.

Bin CRUD is **direct, permission-gated Warehouse Supervisor action — no Workflow approval**, mirroring every
other master-data-shaped aggregate in this platform (Warehouse, Product, Customer, Supplier).

## Cross-module validation

One new local port (this module's own copy, per the established no-shared-library convention —
`module-boundary-standard.md`), backed by an HTTP call to the owning module's own public REST API:

- `IWarehouseValidationService` → `GET /api/v1/master/warehouses/{id}` (MasterData Warehouse module).

## Permissions

`WarehouseManagement.Bin.Create` / `.Read` / `.Update` / `.ChangeStatus` / `.Delete` — owning-module-named
(not consumer-named), mirroring the Inventory Stock Ledger Foundation's own naming precedent, since this is
a foundation multiple future consumers (Inventory, Purchase) will use.

## Attachment integration

`EntityType = "WarehouseManagement.Bin"` — reuses Attachment Foundation's plain string-discriminator
convention exactly (no code dependency on Attachment from this module at all; the frontend calls
Attachment's own generic API directly with this `EntityType` plus a Bin's `Id`). Proven via new `[Theory]`
cases added to Attachment's own test suite.

## Database

`warehouse_management.Bin` — new schema, new module. `UX_Bin_Company_Warehouse_Code` (unique per Warehouse,
not globally), plus indexes on `TenantId`/`WarehouseId`/`ZoneCode`/`AisleCode`/`RackCode`/`ShelfCode`/
`BinType`/`Status`. No physical FK to MasterData's Warehouse table — `WarehouseId` is a loosely-validated
Guid checked at write time via `IWarehouseValidationService`, per `module-boundary-standard.md` (no module
owns another module's database).

## API

`POST /api/v1/warehouse-management/bins`, `GET .../bins`, `GET .../bins/{id}`, `GET .../bins/{id}/availability`,
`PUT .../bins/{id}`, `POST .../bins/{id}/activate|block|maintenance|mark-full|deactivate`,
`DELETE .../bins/{id}`.

## Frontend

`frontend/src/modules/warehouse-management/bins/` — a single `BinListView.vue` combining search, a Create
dialog, and inline Status-transition/Delete actions (no separate detail page - `Bin`'s flat shape doesn't
need one). Mounted at `/warehouse-management/bins`.

## Tests

17 unit tests (`BinTests` - Create guards, Status transitions, Delete guard) + 22 integration tests
(`BinRepositoryTests`, `BinPermissionTests`, `BinCompanyGuardTests`, `BinPipelineEndToEndTests` - full
lifecycle against a real SQLite-backed repository/unit of work, duplicate-code rejection scoped per
Warehouse, Availability reflecting Status, cross-company isolation) + 3 new Attachment `[Theory]` cases.

## Integration Points (future sprints, not built now)

See `docs/specifications/usecases/warehouse/BinLocationManagement.md`'s own "Integration Points" section -
a future Inventory sprint would add an optional `BinId` to `InventoryTransaction`/`StockItem` (mirroring the
Batch/Serial/`UnitCost`/`CurrencyId` additive-rollout precedent already used repeatedly in this platform);
a future Purchase sprint could add an optional `BinId` per Goods Receipt/Purchase Return line. Neither is
implemented by this sprint.

---

## Addendum — Warehouse Task (Phase 6, 2026-07-20)

Second Phase 6 sprint, delivering **Warehouse Task** (Put-away / Picking / Movement / Replenishment) as a
sibling aggregate inside this same module - a same-module reference to `Bin`/`IBinRepository`, not a
separate module or HTTP hop.

### Aggregate

**`WarehouseTask`** (Company-owned, flat - no owned children): `TaskType` (immutable: PutAway/Picking/
Movement/Replenishment, each with its own Bin requirement - Put-away needs only a Destination Bin, Picking
only a Source Bin, Movement/Replenishment need both), `WarehouseId`/`ProductId` (both validated, immutable),
`Quantity`, optional `LotNumber`/`BatchNumber`/`SerialNumbers` (unvalidated descriptive strings, mirroring
Stock Transfer's own identical treatment), `SourceBinId`/`DestinationBinId` (plain scalar Guid? references to
`Bin` - same module, but still by-Id-only, no EF navigation relationship, per DDD aggregate-reference
convention), `Priority` (Low/Medium/High/Urgent, changeable any time before a terminal state),
`Status` (Pending→Assigned→InProgress→Completed, Cancel from any non-terminal state), `AssignedToUserId`/
`AssignedToUserName`, optional `SourceReferenceType`/`SourceReferenceId` (polymorphic traceability only,
e.g. `"Purchase.GoodsReceipt"` - the same string-discriminator convention Attachment Foundation
established), `Remark`. **Never soft- or hard-deleted** - terminal states are retained as history.

### The one architecture decision worth calling out: Task Completion never calls Inventory

A Warehouse Task moves stock between two Bins **inside one Warehouse**. Inventory's Stock Ledger
(`StockItem`/`InventoryTransaction`) has no Bin-level granularity today - the same gap Bin / Location
Management's own spec already documented and deferred. A Bin-to-Bin move therefore changes **zero**
Warehouse-level On-Hand Quantity, so there is nothing for `CompleteWarehouseTaskCommandHandler` to post -
no `IInventoryPostingService`-shaped port is even injected into any handler in this feature. Whatever
Warehouse-level quantity change a Task's optional `SourceReferenceType`/`SourceReferenceId` document
represents (a Goods Receipt's Receipt transaction, a Stock Transfer's Issue+Receipt pair) was already
posted by that document's own Complete action, independent of any Warehouse Task referencing it. This is
the direct, structural satisfaction of "Warehouse Task never modifies inventory directly. Inventory Posting
Service remains the only posting mechanism" - see
`docs/specifications/usecases/warehouse/WarehouseTask.md`'s Business Rule 7 and "Integration Points" for
how a future Inventory/Purchase sprint could change this once Bin-level Inventory tracking exists.

### Task History

Domain events (`Created`/`Assigned`/`PriorityChanged`/`Started`/`Completed`/`Cancelled`) are otherwise
ephemeral (MediatR publishes them once, then `AggregateRoot.ClearDomainEvents()` discards them) - a new
`WarehouseTaskHistoryEventHandler` (Application) subscribes to all six and calls a new
`IWarehouseTaskHistoryWriter` port, implemented by `WarehouseTaskHistoryStore` (Infrastructure) writing a
`WarehouseTaskHistoryEntry` row per event. `GetWarehouseTaskHistoryQuery` reads them back in order - the
only source of truth for "Task History," since nothing else in this platform persists a per-aggregate event
log.

### No Workflow-module approval routing

Mirrors Bin's own "no Workflow" decision from the prior sprint - Task create/assign/start/complete/cancel/
priority-change are direct, permission-gated actions. This feature's own explicit Status state machine +
Task History (one event per transition) is what satisfies this platform's general "Workflow Integration"
Definition-of-Completion line item here, not the Workflow module's approval engine.

### Cross-module validation

New `IProductValidationService` (module-local copy) → `GET /api/v1/master/products/{id}`.
`IWarehouseValidationService` and `Bin`/`IBinRepository` are reused completely unchanged from the Bin /
Location Management sprint.

### Permissions

`WarehouseManagement.WarehouseTask.Create/Read/Assign/ChangePriority/Start/Complete/Cancel`.

### Attachment integration

`EntityType = "WarehouseManagement.WarehouseTask"`, proven via a new `[Theory]` case in Attachment's own
test suite.

### API

`POST/GET /api/v1/warehouse-management/warehouse-tasks`, `GET /{id}`, `GET /{id}/history`,
`POST /{id}/assign|priority|start|complete|cancel`.

### Frontend

`frontend/src/modules/warehouse-management/warehouse-tasks/` - `WarehouseTaskListView.vue` (search, Create
dialog) and `WarehouseTaskDetailView.vue` (Assign/ChangePriority/Start/Complete/Cancel actions plus the
History table), mounted at `/warehouse-management/warehouse-tasks`.

### Migration

`AddWarehouseTask` - adds `WarehouseTask` and `WarehouseTaskHistoryEntry` tables to the existing
`warehouse_management` schema; no existing table altered.

### Tests

36 unit tests total for the module (17 `BinTests` + 19 `WarehouseTaskTests` - per-TaskType Bin-requirement
guards, same-Bin rejection, all Status transitions, ChangePriority) + 41 integration tests total (22 Bin's
own + `WarehouseTaskRepositoryTests`, `WarehouseTaskPermissionTests`, `WarehouseTaskCompanyGuardTests`,
`WarehouseTaskHistoryTests`, `WarehouseTaskPipelineEndToEndTests` - the last using real seeded `Bin` rows via
`BinRepository`, proving the same-module Bin reference works end-to-end) + 1 new Attachment `[Theory]` case.

---

## Addendum — Put-away (Phase 6, 2026-07-20)

Third Phase 6 sprint, delivering **Put-away** - confirmation and exception handling on top of the
`WarehouseTask` PutAway TaskType that already existed from the previous sprint. `PutAwayTask` is a thin
same-module companion aggregate to `WarehouseTask`, not a replacement for it: `WarehouseTask` still owns
`TaskType`/`Status`/`AssignedToUserId`/etc.; `PutAwayTask` owns only what is specific to put-away -
Strategy, Suggested Bin, Directed vs Manual, and the two independent Bin/Item confirmations.

### Aggregate

**`PutAwayTask`** (Company-owned, flat) - `WarehouseTaskId` (immutable, unique - one `PutAwayTask` per
`WarehouseTask`), `Strategy` (`FixedBin`/`NearestEmptyBin`/`ZoneBased`/`Manual`, immutable), `SuggestedBinId`
(always a concrete Bin, resolved at Create time regardless of Strategy - satisfies `WarehouseTask`'s own
pre-existing "PutAway requires a Destination Bin" invariant), `IsDirected` (true for FixedBin/
NearestEmptyBin/ZoneBased - a Bin mismatch flags an Exception; false for Manual - a floor operator may
substitute a different Bin without triggering one), `Status` (Pending→Confirmed→Completed, or
Pending/Confirmed→Exception→Pending via ResolveException), `ConfirmedBinId`/`IsItemConfirmed`/
`ConfirmedLotNumber`/`ConfirmedBatchNumber`/`ConfirmedSerialNumbers` (populated by the two independent
confirmation actions below), `ExceptionReason` (a short machine code, e.g. `PUT_AWAY_BIN_MISMATCH`/
`PUT_AWAY_ITEM_MISMATCH`). **Never soft- or hard-deleted** - mirrors `WarehouseTask`'s own history-retention
precedent.

Two independent confirmations - `RecordBinConfirmation`/`RecordItemConfirmation` - both required before the
Task auto-transitions Pending→Confirmed; either one flags `Exception` on a Directed mismatch instead. Manual
strategy tolerates any confirmed Bin (no mismatch check at all). `Complete` requires `Confirmed` and also
completes the linked `WarehouseTask` in the same command handler (same module, no HTTP hop) - a completed
Put-away always means a completed Warehouse Task, never the reverse only.

### Bin suggestion

`BinSuggestionPolicy` (pure Domain service, zero I/O) resolves `SuggestedBinId` from whichever `BinCandidate`
list `CreatePutAwayTaskCommandHandler` loads via the existing `IBinSearchReadStore` (Bin / Location
Management's own read port, reused unchanged): FixedBin/Manual require an caller-supplied `ExplicitBinId` in
the same Warehouse; NearestEmptyBin/ZoneBased pick the first `Active` candidate (optionally filtered to a
`ZoneCode`) from the read store's own default ordering. All I/O (`IBinSearchReadStore` calls) stays in the
Application-layer handler - the Domain service itself only ever receives an already-loaded candidate list,
per Clean Architecture's "Domain has zero infrastructure dependencies."

### RF Device integration - the one architecture decision worth calling out

Put-away is this platform's **first real cross-module event consumer** (every prior Phase 6 sprint was a
Foundation shipped standalone, with zero subscribers). `RfScanCommandDispatched` — a new notification hosted
in `ERP.BuildingBlocks.Application` (mirroring Workflow's own `ApprovalOutcomeAnnounced` precedent exactly) —
is published by RF Device Foundation's own Application-layer command handlers (`SubmitScanCommandCommand`/
`SyncScanCommandsCommand`) whenever a scan reaches `Dispatched` status, carrying an additive
`TargetEntityType`/`TargetEntityId` pair RF Device itself never validates or interprets. This module's new
`PutAwayRfScanConfirmationHandler` (`INotificationHandler<RfScanCommandDispatched>`) subscribes with zero
project reference to RF Device's Domain/Infrastructure - only the shared BuildingBlocks contract - filters
on `TargetEntityType == "WarehouseManagement.PutAwayTask"`, then re-dispatches to the *exact same*
`ConfirmPutAwayBinCommand`/`ConfirmPutAwayItemCommand` handlers a manual UI confirmation calls - a barcode
scan and a manual confirmation are structurally the same action, never two divergent code paths. GS1's
single `BatchOrLot` Application Identifier (10) - which doesn't distinguish Lot from Batch the way this
platform's own separate `LotNumber`/`BatchNumber` fields do - is reconciled by passing the same scanned
value for both parameters and relying on `ConfirmPutAwayItemCommand`'s own "blank expected value always
auto-matches" rule to validate correctly against whichever field is actually populated on the Task. This is
the structural satisfaction of "RF Device dispatches commands only. Put-away consumes RF events" - RF Device
still never calls into Put-away directly, and Put-away never references RF Device's Domain/Infrastructure.

### No Workflow-module approval routing

Mirrors Bin's and Warehouse Task's own "no Workflow" decision - Create/ConfirmBin/ConfirmItem/
ResolveException/Complete are direct, permission-gated actions.

### Cross-module validation

Reuses `IWarehouseValidationService`/`IProductValidationService`/`IBinSearchReadStore` completely unchanged
from the Bin / Location Management and Warehouse Task sprints. No new cross-module HTTP port.

### Permissions

`WarehouseManagement.PutAway.Create/Read/ConfirmBin/ConfirmItem/ResolveException/Complete`.

### API

`POST/GET /api/v1/warehouse-management/put-away-tasks`, `GET /{id}`,
`POST /{id}/confirm-bin|confirm-item|resolve-exception|complete`.

### Frontend

`frontend/src/modules/warehouse-management/put-away/` - `PutAwayTaskListView.vue` (search, Create dialog)
and `PutAwayTaskDetailView.vue` (Confirm Bin/Confirm Item/Resolve Exception/Complete actions, gated by
Status and permission), mounted at `/warehouse-management/put-away-tasks`.

### Migration

`AddPutAwayTask` - adds the `PutAwayTask` table to the existing `warehouse_management` schema; no existing
table altered. RF Device Foundation's own `AddTargetEntityId` migration (adding the optional
`TargetEntityId` column to `RfScanCommand`) shipped alongside this sprint as its prerequisite.

### A pre-existing SQLite read-store bug this sprint surfaced and fixed

`CreatePutAwayTaskCommandHandler` is the first real caller of `IBinSearchReadStore.SearchAsync` (and, by the
same integration-test run, `WarehouseTaskSearchReadStore`/the new `PutAwayTaskSearchReadStore`) against a
SQLite-backed test database. SQLite's EF Core provider cannot translate **any** ORDER BY expression - or
member access, including `.UtcTicks` - over a `DateTimeOffset` column. All three read stores' default sort
now materializes the filtered/counted query via `ToListAsync()` first, then orders and paginates
client-side - the same pattern already proven for `WarehouseTaskHistoryStore.GetHistoryAsync`. SQL Server
(production) has no such limitation; this only changes where the final sort/page step executes for these
three particular queries.

### Tests

54 unit tests total for the module (17 `BinTests` + 19 `WarehouseTaskTests` + 12 `PutAwayTaskTests` + 6
`BinSuggestionPolicyTests`) + 63 integration tests total (22 Bin's own + 19 Warehouse Task's own +
`PutAwayTaskRepositoryTests`, `PutAwayPermissionTests`, `PutAwayCompanyGuardTests`,
`PutAwayPipelineEndToEndTests` - full Create→Assign+Start→ConfirmBin→ConfirmItem→Confirmed→Complete
lifecycle against real seeded `Bin`/`WarehouseTask` rows, Directed mismatch→Exception, Manual
substitution→no Exception, ResolveException reset, cross-company guard - and `PutAwayRfScanIntegrationTests`,
publishing a real `RfScanCommandDispatched` through a real MediatR pipeline scanning this module's own
Application assembly and asserting `PutAwayRfScanConfirmationHandler` correctly re-dispatched to Confirm
Bin/Confirm Item, 22 Put-away tests total). Zero regressions across the full solution (48 test assemblies).

---

## Addendum — Picking (Phase 6, 2026-07-24)

Fourth Phase 6 sprint, delivering **Picking** - the platform's first real cross-module orchestration in the
other direction: every prior Phase 6 sprint only ever *read* another module
(`IWarehouseValidationService`/`IProductValidationService`); Picking Completion *writes back* to Sales
(`Shipment.ConfirmPicking()`) via a new outbound HTTP port, never a shared DbContext or direct repository
reference.

### Aggregate

**`PickList`** (Company-owned, `warehouse_management` schema) - the first Warehouse Management aggregate to
use an owned-child-collection shape (`PickListLine`) rather than `Bin`/`WarehouseTask`/`PutAwayTask`'s flat
shape, mirroring `GoodsReceipt`/`GoodsReceiptLine` (Purchase): `ShipmentId` (immutable, unique per Company -
one Pick List per Shipment), `WarehouseId` (copied from the Shipment at Create), `PickingStrategy`
(`Directed`/`Manual`, immutable), `Status` (`Pending`→`InProgress`→`Completed`, or `Pending`→`Cancelled`),
`Remark`, owned `Lines`. Each `PickListLine` (`ShipmentLineId`/`ProductId`/`RequestedQuantity` derived
verbatim from the Shipment's own Lines, never hand-typed) spawns exactly one linked `WarehouseTask`
(`TaskType = Picking`) at Create time - the same "generic execution record, business-feature-specific
companion state" split Put-away established, just inverted (the companion here is the aggregate root;
`WarehouseTask` is the child reference).

Bin and Item/Quantity confirmation are two independent concerns (`PickListLine.ConfirmBin`/`ConfirmItem`),
both reachable through the single `ConfirmPickListLineCommand`/`PickList.ConfirmLine` entry point - a manual
UI submission typically supplies both at once; an RF scan supplies exactly one. Product mismatch and
over-Requested Quantity are hard rejections, never partially applied; a Bin mismatch under Directed strategy
flags `Exception` instead. Short Pick freezes whatever Quantity has already been picked (including zero) as
a terminal outcome. Resolving an Exception discards the partial Bin/Lot/Batch/Serial confirmation but
**retains** `PickedQuantity` from prior successful calls - a deliberate divergence from Put-away's own
Business Rule 6 (which resets the whole confirmation pair).

### Cross-module validation and the new outbound direction

Reuses `IBinRepository`/`IBinSearchReadStore`/`IWarehouseTaskRepository`/`BinSuggestionPolicy` unchanged
(same module, direct DI). Two new Warehouse-owned HTTP ports: `IShipmentReadService.GetShipmentAsync` (→
`GET /api/v1/sales/shipments/{id}`, Create-time line derivation and Status guard) and
`IShipmentPickingService.ConfirmPickingAsync` (→ `PATCH /api/v1/sales/shipments/{id}/confirm-picking`,
Complete-time, called exactly once). The Sales call happens **before** `CompletePickListCommandHandler`'s own
`SaveChangesAsync` - if it throws, nothing commits, and `PickList`/linked `WarehouseTask` Status remain
exactly as they were on disk, safe to retry. This feature never calls Inventory's Posting Service - identical
reasoning to Warehouse Task's/Put-away's own guarantee (no Bin-level On-Hand tracking exists to post
against).

### RF Device integration

`PickRfScanConfirmationHandler` subscribes to the same shared `RfScanCommandDispatched` notification
Put-away's own handler consumes, filtered on `TargetEntityType == "WarehouseManagement.PickListLine"`. Since
a `PickListLine` is an owned child (not independently addressable the way `PutAwayTask` is), the handler
first resolves the owning `PickList` via a new `IPickListRepository.GetByLineIdAsync` lookup, then
re-dispatches to the exact same `ConfirmPickListLineCommand` a manual UI action would call. A `GTIN` key means
an Item scan; anything else means a Bin scan (Put-away's own heuristic); an additional optional `Quantity`
field (this platform's own chosen key for GS1 AI 30 "Variable Count") sets the confirmed Quantity, defaulting
to 1 when absent.

### A reconciliation this sprint's spec required, worth calling out explicitly

`WarehouseTask`'s own "Picking requires a Source Bin" invariant (reused unchanged) is unconditional, while
Business Rule 3 requires `PickListLine.SuggestedBinId` to stay `null` under Manual strategy. `Create­PickListCommandHandler`
reconciles this without changing `WarehouseTask`: the linked `WarehouseTask`'s own `SourceBinId` is always
resolved (via the same `BinSuggestionPolicy` "first Active Picking/Storage Bin" fallback Directed strategy
already uses), but that resolved Bin is never surfaced as `PickListLine.SuggestedBinId` when the strategy is
Manual - the picker still sees "no suggestion" and any confirmed Bin is accepted without a mismatch check.

### Permissions

`WarehouseManagement.Picking.Create/Read/Confirm/ShortPick/ReportException/ResolveException/Complete/Cancel`
(8 permissions, no separate "confirm via scan" permission - the RF Device scan submission itself is already
gated by `RfDevice.Scan.Submit`/`.Sync`, mirroring Put-away's own precedent).

### API

`POST/GET /api/v1/warehouse-management/pick-lists`, `GET /{id}`,
`POST /{id}/lines/{lineId}/confirm|short-pick|report-exception|resolve-exception`, `POST /{id}/complete`,
`POST /{id}/cancel`.

### Migration

`AddPickList` - adds `PickList` and its owned `PickListLine` table to the existing `warehouse_management`
schema; no existing table altered.

### Tests

100 unit tests total for the module (76 prior + `PickListTests` + `PickListLineTests`, the latter exercised
through `PickList`'s own public aggregate API since `PickListLine`'s constructor/mutators are internal,
mirroring `GoodsReceiptLine`'s own untested-in-isolation precedent) + 127 integration tests total (95 prior +
`PickListRepositoryTests`, `PickingPermissionTests`, `PickingCompanyGuardTests`,
`PickListPipelineEndToEndTests` - Create (Directed and Manual) → Assign+Start → Confirm (partial then full) →
Picked → Complete asserting linked `WarehouseTask`s reach `Completed` and `IShipmentPickingService` was
invoked exactly once, Directed Bin-mismatch Exception, Product-mismatch rejection, Short Pick path, Complete
blocked while a Line is non-terminal, Complete-not-committing when the Sales call throws, ResolveException
retaining prior `PickedQuantity`, Cancel window - and `PickRfScanIntegrationTests`, publishing a real
`RfScanCommandDispatched` through a real MediatR pipeline, including a GS1 AI 30 Quantity-field case).
`PutAwayRfScanIntegrationTests`' own test-only DI wiring gained a `IPickListRepository` registration, since
MediatR now resolves both modules' notification handlers from the same scanned Application assembly for any
`RfScanCommandDispatched` publish - a wiring-only change, no Put-away production code or business-rule
assertion changed. Zero regressions across the full solution.

---

## Addendum — Wave Picking (Phase 6, 2026-07-23)

Fifth Phase 6 sprint, delivering **Wave Picking** - a pure grouping-and-release layer over already-existing
`PickList`s, built inside this same module (`Domain/Waves/`, sibling to `Bins/`, `WarehouseTasks/`,
`PutAway/`, `Picking/`).

### Aggregate

**`Wave`** (Company-owned, owns a `WaveLine` collection - this module's second header/owned-lines shape after
`PickList`): `WarehouseId` (derived from members at Create, immutable), `Priority` (`WavePriority`:
Low/Medium/High/Urgent), `Status` (`WaveStatus`: `Draft`→`Released`→`Completed`, or `Draft`/`Released`→
`Cancelled`), `Remark`. Each owned `WaveLine` carries only `PickListId` (immutable, same-module reference,
no navigation) and a denormalized `ShipmentId` - **no Product/Quantity/Bin/Status fields of its own**,
structurally satisfying "Wave groups Pick Lists only": everything about *what* is being picked remains
exactly where the Picking sprint already put it, on `PickListLine`.

### Two Creation paths, one factory

Manual Wave Generation (`CreateWaveCommand`) takes an explicit `PickListId` list; Automatic Wave Generation
(`GenerateWaveCommand`) selects eligible Pick Lists itself (`Status == Pending`, same `WarehouseId`, not
already an active Wave member, oldest-`CreatedAt`-first, capped at `MaxPickLists`) and calls the exact same
`Wave.Create` factory - mirrors Put-away's own "one factory, two ways to decide inputs" precedent. Every
supplied/selected Pick List is checked once, at Create, against three eligibility rules
(`WAVE_PICK_LIST_NOT_PENDING`/`WAVE_PICK_LIST_WAREHOUSE_MISMATCH`/`WAVE_PICK_LIST_ALREADY_ASSIGNED`); Wave
membership is immutable afterward - no Add/Remove-Pick-List command exists this sprint.

### Release has zero side effect - the architecture rule taken literally

`ReleaseWaveCommand` only flips `Wave.Status` from `Draft` to `Released`; it never calls any Picking command
or touches any `PickList`/`WarehouseTask` row. **Wave Completion has no direct command at all** -
`WaveCompletionEventHandler` (`INotificationHandler<DomainEventNotification<PickListCompleted>>`, a plain
same-module, in-process domain-event subscription - no BuildingBlocks-shared notification needed since both
aggregates live in the same assembly) reacts to every completed Pick List, and if every other member of that
Pick List's own `Released` Wave has also already reached `Completed`, calls `Wave.Complete()` automatically.
`CancelWaveCommand` mirrors this same discipline - it never cascades to member Pick Lists; a Supervisor who
also wants to stop the underlying picking work must separately cancel each Pick List through Picking's own
`CancelPickListCommand`. Together these three commands are the structural proof that "Picking remains the
execution layer" - no Wave command ever writes to a `PickList`/`WarehouseTask`.

### Picking Consolidation is a computed read, never stored state

`GetWaveConsolidatedLinesQuery` loads every member `PickList`'s own `Lines` (same-module
`IPickListRepository`, no HTTP hop) and groups them by `(ProductId, SuggestedBinId)`, summing
`RequestedQuantity` across every contributing `PickListLine` - a picker sees "pick this Product from this Bin
once, satisfying N Shipments" with zero new persisted consolidation entity.

### RF integration - Release only

`WaveRfScanConfirmationHandler` reuses the exact shared `RfScanCommandDispatched` notification Put-away/
Picking already consume - filters `TargetEntityType == "WarehouseManagement.Wave"`, re-dispatches to the same
`ReleaseWaveCommand` a manual UI action calls. No other Wave action is RF-scan-triggered. RF Device continues
to only dispatch events (unchanged); Barcode Foundation gains no new direct caller from this sprint - Wave
never calls its `Generate`/`Parse` API itself (a future sprint could register `"WarehouseManagement.Wave"` as
an `EntityType` for a printed label, per "Integration Points").

### Wave History

Mirrors Warehouse Task's own mechanism exactly - `WaveHistoryEventHandler` subscribes to
`WaveCreated`/`WavePriorityChanged`/`WaveReleased`/`WaveCompleted`/`WaveCancelled` and writes a
`WaveHistoryEntry` row per event, read back via `GetWaveHistoryQuery`.

### No Workflow-module approval routing

Mirrors every prior Phase 6 sprint's own "no Workflow" decision.

### Permissions

`WarehouseManagement.Wave.Create/Generate/Read/ChangePriority/Release/Cancel` (6 total).

### API

`POST/GET /api/v1/warehouse-management/waves`, `POST /generate`, `GET /{id}`, `GET /{id}/consolidated-lines`,
`GET /{id}/history`, `POST /{id}/priority`, `POST /{id}/release`, `POST /{id}/cancel`.

### Frontend

`frontend/src/modules/warehouse-management/waves/` - `WaveListView.vue` (search, Manual Create dialog,
Generate dialog) and `WaveDetailView.vue` (member Pick Lists list linking to Picking's own detail view,
Consolidated Pick View table, Zone Picking section, Route section, History table, Change Priority/Release/
Cancel actions gated by Status and permission), mounted at `/warehouse-management/waves`.

### Migration

`AddWave` - adds the `Wave`, `WaveLine`, and `WaveHistoryEntry` tables to the existing `warehouse_management`
schema; no existing table altered. `Picking`'s `IPickListRepository` gained one additive read method
(`GetPendingByWarehouseIdAsync`) for Automatic Wave Generation's own eligibility selection - no existing
Picking behavior changed.

### Tests

112 unit tests total for the module (100 prior + 12 `WaveTests`) + 151 integration tests total (123 prior +
`WaveRepositoryTests`, `WavePermissionTests`, `WaveCompanyGuardTests`, `WavePipelineEndToEndTests` - manual
Create, Automatic Generation respecting `MaxPickLists`/FIFO ordering/eligibility filtering, duplicate-
membership and Warehouse-mismatch rejection, Release with zero side effect, automatic Completion once every
member Pick List completes via Picking's own real handlers, Cancel leaving members untouched, Consolidated
Pick View grouping across two Shipments - and `WaveRfScanIntegrationTests`, publishing a real
`RfScanCommandDispatched` through a real MediatR pipeline). A dedicated security review of every Wave
command/query handler and the RF-scan event handler found no findings - Company scoping
(`WaveCompanyGuard.EnsureBelongsToCompany`) is enforced on every load-by-id path. Zero regressions across the
full solution (all test assemblies green, confirmed by a full `dotnet test ERP.slnx` run).

### Amendment — Batch Picking, Zone Picking, Route Optimization (2026-07-23)

A same-sprint follow-up added three more named capabilities. **Batch Picking needed zero new code** - the
already-shipped `GetWaveConsolidatedLinesQuery` **is** the platform's Batch Picking capability (picking one
Product's total quantity across every contributing Shipment in one trip); this amendment only documents that
equivalence (`docs/specifications/usecases/warehouse/WavePicking.md`'s own "Amendment" section, Business Rule
12). **Zone Picking** (`GetWaveZonePickViewQuery`) and **Route Optimization** (`GetWaveRouteQuery`) are two
new read-only queries built the same way - both reuse a newly-extracted `WaveConsolidationBuilder` helper
(the consolidation loop `GetWaveConsolidatedLinesQuery` already had, now shared by all three) and resolve
each consolidated row's `SuggestedBinId` via the existing `IBinRepository`. Zone Picking groups rows by the
resolved Bin's own `ZoneCode` (a Manual-strategy row with no `SuggestedBinId` falls into an explicit
`"Unassigned"` group, never dropped) - letting a Wave's picking work split across multiple Warehouse Staff in
parallel. Route Optimization orders the same rows by `(ZoneCode, AisleCode, RackCode, ShelfCode)` ascending
ordinal - a **documented proxy for real travel-distance optimization**, since this platform has no physical
coordinate/layout model (the same honest limitation Put-away's own `NearestEmptyBin` strategy already
carries); unresolved-Bin rows sort last, in original order. **No new domain state, aggregate, write command,
or permission** - both reuse the existing `WarehouseManagement.Wave.Read` policy. API:
`GET /{id}/zone-pick-view`, `GET /{id}/route`. Frontend: two new sections in `WaveDetailView.vue` alongside
the existing Consolidated Pick View. 4 new unit tests (`WaveZonePickingAndRouteTests` - Zone grouping across
two zones, `Unassigned` bucket, Route ordering across Zone/Aisle/Rack/Shelf, unresolved rows sorting last)
using mocked repositories, since real end-to-end Bin suggestion via `BinSuggestionPolicy` isn't deterministic
enough to assert exact ordering - module total 112 → 116 unit tests, 151 integration tests unchanged, zero
regressions across the full solution.

---

## Addendum — Cross Dock (Phase 6, 2026-07-24)

Sixth and final Phase 6 sprint, delivering **Cross Dock** - the last unbuilt line item from `MODULES.md`'s
Warehouse Management list. Lets inbound stock that already satisfies an outstanding outbound need move
directly from a Receiving Bin to a Staging/Shipping Bin, skipping Put-away into Storage and a later Picking
trip. Built inside this same module (`Domain/CrossDock/`, sibling to `Bins/`, `WarehouseTasks/`, `PutAway/`,
`Picking/`, `Waves/`), reusing Put-away's own confirmation-and-exception mechanic rather than inventing a new
one.

### Aggregate

**`CrossDockTask`** (Company-owned, flat - no owned children, thin companion to a `WarehouseTask`, the same
split Put-away established): `WarehouseTaskId` (immutable, unique), `SourceBinId`/`DestinationBinId` (both
immutable), `Status` (`Identified`→`Confirmed`→`Completed`, or `Identified`/`Confirmed`→`Exception`→
`Identified` via `ResolveException`, or any non-terminal state→`Cancelled`), `IsSourceBinConfirmed`/
`IsItemConfirmed`/`IsDestinationBinConfirmed`, `ConfirmedLotNumber`/`ConfirmedBatchNumber`/
`ConfirmedSerialNumbers`, `ExceptionReason`, optional `SourceReferenceType`/`SourceReferenceId` (e.g.
`"Purchase.GoodsReceipt"`) and `DemandReferenceType`/`DemandReferenceId` (e.g.
`"WarehouseManagement.PickListLine"`) - both plain, unvalidated, never-dereferenced traceability metadata,
mirroring `WarehouseTask`'s own polymorphic-reference convention.

### `WarehouseTaskType` gains an additive `CrossDock` value

`PutAway=0/Picking=1/Movement=2/Replenishment=3` unchanged; `CrossDock=4` added, requiring both a Source and
Destination Bin - the identical requirement shape `Movement`/`Replenishment` already have.
`ValidateBinRequirement` gained `CrossDock` to the same `case` label as `Movement`/`Replenishment` - no other
`WarehouseTask` behavior changed.

### Three-way confirmation, not two

Put-away tracks a Bin confirmation and an Item confirmation; Cross Dock tracks **three** - Source Bin, Item,
Destination Bin - since a cross dock move has two physical endpoints. All three are always Directed (both
Bins are explicitly assigned at Create; there is no "Manual cross dock" the way Put-away has a Manual
Strategy). A Bin mismatch on either endpoint flags an Exception (`CROSS_DOCK_SOURCE_BIN_MISMATCH`/
`CROSS_DOCK_DESTINATION_BIN_MISMATCH`); a Product mismatch on Item confirmation is a hard rejection
(`CROSS_DOCK_PRODUCT_MISMATCH`), never an Exception - mirrors Picking's own distinction between the two
failure categories.

### `BinType` validated as a business rule for the first time

`CreateCrossDockTaskCommandHandler` requires `SourceBinId`'s Bin to be `BinType == Receiving`
(`CROSS_DOCK_SOURCE_MUST_BE_RECEIVING`) and `DestinationBinId`'s Bin to be `Staging` or `Shipping`
(`CROSS_DOCK_DESTINATION_MUST_BE_STAGING_OR_SHIPPING`), both `Active`, both in the same Warehouse - the first
Warehouse Management feature to validate `BinType` itself rather than only existence/status, since Cross
Dock's entire reason to exist depends on the physical semantics of which Bin is which.

### RF integration - the one genuinely new piece of scan-routing logic this sprint adds

`CrossDockRfScanConfirmationHandler` reuses the shared `RfScanCommandDispatched` notification exactly like
Put-away/Picking/Wave. Because a Bin scan alone can't say *which* of the two Bins was scanned, the handler
resolves the scanned Bin's own Id and compares it against the Task's recorded `SourceBinId`/
`DestinationBinId`, dispatching to whichever matches; an unmatched Bin scan is routed to Confirm Source Bin
by convention, so it still surfaces a visible Exception rather than being silently dropped.

### Manual Identification only - no automatic matching engine

`CreateCrossDockTaskCommand` requires the caller to supply both Bins explicitly. An automatic Goods-
Receipt-to-Shipment-demand matching engine is deliberately not built - Purchase's `GoodsReceipt` posts
straight to Inventory and creates no `WarehouseTask`/event today, so there is no live trigger to react to;
inventing a matching algorithm without one would be exactly the demo code CLAUDE.md forbids (see
"Integration Points").

### Cross Dock never writes to Picking, even when it references it

`DemandReferenceType`/`DemandReferenceId` are plain descriptive fields, never dereferenced or written back -
mirrors Wave's own "never cascades into a member Pick List" discipline exactly. If a cross-docked quantity
was going to be satisfied by an existing `PickListLine`, a Supervisor must separately reconcile that Line
through Picking's own existing Short Pick/Report Exception actions - an explicitly accepted operational gap,
the same category of limitation Wave's own "stuck Wave" gap already documents.

### No Workflow-module approval routing

Mirrors every prior Phase 6 sprint's own "no Workflow" decision.

### Permissions

`WarehouseManagement.CrossDock.Create/Read/ConfirmSourceBin/ConfirmItem/ConfirmDestinationBin/
ResolveException/Complete/Cancel` (8 total).

### API

`POST/GET /api/v1/warehouse-management/cross-dock-tasks`, `GET /{id}`, `GET /{id}/history`,
`POST /{id}/confirm-source-bin|confirm-item|confirm-destination-bin|resolve-exception|complete|cancel`.

### Frontend

`frontend/src/modules/warehouse-management/cross-dock/` - `CrossDockTaskListView.vue` (search, Create
dialog) and `CrossDockTaskDetailView.vue` (three confirmation actions, Resolve Exception, Complete, Cancel,
History table), mounted at `/warehouse-management/cross-dock-tasks`.

### Migration

`AddCrossDockTask` - adds the `CrossDockTask` and `CrossDockHistoryEntry` tables to the existing
`warehouse_management` schema; no existing table altered beyond the additive `WarehouseTaskType` enum value
(no column change).

### Tests

110 unit tests total for the module (including `CrossDockTaskTests`) + 155 integration tests total
(including `CrossDockTaskRepositoryTests`, `CrossDockPermissionTests`, `CrossDockCompanyGuardTests`,
`CrossDockPipelineEndToEndTests` - `BinType` validation at Create (positive and rejection cases), full
Create→ConfirmSourceBin→ConfirmItem→ConfirmDestinationBin→Confirmed→Complete lifecycle asserting the linked
`WarehouseTask` also reaches `Completed`, each of the three mismatch→Exception paths, ResolveException
reset, Cancel from each non-terminal state - and `CrossDockRfScanIntegrationTests`, publishing a real
`RfScanCommandDispatched` through a real MediatR pipeline for GTIN-shaped and both Value-shaped (Source and
Destination) payloads). The existing `PickRfScanIntegrationTests`/`PutAwayRfScanIntegrationTests`/
`WaveRfScanIntegrationTests` test-only DI wiring each gained an `ICrossDockTaskRepository` registration,
since `CrossDockRfScanConfirmationHandler` now also subscribes to the shared notification those suites
publish - a wiring-only change, no other module's production code or business-rule assertion changed. A
dedicated security review of every Cross Dock command/query handler, `CrossDockTasksController`'s permission
policies, and the RF-scan handler found no findings - Company scoping
(`CrossDockTaskCompanyGuard.EnsureBelongsToCompany`) is enforced on every load-by-id path. Zero regressions
across the full solution (confirmed by a full `dotnet test ERP.slnx` run).

**With Cross Dock complete, every named Phase 6 feature from `MODULES.md`'s Warehouse Management list has
now been implemented in some form** (Bin Location, Warehouse Task, Put Away, Picking, Wave Picking, Cross
Dock, Barcode, RF Device) except Packing/Loading/Dock, which remain informally represented inside Sales' own
Shipment Detail screen per Phase 6's original Objective statement - out of scope for this sprint, tracked in
Backlog if ever promoted to their own sprint.

# Wave Picking

## Business Goal

Let a Warehouse Supervisor batch multiple already-existing Pick Lists (Phase 6's prior Picking sprint) into
one coordinated release - grouping, prioritizing, and releasing picking work together instead of one Shipment
at a time - while leaving the actual physical execution (Confirm/Short Pick/Exception/Complete) entirely to
Picking's own, already-built aggregate. This is a **pure grouping-and-release layer**: Wave Picking never
touches a `PickListLine`, never calls Inventory, and never duplicates any state Picking already owns - it
only decides *when* and *as what group* a set of Pick Lists becomes visible/prioritized to the floor, and
tracks that group's own release lifecycle.

## Actors

- **Warehouse Supervisor** - creates a Wave (manually selecting Pick Lists, or triggering Automatic Wave
  Generation), sets/changes its Priority, Releases it, Cancels it.
- **Warehouse Staff** - consults a Wave's Consolidated Pick view (Business Rule 5) to pick multiple
  Shipments' worth of the same Product/Bin together; may Release a Wave via an RF scan of its own printed
  label instead of a manual UI action.
- **RF Device Foundation** - the source of `RfScanCommandDispatched` when a Wave's own label has been
  scanned (reuses the exact shared notification Put-away/Picking already consume).

## Preconditions

- Picking, Warehouse Task, Barcode Foundation, and RF Device Foundation (this session's prerequisites) are
  all complete - verified before starting.
- At least one `PickList` with `Status == Pending` exists (Picking's own Create already derives Lines from a
  Shipment and spawns linked `WarehouseTask`s - Wave Picking never creates a `PickList` itself, only groups
  pre-existing ones).

## Input

- **Create Wave (manual)**: `WarehouseId`, a list of existing `PickListId`s, `Priority`, optional `Remark`.
- **Generate Wave (automatic)**: `WarehouseId`, `MaxPickLists` (a cap), `Priority`, optional `Remark` - no
  caller-supplied `PickListId` list; eligible Pick Lists are selected by the handler itself (Business Rule 2).
- **Change Priority**: `WaveId`, new `Priority`.
- **Release** / **Cancel**: `WaveId`, no further payload (Release may also arrive via an RF scan).

## Business Rules

1. **`Wave`/`WaveLine` is a Company-owned aggregate** (`Domain/Waves/`, sibling to `Bin`/`WarehouseTask`/
   `PutAway`/`Picking` inside the same `ERP.Modules.WarehouseManagement.*` projects). `WaveLine` is a thin
   owned-child membership record only - `PickListId` (immutable, same-module reference, no navigation) and a
   denormalized `ShipmentId` (copied at Create, for display without a join). **`WaveLine` never carries
   Product/Quantity/Bin/Status fields of its own** - all of that remains exactly where Picking already put it,
   on `PickListLine`; a Wave "knows about" a Pick List only by its Id, satisfying "Wave Picking groups Pick
   Lists only" structurally, not just by convention.
2. **Wave Creation has two paths sharing one aggregate factory** (mirrors Put-away's own "one factory, two
   ways to decide inputs" precedent):
   - **Manual Wave Generation**: the caller supplies the exact `PickListId` list.
   - **Automatic Wave Generation**: `GenerateWaveCommandHandler` selects eligible Pick Lists itself - every
     `PickList` in the given `WarehouseId` with `Status == Pending` and not already a member of another
     active Wave (Business Rule 3), ordered oldest-`CreatedAt`-first (fair FIFO), capped at `MaxPickLists` -
     then calls the exact same `Wave.Create` factory Manual Generation uses. No separate domain concept
     exists for "automatic" vs "manual" Waves once created; only the *selection mechanism* differs, exactly
     like Put-away's `IsDirected` distinguishing Strategy without a second command type.
3. **Every supplied/selected `PickListId` must be eligible**, checked once at Create time (never re-checked
   afterward - Business Rule 7 explains why):
   - Must exist, belong to the same Company (`EntityNotFoundException` otherwise).
   - Must have `Status == Pending` (`WAVE_PICK_LIST_NOT_PENDING`) - a Pick List with any Line already
     confirmed/short-picked/excepted has already left `Pending` (Picking's own `TryStart`); Wave Picking
     coordinates the *release* of not-yet-started work, not work already underway.
   - Must belong to the same `WarehouseId` as every other member (`WAVE_PICK_LIST_WAREHOUSE_MISMATCH`) -
     consolidated picking only makes sense within one physical Warehouse, since Bins are Warehouse-scoped.
   - Must not already be a member of another Wave whose own `Status` is `Draft` or `Released`
     (`WAVE_PICK_LIST_ALREADY_ASSIGNED`) - one Pick List belongs to at most one active Wave at a time; a
     Cancelled or Completed Wave's own membership no longer blocks a new Wave from claiming the same Pick
     List (in practice moot for Completed - see Business Rule 3's own `Pending`-only requirement above, which
     a Completed Pick List can never satisfy again).
   Wave membership is **immutable after Create** - no Add/Remove-Pick-List-to-Wave command exists this sprint
   (mirrors `PutAwayTask.Strategy`'s/`PickList.PickingStrategy`'s own "Cancel-and-recreate, not edit"
   precedent); this keeps the eligibility check a one-time Create-time gate, never a standing invariant to
   re-verify.
4. **Priority** (`WavePriority`: Low/Medium/High/Urgent, mirrors `WarehouseTaskPriority`'s own shape) is set
   at Create and changeable via `ChangeWavePriorityCommand` any time before a terminal Wave `Status`
   (`Completed`/`Cancelled`) - mirrors `WarehouseTask.ChangePriority`'s own "changeable pre-terminal" rule. A
   Wave's own Priority is descriptive/informational only this sprint - it does not write back to any member
   `PickList`'s or `WarehouseTask`'s own Priority field (each of those already has its own independent
   Priority concept at the per-Task level, untouched).
5. **Picking Consolidation is a computed read, never stored state.** `GetWaveConsolidatedLinesQuery(WaveId)`
   loads every member `PickList`'s own `Lines` (same-module `IPickListRepository`, no HTTP hop) and groups
   them by `(ProductId, SuggestedBinId)`, summing `RequestedQuantity` across every contributing
   `PickListLine` (and listing which `ShipmentId`s/`PickListLine`s contributed) - letting a picker see "pick
   this Product from this Bin once, satisfying N Shipments" without any new persisted consolidation entity.
   This is the structural reading of "Wave Picking groups Pick Lists only": the aggregation is computed at
   query time from Picking's own already-existing data, never a parallel copy of it.
6. **Release**: `ReleaseWaveCommand` requires `Status == Draft`, transitions to `Released`. **Release has zero
   side effect on any member `PickList` or `WarehouseTask`** - no Picking command is called, no
   `IPickListRepository` write happens. `Released` is purely a visibility/coordination signal ("this group's
   Pick Lists are now released together") that the Warehouse Staff's own picking workflow (already fully
   built by the Picking sprint) observes by querying the Wave, not something Wave Picking enforces or
   triggers - the structural reading of "Picking remains responsible for execution."
7. **Wave Completion is derived automatically, never a direct command.** `WaveCompletionEventHandler`
   (`INotificationHandler<PickListCompleted>`, same-module, in-process domain event - Picking's own
   `PickListCompleted` needs no BuildingBlocks-shared notification since both aggregates live in the same
   module/assembly) checks, on every `PickListCompleted`, whether the completing `PickList` is a member of
   any `Released` Wave and, if so, whether every other member of that same Wave has also already reached
   `Completed`; if so, it calls `Wave.Complete()`. This is why Business Rule 3's eligibility check is
   deliberately one-time-only rather than continuously re-verified - Wave Completion only cares about the
   fixed membership set recorded at Create.
8. **Cancel**: `CancelWaveCommand` is available from `Draft` or `Released` (any non-terminal state) -
   transitions to `Cancelled`. **Cancelling a Wave never cascades to its member Pick Lists** - Picking remains
   independently responsible for its own `CancelPickList` action if a Supervisor also wants to stop the
   underlying picking work; this is a deliberate, documented divergence from cascading-cancel patterns
   elsewhere in this platform (e.g. Put-away's own Complete cascading to `WarehouseTask`), chosen specifically
   because Wave Picking must never reach into Picking's own execution state (Business Rule 6's same
   reasoning, applied to Cancel instead of Release).
9. **Wave History**: mirrors Warehouse Task's own mechanism exactly - `WaveHistoryEventHandler` subscribes to
   `WaveCreated`/`WavePriorityChanged`/`WaveReleased`/`WaveCompleted`/`WaveCancelled` and writes a
   `WaveHistoryEntry` row per event via a new `IWaveHistoryWriter`, read back via `GetWaveHistoryQuery`.
10. **RF Integration - Release only, reusing the existing shared notification exactly.** `WaveRfScanConfirmationHandler`
    (`INotificationHandler<RfScanCommandDispatched>`, zero project reference to `ERP.Modules.RfDevice.*`)
    filters on `TargetEntityType == "WarehouseManagement.Wave"`, resolves the `Wave` by `TargetEntityId`, and
    re-dispatches via `ISender` to the exact same `ReleaseWaveCommand` a manual UI action would call - a Wave
    label scan and a manual Release button press are structurally the same action, mirroring Put-away's/
    Picking's own "manual and RF-scan share one code path" precedent. No other Wave action (Create/Cancel/
    ChangePriority) is RF-scan-triggered this sprint. Barcode Foundation's own role is unchanged and indirect
    - RF Device already calls Barcode Foundation's `Parse` API to interpret the scan before dispatching;
    Wave Picking adds no direct dependency on Barcode Foundation beyond being a valid `EntityType` a future
    Barcode Definition could map a Wave label template to (`"WarehouseManagement.Wave"`, the same
    string-discriminator convention every prior Phase 6 sprint uses) - not built this sprint, since Wave
    doesn't itself call Barcode's `Generate` API.
11. **No Workflow-module approval routing** - mirrors every prior Phase 6 sprint's own "no Workflow" decision.

## Constraints

- `Wave.WarehouseId` is derived from its member Pick Lists at Create (Business Rule 3) and is immutable
  afterward.
- `WaveLine.PickListId`/`ShipmentId` are immutable after Create - no membership edit command exists.
- This sprint introduces **zero** new cross-module HTTP ports - Wave Picking reuses `IPickListRepository`
  (same module, direct DI) for both eligibility checking and Consolidated Pick reads, and the existing shared
  `RfScanCommandDispatched` BuildingBlocks notification for Release-by-scan. No project reference to
  `ERP.Modules.RfDevice.*`, `ERP.Modules.Core.Barcode.*`, or `ERP.Modules.Sales.*` anywhere in this feature.
- Wave Picking never calls `IInventoryPostingService` or any Inventory-shaped port - no handler in this
  feature injects one, structurally satisfying "Wave Picking never modifies Inventory."

## Dependencies

- Picking (`IPickListRepository`, reused unchanged - same module, direct DI; read-only except for the
  eligibility check's own load, which mutates nothing).
- RF Device Foundation, indirectly, via the existing shared
  `ERP.BuildingBlocks.Application.RfDevice.RfScanCommandDispatched` notification (reused unchanged from
  Put-away/Picking).
- Audit (`IAuditableCommand` on every command).
- Permission module (new `WarehouseManagement.Wave.*` permissions).
- Explicitly **not** a dependency: Inventory's Posting Service, Sales' `Shipment` (Wave never reads/writes
  Sales directly - `ShipmentId` on `WaveLine` is a denormalized display copy sourced from the member
  `PickList` itself, not a fresh Sales lookup), Barcode Foundation directly (RF Device's own existing
  dependency on it is sufficient - see Business Rule 10).

## Workflow

```
(Create - manual PickListIds, or auto-selected) --> Draft
Draft --ChangePriority--> Draft
Draft --Release (manual or RF scan)--> Released
Released --ChangePriority--> Released
Released --(every member PickList reaches Completed, derived automatically)--> Completed
Draft/Released --Cancel--> Cancelled (member Pick Lists untouched)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `WarehouseManagement.Wave.Create` | Create a Wave manually |
| `WarehouseManagement.Wave.Generate` | Trigger Automatic Wave Generation |
| `WarehouseManagement.Wave.Read` | Read/search Waves, read the Consolidated Pick view, read History |
| `WarehouseManagement.Wave.ChangePriority` | Change a Wave's Priority |
| `WarehouseManagement.Wave.Release` | Release a Draft Wave (manual path) |
| `WarehouseManagement.Wave.Cancel` | Cancel a Draft or Released Wave |

RF-scan-driven Release reuses `Release`'s own command handler internally - no separate "release via scan"
permission exists, mirroring Put-away's/Picking's own precedent.

## Required Data

Wave: `Id`, `TenantId`, `CompanyId`, `WarehouseId`, `Priority`, `Status`, `Remark`, `CreatedAt`/`By`,
`UpdatedAt`/`By`, `RowVersion`.

WaveLine (owned entity): `Id`, `PickListId`, `ShipmentId`.

WaveHistoryEntry: mirrors `WarehouseTaskHistoryEntry`'s own shape - `WaveId`, `EventType`, `Detail`,
`OccurredAt`, `ActorId`.

## API Candidates

- `POST /api/v1/warehouse-management/waves` (manual Create)
- `POST /api/v1/warehouse-management/waves/generate` (Automatic Wave Generation)
- `GET /api/v1/warehouse-management/waves`
- `GET /api/v1/warehouse-management/waves/{id}`
- `GET /api/v1/warehouse-management/waves/{id}/consolidated-lines`
- `GET /api/v1/warehouse-management/waves/{id}/history`
- `POST /api/v1/warehouse-management/waves/{id}/priority`
- `POST /api/v1/warehouse-management/waves/{id}/release`
- `POST /api/v1/warehouse-management/waves/{id}/cancel`

## Database Candidates

`warehouse_management.Wave` / `warehouse_management.WaveLine` / `warehouse_management.WaveHistoryEntry` - same
schema as every other Warehouse Management aggregate, same-module FK from `WaveLine` to `PickList`, no
cross-module FK.

## Acceptance Criteria

- Given 3 `Pending` Pick Lists in the same Warehouse, when a Wave is Created manually with all 3
  `PickListId`s, then the Wave has 3 `WaveLine`s and `Status == Draft`.
- Given a `PickList` already a member of a `Released` Wave, when a second Wave Create attempts to include it,
  then `BusinessRuleViolationException` (`WAVE_PICK_LIST_ALREADY_ASSIGNED`) is thrown and no Wave is created.
- Given a `PickList` with `Status == InProgress` (a Line already confirmed), when included in a Create
  request, then `WAVE_PICK_LIST_NOT_PENDING` is thrown.
- Given `GenerateWaveCommand` with `MaxPickLists = 2` and 5 eligible Pending Pick Lists in the Warehouse, then
  the resulting Wave has exactly 2 `WaveLine`s, the 2 oldest-created eligible Pick Lists.
- Given a Draft Wave, when Release is called, then `Status == Released` and no member `PickList`/
  `WarehouseTask` status changed.
- Given a Released Wave whose every member `PickList` reaches `Completed` (via Picking's own
  `CompletePickListCommand`, called independently per Pick List), then the Wave's own `Status` becomes
  `Completed` without any direct call to a Wave command.
- Given a Released Wave with 2 of 3 members `Completed`, then the Wave's own `Status` remains `Released`
  until the third also completes.
- Given a Wave, when Cancel is called, then `Status == Cancelled` and every member `PickList`'s own `Status`
  is unchanged.
- Given a Wave with 2 members from different Shipments both containing the same `ProductId`/`SuggestedBinId`,
  when the Consolidated Pick view is queried, then one grouped row is returned with `RequestedQuantity`
  summed across both.
- Given an `RfScanCommandDispatched` notification whose `TargetEntityType == "WarehouseManagement.Wave"` and
  `TargetEntityId` resolves to a Draft Wave, then `ReleaseWaveCommand` is invoked and the Wave reaches
  `Released`.
- Given a `Wave` belonging to another Company, when read/released/cancelled by a caller in a different
  Company, then `EntityNotFoundException` is thrown.

## Edge Cases

- `GenerateWaveCommand` finding zero eligible Pick Lists: returns a `BusinessRuleViolationException`
  (`WAVE_NO_ELIGIBLE_PICK_LISTS`) rather than creating an empty Wave (mirrors `PickList.Create`'s own
  "at least one Line required" guard).
- A `RfScanCommandDispatched` notification whose `TargetEntityType` is anything other than
  `"WarehouseManagement.Wave"`, or whose `TargetEntityId` does not resolve to an existing Wave, or resolves
  to a Wave not in `Draft` (already `Released`/`Completed`/`Cancelled`): silently ignored for the first two
  cases (mirrors Put-away's/Picking's own identical handling); the third surfaces `ReleaseWaveCommand`'s own
  ordinary `WAVE_INVALID_TRANSITION` guard exception, logged, not retried.
- A member `PickList` is independently Cancelled by Picking (its own `CancelPickListCommand`) after the Wave
  was Created but before Release/Completion: the Wave itself is unaffected structurally (no code path checks
  member status except the derived-Completion handler, which simply never reaches "every member Completed"
  for that Wave, leaving it `Released` indefinitely) - a known, accepted gap this sprint does not resolve
  (see "Integration Points"); a Supervisor observing a stuck Wave must Cancel it manually.
- Two Pick Lists in the same Create request that already share a `ShipmentId` (should not normally occur,
  since Picking enforces one Pick List per Shipment): both are still accepted as independent `WaveLine`s - no
  additional uniqueness constraint on `ShipmentId` within a Wave, since Picking's own invariant already makes
  this practically unreachable.

## Unit Test

- `WaveTests`: Create guards (empty membership, WarehouseId mismatch enforcement happens at the Application
  layer, not the constructor - mirrors `PickList`'s own split of cross-aggregate checks into the handler),
  ChangePriority guard (non-terminal only), Release guard (`Draft` only), Cancel guard (non-terminal only),
  Complete guard (internal, called only by the completion handler).

## Integration Test

- `WaveRepositoryTests`: round-trip persistence including the owned `WaveLine` collection.
- `WavePermissionTests`: reflection-based policy assertions for all 6 permissions.
- `WaveCompanyGuardTests`: cross-company isolation.
- `WavePipelineEndToEndTests`: manual Create → Release → (complete every member Pick List via Picking's own
  real handlers) → Wave auto-`Completed`; Automatic Generation respecting `MaxPickLists`/FIFO ordering/
  eligibility filtering; duplicate-membership rejection; WarehouseId-mismatch rejection; Cancel leaving
  members untouched; Consolidated Pick view grouping across two Shipments.
- `WaveRfScanIntegrationTests`: publishes a real `RfScanCommandDispatched` notification through MediatR and
  asserts `ReleaseWaveCommand` executed and the Wave reached `Released`.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Waves/` folder inside the existing `ERP.Modules.WarehouseManagement.*` projects, sibling to `Bins/`,
`WarehouseTasks/`, `PutAway/`, `Picking/` - same module, same schema, direct same-module reference to
`IPickListRepository` (no HTTP hop).

## Aggregate shape

| Wave (`CompanyOwnedAggregateRoot<Guid>`, `warehouse_management` schema) | |
|---|---|
| WarehouseId | Guid, immutable, derived from members at Create |
| Priority | `WavePriority`: Low=0, Medium=1, High=2, Urgent=3 |
| Status | `WaveStatus`: Draft=0, Released=1, Completed=2, Cancelled=3 |
| Remark | string? |
| Lines | owned `IReadOnlyCollection<WaveLine>` |

| WaveLine (owned entity) | |
|---|---|
| PickListId | Guid, immutable |
| ShipmentId | Guid, immutable, denormalized |

## CQRS shape

Commands: `CreateWaveCommand`, `GenerateWaveCommand`, `ChangeWavePriorityCommand`, `ReleaseWaveCommand`,
`CancelWaveCommand`. Queries: `GetWaveByIdQuery`, `SearchWavesQuery`, `GetWaveConsolidatedLinesQuery`,
`GetWaveHistoryQuery`.

## Cross-module / same-module event subscriptions

`WaveCompletionEventHandler : INotificationHandler<PickListCompleted>` (Application layer, same module -
`ERP.Modules.WarehouseManagement.Domain.Picking.Events`, no cross-module reference at all) - on every
completed Pick List, checks whether it belongs to a `Released` Wave whose every other member is also
`Completed`, and if so calls `Wave.Complete()`.

`WaveRfScanConfirmationHandler : INotificationHandler<RfScanCommandDispatched>` (Application layer,
referencing only `ERP.BuildingBlocks.Application.RfDevice`, never `ERP.Modules.RfDevice.*`) - filters
`TargetEntityType == "WarehouseManagement.Wave"`, re-dispatches to `ReleaseWaveCommand` via `ISender`.

## Module boundary confirmation

Zero new cross-module ports. `module-boundary-standard.md`'s "Warehouse Management Module" section gains
"Wave (groups Pick Lists only, never modifies Inventory)" under Owns; no change to its May Read/Write/Never
Updates lists, since Wave introduces no new external dependency beyond what Picking/Put-away already
established.

## Amendment (2026-07-23) — Batch Picking, Zone Picking, Route Optimization

A follow-up instruction on this same sprint added three named capabilities to the original Business
Requirements list: **Batch Picking**, **Zone Picking**, **Route Optimization**. All three are satisfied as
**additional computed reads over the exact same data** `GetWaveConsolidatedLinesQuery` already exposes
(Business Rule 5) - no new domain state, no new aggregate, no new write command. This keeps them inside "Wave
groups Pick Lists only": none of the three introduces a second copy of anything Picking already owns.

12. **Batch Picking is exactly what `GetWaveConsolidatedLinesQuery` already is** - picking one Product's total
    quantity across every contributing Shipment/Pick List Line in a single trip, instead of walking the same
    Bin once per Shipment. No separate "Batch" concept or command exists; this is a naming/documentation
    clarification, not new code - the Consolidated Pick view **is** the platform's Batch Picking capability.
13. **Zone Picking** (`GetWaveZonePickViewQuery`) groups the same consolidated `(ProductId, SuggestedBinId)`
    rows by the resolved Bin's own `ZoneCode` (looked up via the existing same-module `IBinRepository`,
    reused unchanged) - so a Wave's picking work can be split across multiple Warehouse Staff, each assigned
    one Zone, working in parallel. This is purely a different `GROUP BY` over Consolidation's own already-
    computed contributions; a `SuggestedBinId` of `null` (Manual-strategy Lines never resolve one - Picking's
    own Business Rule 3) is grouped under an explicit `Unassigned` zone bucket rather than dropped.
14. **Route Optimization** (`GetWaveRouteQuery`) orders the same consolidated rows into a suggested pick
    sequence by each resolved Bin's own `ZoneCode`/`AisleCode`/`RackCode`/`ShelfCode` path (ascending,
    lexicographic) - a **documented proxy for real travel-distance optimization**, identical in spirit to
    Put-away's own `NearestEmptyBin` strategy and Bin / Location Management's own "Integration Points" note:
    this platform has no physical coordinate/layout model to compute an actual shortest path from, so the
    Zone/Aisle/Rack/Shelf location path (already a structured, independently-indexed set of fields on `Bin`)
    is the only ordering signal available. Rows with no resolved `SuggestedBinId` (Manual strategy) sort last,
    grouped together, since there is no location signal to order them by at all. A future sprint with a real
    coordinate/distance model could replace this ordering function without changing the query's own shape or
    consumers - see "Integration Points."
15. **No new permission is required for any of the three** - all three are read-only projections reachable
    only from an already-loaded Wave, gated by the existing `WarehouseManagement.Wave.Read` policy, exactly
    like `GetWaveConsolidatedLinesQuery` itself.

### Additional API Candidates

- `GET /api/v1/warehouse-management/waves/{id}/zone-pick-view`
- `GET /api/v1/warehouse-management/waves/{id}/route`

### Additional Acceptance Criteria

- Given a Wave whose consolidated rows resolve to Bins in Zones `"A"` and `"B"`, when the Zone Pick view is
  queried, then two groups are returned, each containing only the rows whose Bin belongs to that Zone.
- Given a Wave with one Manual-strategy member Pick List whose Lines never resolved a `SuggestedBinId`, when
  the Zone Pick view is queried, then those rows appear under an explicit `Unassigned` group, never silently
  dropped.
- Given a Wave whose consolidated rows resolve to Bins `A-01-01-01`, `A-01-02-01`, and `B-01-01-01`, when the
  Route view is queried, then the returned sequence is ordered `A-01-01-01` → `A-01-02-01` → `B-01-01-01`
  (Zone, then Aisle, then Rack, then Shelf, ascending).

## Integration Points (future sprints, not built now)

- A member `PickList` being independently Cancelled after Wave Create is not reconciled back onto the Wave
  this sprint (Edge Cases) - a future sprint could subscribe to `PickListCancelled` the same way
  `WaveCompletionEventHandler` subscribes to `PickListCompleted`, either auto-removing the member or flagging
  the Wave for Supervisor attention.
- Wave Picking's own printed label (for RF-scan Release) has no `BarcodeDefinition`/`GeneratedBarcode`
  wiring yet - a future sprint could register `"WarehouseManagement.Wave"` as a Barcode Foundation
  `EntityType` and call its `Generate` API from a Wave detail screen, exactly as already proven for eight
  other EntityTypes in Barcode Foundation's own test suite.
- Cross Dock (the other remaining Phase 6 feature) is unaffected by this sprint's own design - Wave's
  `WarehouseId` scoping and Consolidated Pick view are both generic enough to be reused by a future Cross
  Dock sprint if it also needs a grouping-and-release construct, though nothing here presumes that reuse.
- Route Optimization's Zone/Aisle/Rack/Shelf-path ordering (Amendment, Business Rule 14) is a documented
  proxy, not a real shortest-path computation - the same honest limitation Put-away's `NearestEmptyBin`
  strategy already carries. A future sprint adding real Bin coordinates/distances (or a warehouse-layout
  graph) could replace `GetWaveRouteQuery`'s own ordering function without changing its query shape, request/
  response contract, or any consumer.

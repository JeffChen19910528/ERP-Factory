# Serial Number Management

## Business Goal

Complete the third and final planned promotion of a Stock Ledger identifier string into a first-class,
Inventory-owned master-data aggregate (after Lot and Batch) - a Serial Number identifies one physical unit,
not a group of units, so its own master-data shape and its own read-query semantics (Availability, History,
Reservation) differ from Lot/Batch in ways this document calls out explicitly, even though the aggregate's
overall shape and lifecycle vocabulary are kept identical for platform consistency.

## Actors

- **Warehouse/Quality Staff** - registers a Serial's master data (at or after receipt), updates its optional
  Lot/Batch association, changes its quality-control status.
- **Any authenticated user with `Inventory.Serial.Read`** - looks up a Serial's details, availability,
  movement history, and reservation (Serial Inquiry/Traceability).

## Preconditions

- The Inventory Stock Ledger Foundation, Inventory Posting Service, Lot Management, and Batch Management
  already exist (all four verified present before starting this sprint, per its own explicit prerequisite
  check).
- The Product referenced by a Serial must already exist (`IProductValidationService`).
- If a Serial is linked to a Lot and/or Batch, each must already exist, belong to the same Company, and
  reference the same Product (`ILotRepository`/`IBatchRepository`, read-only - same module).

## Input

- Product.
- Serial Number (required, unique per Company+Product).
- Lot (optional).
- Batch (optional).
- Remarks (optional).

Unlike Lot/Batch, this feature's own Business Requirements list no Manufacturing Date, Expiration Date, or
Supplier identifier for Serial - a Serial Number's own master-data shape is deliberately minimal (identity +
optional Lot/Batch association + Status), reflecting that per-unit manufacturing/expiration data, where it
exists, already lives on whichever Lot/Batch the unit is associated with; a Serial does not duplicate those
fields onto itself.

## Business Rules

1. **Serial** is the aggregate root (`Domain/Serials/`) - `CompanyOwnedAggregateRoot<Guid>`, scoped to one
   Product. `(CompanyId, ProductId, SerialNumber)` is unique. No owned child collection.
2. **"Serial references Batch and/or Lot where applicable"**: `Serial.LotId` and `Serial.BatchId` (both
   `Guid?`) are independent, optional references to existing `Lot`/`Batch` aggregates - a Serial may have
   neither, either, or both, since not every serialized Product is grouped by Lot or Batch. Each, when
   present, is validated the same way `Batch.LotId` already is (exists, same Company, same Product) -
   `SERIAL_LOT_PRODUCT_MISMATCH`/`SERIAL_BATCH_PRODUCT_MISMATCH` otherwise. These are genuine FKs between
   Inventory-owned master-data aggregates, distinct from the Stock Ledger's own natural-key-only
   correlation (Business Rule 4).
3. **Serial Status**: `SerialStatus` - Active (default), Quarantined, Recalled, Expired, Closed - the same
   five-state vocabulary and transition rules as `LotStatus`/`BatchStatus` (Quarantine/Release/Recall/
   Expire/Close), purely informational/traceability, never gating `IInventoryPostingService`. Kept
   identical to Lot/Batch for platform consistency even though "Expired" is a less natural fit for a single
   unit than for a date-bearing Lot/Batch - a Quality user may still use it to mark a unit as past its
   usable life if that information is tracked elsewhere (e.g. on the unit's own Lot).
4. **"Inventory Transactions reference Serial by business key" - the central, new architecture work this
   sprint required**: unlike `LotNumber`/`BatchNumber` (both already present on `StockItem`/
   `InventoryTransaction` since Phase 4.5, and both already fully threaded through every posting method as
   of the Lot/Batch Management sprints), **no serial-level business key existed anywhere in the Stock Ledger
   before this sprint** - only `ReservationAllocation.SerialNumbers` (a `List<string>`, built for
   serialized-product reservation tracking, unrelated to posting). Because a single posted transaction can
   cover many physical units at once (e.g. a Goods Receipt of quantity 10 for a serialized Product touches
   10 distinct serials), the natural shape for this business key is a collection, not a single string -
   `InventoryTransaction` gains a new, optional `SerialNumbers` (`IReadOnlyCollection<string>`, stored as a
   comma-joined column, mirroring `ReservationAllocation.SerialNumbers`'s own already-established EF
   `ValueConverter`/`ValueComparer` pattern exactly) populated only when the caller supplies one.
   `PostReceiptRequest`/`PostIssueRequest`/`PostAdjustmentRequest` each gain a new, optional, trailing
   `SerialNumbers` parameter (default `null`/empty - every existing call site across Goods Receipt, Purchase
   Return, Cycle Count, Stock Adjustment, and Stock Transfer continues to compile and behave identically
   unchanged, since none of them currently populates serials). No `SerialId` foreign key is added anywhere -
   the collection stores the plain string values, exactly as `ReservationAllocation` already does.
5. **Serial Creation**: identical independence-from-posting rule as Lot/Batch Creation - a Serial record is
   created explicitly, independently of any posting; it never touches `StockItem`/`InventoryTransaction`. A
   Serial can be registered before or after a Goods Receipt first posts a transaction whose `SerialNumbers`
   collection happens to include it.
6. **Serial Traceability / Serial Inquiry / Serial History**: `GetSerialHistoryQuery` returns every
   `InventoryTransaction` row whose own `SerialNumbers` collection contains this Serial's `SerialNumber`,
   for the matching `(CompanyId, ProductId)`, ordered by `TransactionDate` - already covers every
   integration named in this sprint (Goods Receipt, Purchase Return, Cycle Count, Stock Adjustment, Stock
   Transfer) the moment any of those callers chooses to populate `SerialNumbers` on its own posting call
   (no further code changes required in any of those five features beyond the one-time, already-complete
   `IInventoryPostingService` extension in Business Rule 4).
7. **Serial Availability**: unlike Lot/Batch (which sum `StockItem.OnHandQuantity`/`ReservedQuantity` across
   Warehouses, since `StockItem` itself is Lot/Batch-scoped), `StockItem` has no per-serial row to read -
   Serial Availability is instead **derived from transaction history**: net quantity = sum of `In`-direction
   `Quantity` minus sum of `Out`-direction `Quantity` across every `InventoryTransaction` whose
   `SerialNumbers` contains this Serial (a unit is "On Hand" when net quantity is positive, "Not On Hand"
   otherwise - a Serial physically represents exactly one unit, so this nets to 0 or 1 in the well-formed
   case), cross-referenced against `ReservationAllocation.SerialNumbers` (existing, unchanged) to report
   whether an active, unreleased reservation currently holds it.
8. **Serial Reservation**: `GetSerialReservationsQuery` reads existing `ReservationAllocation` rows whose
   own `SerialNumbers` collection contains this Serial's `SerialNumber` - a read-only view; introduces no
   new reservation-writing capability, `InventoryReservation`'s own mechanics are completely unchanged.
9. **"Do not duplicate Stock Ledger information"**: `Serial` never stores on-hand/reserved state - Business
   Rules 7 and 8 are both computed live at query time from `InventoryTransaction`/`ReservationAllocation`.

## Constraints

- Filtering `InventoryTransaction`/`ReservationAllocation` rows by "does this comma-joined collection contain
  exactly this Serial Number" is done by materializing the Company+Product-scoped candidate rows server-side
  and then testing exact collection membership client-side (`.Contains(serialNumber)` against the
  materialized `List<string>`) - never a SQL `LIKE`/substring match, which would risk a false match (e.g.
  `"SN-1"` incorrectly matching a stored value containing `"SN-10"`). This mirrors the same
  materialize-then-filter shape Lot/Batch Reservation reads already use for the unrelated SQLite-`APPLY`
  limitation, applied here for a correctness reason instead.
- `SerialNumber` is immutable after Create.
- Deleting a Serial is not supported this pass (only `Close`), consistent with "never hard delete business
  data."
- No bulk/batch Serial-generation capability is introduced this pass (e.g. auto-creating N serials from one
  Goods Receipt line) - Serial Creation is one record at a time, mirroring Lot/Batch Creation's own scope.

## Dependencies

- Inventory Stock Ledger Foundation (`StockItem`, `InventoryTransaction`) - read/extended (Business Rule 4).
- Lot Management (`Lot`, `ILotRepository`) / Batch Management (`Batch`, `IBatchRepository`) - read-only
  dependencies for the optional `LotId`/`BatchId` links.
- Inventory's own `InventoryReservation`/`ReservationAllocation` - read-only dependency for Serial
  Reservation (its own `SerialNumbers` field, already built, unchanged).
- Product module (`IProductValidationService`).
- Audit (every command is `IAuditableCommand`).
- No Workflow, no Attachment integration this pass (same scope boundary as Lot/Batch Management).

## Permission Matrix

| Permission | Notes |
|---|---|
| `Inventory.Serial.Create` | Create a new Serial record |
| `Inventory.Serial.Read` | GetById/Search/Availability/History/Reservations |
| `Inventory.Serial.Update` | Correct LotId/BatchId/Remark |
| `Inventory.Serial.ManageStatus` | Quarantine/Release/Recall/Expire/Close |

## Required Data

Serial: Id, TenantId, CompanyId, ProductId, SerialNumber, LotId (nullable), BatchId (nullable), Status,
Remark, CreatedAt/By, UpdatedAt/By, DeletedAt/By, RowVersion.

`InventoryTransaction` gains: SerialNumbers (nullable/empty `IReadOnlyCollection<string>`, comma-joined
column).

## API Candidates

- `POST /api/v1/inventory/serials`
- `GET /api/v1/inventory/serials`
- `GET /api/v1/inventory/serials/{id}`
- `PUT /api/v1/inventory/serials/{id}`
- `POST /api/v1/inventory/serials/{id}/quarantine`
- `POST /api/v1/inventory/serials/{id}/release`
- `POST /api/v1/inventory/serials/{id}/recall`
- `POST /api/v1/inventory/serials/{id}/expire`
- `POST /api/v1/inventory/serials/{id}/close`
- `GET /api/v1/inventory/serials/{id}/availability`
- `GET /api/v1/inventory/serials/{id}/history`
- `GET /api/v1/inventory/serials/{id}/reservations`

## Database Candidates

`inventory.serials` (no owned child table). `inventory.InventoryTransaction` gains a `SerialNumbers` column.

## Acceptance Criteria

- Given a Goods Receipt posted with `SerialNumbers = ["SN-1"]` for quantity 1, when a Serial record "SN-1"
  is registered and `GetSerialAvailabilityQuery` is called, then it reports On Hand.
- Given that same Serial is later issued (e.g. via a Stock Transfer's Issue half posted with
  `SerialNumbers = ["SN-1"]`), when `GetSerialAvailabilityQuery` is called again, then it reports Not On
  Hand (net quantity 0).
- Given a Serial with transactions posted by Goods Receipt and Cycle Count (two different `ReferenceType`s,
  both including this serial in their own `SerialNumbers`), when `GetSerialHistoryQuery` is called, then
  both are returned.
- Given a Serial created with both a `LotId` and a `BatchId` for the same Product, then `GetSerialById`
  returns both unchanged.
- Given a Serial created with a `LotId` referencing a Lot for a *different* Product, then
  `SERIAL_LOT_PRODUCT_MISMATCH` is thrown (the same check independently for `BatchId` ->
  `SERIAL_BATCH_PRODUCT_MISMATCH`).
- Given a Serial belonging to another Company, when read/updated/status-changed by a caller in a different
  Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's first line
  of code).

## Edge Cases

- A Serial appearing in a transaction's `SerialNumbers` with no registered `Serial` record: an accepted,
  documented, non-blocking gap, identical in spirit to Lot/Batch's own.
- A Serial with no Lot and no Batch at all: fully valid.
- The same Serial Number text reused across two different Products: not a conflict - uniqueness is scoped
  to `(CompanyId, ProductId, SerialNumber)`.

## Unit Test

- `SerialTests`: Create guards (SerialNumber required), all 5 status-transition guard clauses,
  UpdateDetails (including changing/clearing `LotId`/`BatchId`).
- `InventoryTransactionTests`: `CreateReceipt`/`CreateIssue`/`CreateAdjustment` each accept and store an
  optional `SerialNumbers` collection unchanged when omitted.

## Integration Test

- `SerialRepositoryTests`: round-trip, uniqueness constraint.
- `SerialPermissionTests`: reflection-based policy assertions for all 4 permissions.
- `SerialPipelineEndToEndTests`: Create a Serial (with and without Lot/Batch links), seed real
  `InventoryTransaction` rows carrying this Serial in their own `SerialNumbers` via the existing
  `PostGoodsReceiptCommandHandler` (extended call) and a real `InventoryReservation` allocation whose own
  `SerialNumbers` includes it, then verify `GetSerialAvailabilityQuery`/`GetSerialHistoryQuery`/
  `GetSerialReservationsQuery` read them correctly; full status-transition lifecycle; Lot/Batch
  product-mismatch rejections; cross-company isolation.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Serials` folder, sibling to `Batches`/`Lots`/`StockTransfers`/`StockAdjustments`/`CycleCounts`/
`Transactions`/`Reservations`/`Stock`, inside the existing Inventory module.

## Aggregate shape

| Serial (`CompanyOwnedAggregateRoot<Guid>`, `inventory` schema) | |
|---|---|
| ProductId | Guid |
| SerialNumber | string, required, unique per `(CompanyId, ProductId)` |
| LotId | Guid? - optional reference to an existing `Lot` |
| BatchId | Guid? - optional reference to an existing `Batch` |
| Status | `SerialStatus`: Active=0, Quarantined=1, Recalled=2, Expired=3, Closed=4 - identical shape to `LotStatus`/`BatchStatus` |
| Remark | string? |

No Manufacturing/Expiration Date, no Supplier identifier - deliberately narrower than Lot/Batch (this
sprint's own Business Requirements do not name them for Serial).

## The one genuinely new piece of Stock Ledger surface this sprint adds

`InventoryTransaction.SerialNumbers` (`IReadOnlyCollection<string>`, nullable/empty, comma-joined column via
the same `ValueConverter`/`ValueComparer` pair `ReservationAllocationConfiguration` already uses for
`ReservationAllocation.SerialNumbers`). `PostReceiptRequest`/`PostIssueRequest`/`PostAdjustmentRequest` each
gain a new optional trailing `SerialNumbers` parameter; `InventoryPostingService`'s three posting methods
thread it through to `InventoryTransaction.CreateReceipt`/`CreateIssue`/`CreateAdjustment` (each of which
also gains the matching optional parameter). This is the direct, necessary consequence of "Inventory
Transactions reference Serial by business key" - unlike Lot/Batch, there was no pre-existing field to reuse,
so a minimal, additive, fully backward-compatible one had to be added. No existing caller (Goods Receipt,
Purchase Return, Cycle Count, Stock Adjustment, Stock Transfer) is required to change - all continue to omit
`SerialNumbers` and behave exactly as before.

## Two different kinds of "reference to Lot/Batch" - Serial has both, same distinction as Batch

1. **Stock Ledger -> Serial** (`InventoryTransaction.SerialNumbers`): business-key-only (a list of plain
   strings), no `SerialId` FK - `IInventoryPostingService` remains completely unaware that the `Serial`
   aggregate exists, exactly mirroring how it remains unaware of `Lot`/`Batch`.
2. **Serial -> Lot, Serial -> Batch** (`Serial.LotId`, `Serial.BatchId`): genuine FKs between
   Inventory-owned master-data aggregates, each independently optional, each validated the same way
   `Batch.LotId` already is.

## CQRS shape

Commands: `CreateSerialCommand`, `UpdateSerialDetailsCommand`, `QuarantineSerialCommand`,
`ReleaseSerialCommand`, `RecallSerialCommand`, `ExpireSerialCommand`, `CloseSerialCommand`. Queries:
`GetSerialByIdQuery`, `SearchSerialsQuery`, `GetSerialAvailabilityQuery`, `GetSerialHistoryQuery`,
`GetSerialReservationsQuery` - identical CQRS shape to Lot/Batch Management, one-for-one, with
Availability/History/Reservations each reading via collection-membership rather than exact-string-match
(Business Rule 7/8, Constraints).

## Module boundary confirmation

Product validation reuses `IProductValidationService` unchanged. `ILotRepository`/`IBatchRepository` are
read directly (same module) to validate optional `LotId`/`BatchId` - no new cross-module port.
`IInventoryTransactionRepository`'s own DbSet and `InventoryReservation`'s own DbSet are read directly by
the read queries. No code changes are required in Goods Receipt/Purchase Return/Cycle Count/Stock
Adjustment/Stock Transfer, or in Lot/Batch Management themselves, to be "integrated with" by this feature -
the one shared piece of new surface (`InventoryTransaction.SerialNumbers`) is opt-in for every existing and
future caller.

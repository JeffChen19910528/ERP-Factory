# Batch Management

## Business Goal

Give Batch the same first-class, Inventory-owned master-data treatment Lot Management gave Lot - a Batch
Number stops being just a string on `StockItem`/`InventoryTransaction`/every posting document's own lines,
and gains its own identity, quality-control lifecycle, and (optionally) an explicit link to the Lot it
belongs to. This is a second master-data/traceability layer *over* the same Stock Ledger Lot Management
already reads from - Batch does not replace or duplicate anything either of them already tracks.

## Actors

- **Warehouse/Quality Staff** - registers a Batch's master data (at or after receipt), updates its details,
  changes its quality-control status (Quarantine/Release/Recall/Expire/Close), optionally links it to a Lot.
- **Any authenticated user with `Inventory.Batch.Read`** - looks up a Batch's details, availability, movement
  history, and reservations (Batch Inquiry/Traceability).

## Preconditions

- The Inventory Stock Ledger Foundation, Inventory Posting Service, and Lot Management already exist (all
  three verified present before starting this sprint, per its own explicit prerequisite check) - every
  Goods Receipt/Purchase Return/Cycle Count/Stock Adjustment/Stock Transfer already writes
  `BatchNumber`-tagged `StockItem`/`InventoryTransaction` rows that this feature reads, and none of them, nor
  Lot Management, requires any code change to support Batch Management.
- The Product referenced by a Batch must already exist (`IProductValidationService`).
- If a Batch is linked to a Lot, that Lot must already exist, belong to the same Company, and reference the
  same Product (`ILotRepository`, read-only - same module, not a boundary crossing).

## Input

- Product.
- Batch Number (required, unique per Company+Product).
- Lot (optional - "where applicable": not every Product uses Lot-level grouping above Batch-level).
- Manufacturing Date (optional).
- Expiration Date (optional).
- Supplier Batch Number (optional - the supplier's own batch identifier, distinct from this platform's own
  Batch Number).
- Remarks (optional).

## Business Rules

1. **Batch** is the aggregate root (`Domain/Batches/`) - `CompanyOwnedAggregateRoot<Guid>`, scoped to one
   Product. `(CompanyId, ProductId, BatchNumber)` is unique. Mirrors `Lot`'s own shape exactly (no owned
   child collection, no posting responsibility).
2. **"Batch references Lot where applicable"**: `Batch.LotId` (`Guid?`) is an optional reference to an
   existing `Lot` aggregate - unlike the Stock Ledger's own relationship to Lot/Batch (which is natural-key
   only, per Lot Management's own Architecture Notes), this is a genuine internal foreign key between two
   Inventory-owned master-data aggregates, not a Stock-Ledger coupling. Not every Product uses Lot-level
   grouping above Batch-level, so the reference is optional and, when present, is validated (the Lot must
   exist, belong to the same Company, and reference the same Product) but is otherwise just an identifier -
   `Batch` never copies `Lot`'s own fields (no duplicated `ExpirationDate` reasoning-by-inheritance; a Batch
   has its own dates, which may legitimately differ from its parent Lot's).
3. **Batch Creation**: identical independence-from-posting rule as Lot Creation - a Batch record is created
   explicitly, independently of any posting; it never touches `StockItem`/`InventoryTransaction`. A Batch
   can be registered before or after a Goods Receipt first posts a `StockItem` row under the same
   `BatchNumber`.
4. **Manufacturing Date / Expiration Date / Supplier Batch Number**: captured at Create, correctable
   afterward via `UpdateBatchDetailsCommand` (same reasoning as Lot's own `UpdateLotDetailsCommand`).
5. **Batch Status**: `BatchStatus` - Active (default), Quarantined, Recalled, Expired, Closed - the exact
   same five-state shape and transition rules as `LotStatus` (Quarantine/Release/Recall/Expire/Close),
   purely informational/traceability, never gating `IInventoryPostingService`.
6. **"Inventory Transactions reference Batch by business key"**: `StockItem.BatchNumber`/
   `InventoryTransaction.BatchNumber` (already-existing fields, unchanged since Phase 4.5) are the
   reference - no `BatchId` foreign key is added to either type, and `IInventoryPostingService`/
   `PostReceiptRequest`/`PostIssueRequest`/`PostAdjustmentRequest` require zero changes, mirroring Lot
   Management's own central architecture decision exactly, for the identical reason: keeping
   `IInventoryPostingService` unaware of `Batch` is what makes "Batch lifecycle remains independent from
   Inventory Transactions" real rather than aspirational.
7. **Batch Traceability / Batch Inquiry / Batch History**: `GetBatchHistoryQuery` returns every
   `InventoryTransaction` row for `(CompanyId, ProductId, BatchNumber)`, ordered by `TransactionDate` -
   already covers every integration named in this sprint (Goods Receipt, Purchase Return, Cycle Count, Stock
   Adjustment, Stock Transfer) because each already posts through `IInventoryPostingService` with its own
   `ReferenceType` tag, already stored on `InventoryTransaction.ReferenceType`.
8. **Batch Availability**: `GetBatchAvailabilityQuery` reads the matching `StockItem` row(s) for
   `(CompanyId, ProductId, BatchNumber)` across every Warehouse, returning OnHand/Reserved/Available per
   Warehouse plus a Company-wide total.
9. **Batch Reservation**: `GetBatchReservationsQuery` reads existing `ReservationAllocation` rows (owned by
   the pre-existing `InventoryReservation` aggregate) matching `(ProductId, BatchNumber)` - a read-only view;
   introduces no new reservation-writing capability.
10. **"Do not duplicate Stock Ledger information"**: `Batch` never stores `OnHandQuantity`,
    `ReservedQuantity`, or a copy of any `InventoryTransaction` - every quantity/movement fact is read live at
    query time, exactly like Lot Management.

## Constraints

- No foreign key exists from `StockItem`/`InventoryTransaction` to `Batch` (Business Rule 6) - a
  `StockItem`/`InventoryTransaction` row can reference a `BatchNumber` with no corresponding `Batch` record;
  `GetBatchAvailabilityQuery`/`GetBatchHistoryQuery` are keyed on `(ProductId, BatchNumber)` directly, not on
  a Batch's own Id, so this remains fully queryable regardless.
- `Batch.LotId`, when present, is validated only at Create/Update time (existence + same Company + same
  Product) - it is not re-validated afterward if the referenced Lot is later Closed/Recalled (a Batch can
  legitimately outlive its parent Lot's own record-keeping status).
- `BatchNumber` is immutable after Create.
- Deleting a Batch is not supported this pass (only `Close`), consistent with "never hard delete business
  data" and with `StockItem`/`InventoryTransaction` rows needing to remain queryable regardless of the Batch
  record's own lifecycle.

## Dependencies

- Inventory Stock Ledger Foundation (`StockItem`, `InventoryTransaction`) - read-only dependency.
- Lot Management (`Lot`, `ILotRepository`) - read-only dependency for the optional `LotId` link.
- Inventory's own `InventoryReservation`/`ReservationAllocation` - read-only dependency for Batch
  Reservation.
- Product module (`IProductValidationService`).
- Audit (every command is `IAuditableCommand`).
- No Workflow, no Attachment integration this pass (identical scope boundary to Lot Management, for the
  identical reason - a straightforward master-data aggregate with a quality-control status lifecycle, not an
  approval-driven document).

## Permission Matrix

| Permission | Notes |
|---|---|
| `Inventory.Batch.Create` | Create a new Batch record |
| `Inventory.Batch.Read` | GetById/Search/Availability/History/Reservations |
| `Inventory.Batch.Update` | Correct Manufacturing Date/Expiration Date/Supplier Batch Number/Remark/LotId |
| `Inventory.Batch.ManageStatus` | Quarantine/Release/Recall/Expire/Close - mirrors `Inventory.Lot.ManageStatus`'s own reasoning |

## Required Data

Batch: Id, TenantId, CompanyId, ProductId, BatchNumber, LotId (nullable), ManufacturingDate, ExpirationDate,
SupplierBatchNumber, Status, Remark, CreatedAt/By, UpdatedAt/By, DeletedAt/By, RowVersion.

## API Candidates

- `POST /api/v1/inventory/batches`
- `GET /api/v1/inventory/batches`
- `GET /api/v1/inventory/batches/{id}`
- `PUT /api/v1/inventory/batches/{id}`
- `POST /api/v1/inventory/batches/{id}/quarantine`
- `POST /api/v1/inventory/batches/{id}/release`
- `POST /api/v1/inventory/batches/{id}/recall`
- `POST /api/v1/inventory/batches/{id}/expire`
- `POST /api/v1/inventory/batches/{id}/close`
- `GET /api/v1/inventory/batches/{id}/availability`
- `GET /api/v1/inventory/batches/{id}/history`
- `GET /api/v1/inventory/batches/{id}/reservations`

## Database Candidates

`inventory.batches` (no owned child table - a Batch has no line items).

## Acceptance Criteria

- Given a Product with an existing `StockItem` batch (from a real Goods Receipt), when a `Batch` record is
  registered afterward with the same `BatchNumber`, then `GetBatchAvailabilityQuery` returns that
  `StockItem`'s own OnHand/Reserved/Available quantities.
- Given a Batch created with a `LotId` referencing an existing Lot for the same Product, then `GetBatchById`
  returns that `LotId` unchanged.
- Given a Batch created with a `LotId` referencing a Lot for a *different* Product, then
  `BATCH_LOT_PRODUCT_MISMATCH` is thrown.
- Given a Batch with Inventory Transactions posted by Goods Receipt and Stock Transfer, when
  `GetBatchHistoryQuery` is called, then both transactions are returned, each showing its own `ReferenceType`.
- Given a Batch in Active status, when Quarantine is called, then Status becomes Quarantined; when Release is
  called, then Status returns to Active.
- Given a Batch belonging to another Company, when read/updated/status-changed by a caller in a different
  Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's first line of
  code).

## Edge Cases

- A `StockItem`/`InventoryTransaction` row exists for a `BatchNumber` with no registered `Batch`: an
  accepted, documented, non-blocking gap, identical to Lot Management's own.
- A Batch with no `LotId` at all: fully valid - "where applicable" means the link is optional, not mandatory.
- Two Products sharing the same `BatchNumber` text: not a conflict - uniqueness is scoped to
  `(CompanyId, ProductId, BatchNumber)`.

## Unit Test

- `BatchTests`: Create guards (BatchNumber required), all 5 status-transition guard clauses, UpdateDetails
  (including changing `LotId`).

## Integration Test

- `BatchRepositoryTests`: round-trip, uniqueness constraint.
- `BatchPermissionTests`: reflection-based policy assertions for all 4 permissions.
- `BatchPipelineEndToEndTests`: Create a Batch (with and without a `LotId` link), seed real `StockItem`/
  `InventoryTransaction` data via the existing `PostGoodsReceiptCommandHandler` and real
  `InventoryReservation` allocation via the existing reservation handler, then verify
  `GetBatchAvailabilityQuery`/`GetBatchHistoryQuery`/`GetBatchReservationsQuery` read them correctly; full
  status-transition lifecycle; cross-company isolation; `LotId` product-mismatch rejection.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Batches` folder, sibling to `Lots`/`StockTransfers`/`StockAdjustments`/`CycleCounts`/`Transactions`/
`Reservations`/`Stock`, inside the existing Inventory module - Domain/Application/Infrastructure/Api.

## Aggregate shape

| Batch (`CompanyOwnedAggregateRoot<Guid>`, `inventory` schema) | |
|---|---|
| ProductId | Guid |
| BatchNumber | string, required, unique per `(CompanyId, ProductId)` |
| LotId | Guid? - optional reference to an existing `Lot` (Business Rule 2) |
| ManufacturingDate | DateOnly? |
| ExpirationDate | DateOnly? |
| SupplierBatchNumber | string? |
| Status | `BatchStatus`: Active=0, Quarantined=1, Recalled=2, Expired=3, Closed=4 - identical shape to `LotStatus` |
| Remark | string? |

No owned child collection.

## Two different kinds of "reference to Lot/Batch" in this codebase - not to be confused

1. **Stock Ledger -> Lot/Batch** (`StockItem.LotNumber`/`BatchNumber`, `InventoryTransaction.LotNumber`/
   `BatchNumber`): natural-key only, no FK, established by Lot Management and unchanged here (Business Rule
   6). `IInventoryPostingService` remains completely unaware that `Lot`/`Batch` aggregates exist.
2. **Batch -> Lot** (`Batch.LotId`): a genuine FK between two Inventory-owned master-data aggregates,
   introduced by this feature. This is not a Stock-Ledger coupling and does not conflict with "Lot shall not
   duplicate Stock Ledger" (Lot Management's own rule) or this sprint's "Do not duplicate Stock Ledger
   information" - a Batch referencing its parent Lot by Id is master-data hierarchy, not stock-quantity
   duplication. Validated only at Create/Update time (existence + Company + Product match), consistent with
   every other cross-aggregate validation-at-create-time convention in this platform.

## CQRS shape

Commands: `CreateBatchCommand`, `UpdateBatchDetailsCommand`, `QuarantineBatchCommand`, `ReleaseBatchCommand`,
`RecallBatchCommand`, `ExpireBatchCommand`, `CloseBatchCommand`. Queries: `GetBatchByIdQuery`,
`SearchBatchesQuery`, `GetBatchAvailabilityQuery`, `GetBatchHistoryQuery`, `GetBatchReservationsQuery` -
identical shape to Lot Management's own, one-for-one.

## Module boundary confirmation

Product validation reuses `IProductValidationService` unchanged. `ILotRepository` is read directly (same
module) to validate an optional `LotId` - no new cross-module port. `IStockItemRepository`,
`IInventoryTransactionRepository`, and `InventoryReservation`'s own DbSet are read directly by the three
read queries, exactly as Lot Management's own read stores already do (the same `LotAvailabilityReadStore`/
`LotHistoryReadStore`/`LotReservationsReadStore` shape, filtered by `BatchNumber` instead of `LotNumber`). No
code changes are required in Goods Receipt/Purchase Return/Cycle Count/Stock Adjustment/Stock Transfer or in
Lot Management itself.

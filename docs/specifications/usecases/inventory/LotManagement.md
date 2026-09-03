# Lot Management

## Business Goal

Promote "Lot" from a plain string scattered across `StockItem`/`InventoryTransaction`/every posting
document's own lines into a first-class, Inventory-owned master-data aggregate - carrying the traceability
and quality-control information (Expiration Date, Manufacturing Date, Supplier Lot Number, Status) that a
Lot Number string alone cannot: PROGRESS.md's Phase 5 checklist item "Lot (as a first-class aggregate, not a
string)". This is a master-data/traceability layer *over* the existing Stock Ledger, not a replacement or
a duplicate of it - the Stock Ledger continues to own quantity (`StockItem.OnHandQuantity`/`ReservedQuantity`)
and movement history (`InventoryTransaction`) exactly as before; `Lot` owns only the lot's own identity and
quality-control lifecycle.

## Actors

- **Warehouse/Quality Staff** - registers a Lot's master data (at or after receipt), updates its details,
  changes its quality-control status (Quarantine/Release/Recall/Expire/Close).
- **Any authenticated user with `Inventory.Lot.Read`** - looks up a Lot's details, availability, movement
  history, and reservations (Lot Inquiry/Traceability).

## Preconditions

- The Inventory Stock Ledger Foundation, Inventory Posting Service, Cycle Count, Stock Adjustment, and Stock
  Transfer already exist (all five verified present before starting this sprint, per its own explicit
  prerequisite check) - every one of them already writes `LotNumber`-tagged `StockItem`/`InventoryTransaction`
  rows that this feature reads, but none of them requires any code change to support Lot Management.
- The Product referenced by a Lot must already exist (`IProductValidationService`).

## Input

- Product.
- Lot Number (required, unique per Company+Product).
- Manufacturing Date (optional).
- Expiration Date (optional).
- Supplier Lot Number (optional - the supplier's own lot identifier, distinct from this platform's own Lot
  Number).
- Remarks (optional).

## Business Rules

1. **Lot** is the aggregate root (`Domain/Lots/`) - `CompanyOwnedAggregateRoot<Guid>`, scoped to one Product.
   `(CompanyId, ProductId, LotNumber)` is unique.
2. **Lot Creation**: a Lot record is created explicitly, independently of any posting - a Warehouse/Quality
   user registers a Lot's master data whenever it is convenient (before or after a Goods Receipt first posts
   a `StockItem` row under the same `LotNumber`). Lot Creation never touches `StockItem` or
   `InventoryTransaction`, and no posting command in this platform ever requires a Lot record to exist first
   - **"Lot lifecycle is independent from Inventory Transactions"** holds structurally: a Lot can be created,
   quarantined, recalled, or closed with zero `InventoryTransaction` rows ever existing for it, and a
   `StockItem`/`InventoryTransaction` row can exist under a `LotNumber` with no corresponding `Lot` record at
   all (a legitimate, tolerated gap - see Constraints).
3. **Lot Expiration Date / Manufacturing Date / Supplier Lot Number**: captured at Create, correctable
   afterward via the distinct `UpdateLotDetailsCommand` (a Lot's master data is not fixed forever - a
   Warehouse user may need to enter the Expiration Date after the physical lot label is inspected, later
   than the Goods Receipt that first introduced the `LotNumber` to the ledger).
4. **Lot Status**: `LotStatus` - Active (default), Quarantined, Recalled, Expired, Closed. Never a boolean
   flag. Transitions:
   - `Quarantine`: Active -> Quarantined (a QC hold).
   - `Release`: Quarantined -> Active (QC hold lifted).
   - `Recall`: Active or Quarantined -> Recalled (a safety/quality recall).
   - `Expire`: Active or Quarantined -> Expired (manual - this pass does not add a background job that
     auto-expires a Lot when `ExpirationDate` passes; that is a future scheduling capability, out of scope
     here).
   - `Close`: Recalled or Expired -> Closed (terminal - a Lot's own record-keeping conclusion, distinct from
     `StockItem`/`InventoryTransaction`, which are never deleted or archived by this action).
   Status changes are **purely informational/traceability** this pass - they do not gate or block
   `IInventoryPostingService`'s own posting methods (no change was made to `PostReceiptAsync`/
   `PostIssueAsync`/`PostAdjustmentAsync` to check Lot status - see Architecture Notes for why this is the
   correct scope boundary, not an oversight).
5. **Lot Traceability / Lot Inquiry / Lot History**: `GetLotHistoryQuery` returns every
   `InventoryTransaction` row for the Lot's `(CompanyId, ProductId, LotNumber)`, ordered by
   `TransactionDate` - this already covers every integration named in this sprint (Goods Receipt, Purchase
   Return, Cycle Count, Stock Adjustment, Stock Transfer), because each of those features already posts
   through `IInventoryPostingService` with its own `ReferenceType` tag
   (`"Purchase.GoodsReceiptLine"`/`"Purchase.PurchaseReturnLine"`/`"Inventory.CycleCountTask"`/
   `"Inventory.StockAdjustmentLine"`/`"Inventory.StockTransferLine"`), already stored on
   `InventoryTransaction.ReferenceType` - no new integration code is required in any of those five features.
6. **Lot Availability**: `GetLotAvailabilityQuery` reads the matching `StockItem` row(s) for
   `(CompanyId, ProductId, LotNumber)` across every Warehouse (a Lot can have stock in more than one
   Warehouse, e.g. after a Stock Transfer) and returns OnHand/Reserved/Available per Warehouse plus a
   Company-wide total - a pure read projection, `StockItem` remains the sole source of truth for quantity.
7. **Lot Reservation**: `GetLotReservationsQuery` reads existing `ReservationAllocation` rows (owned by the
   pre-existing `InventoryReservation` aggregate) matching `(ProductId, LotNumber)` - a read-only view of
   which Sales Orders/other source documents currently hold a reservation against this Lot. This feature
   introduces no new reservation-writing capability; `InventoryReservation`'s own FIFO/FEFO allocation
   mechanism is completely unchanged.
8. **No duplication of Stock Ledger data**: `Lot` never stores `OnHandQuantity`, `ReservedQuantity`, or a
   copy of any `InventoryTransaction` - every quantity/movement fact is read live from `StockItem`/
   `InventoryTransaction` at query time, never cached or duplicated onto `Lot` itself.

## Constraints

- No foreign key exists from `StockItem`/`InventoryTransaction` to `Lot` - correlation is by the natural key
  `(CompanyId, ProductId, LotNumber)` only (see Architecture Notes for the full rationale). Consequently, a
  `StockItem`/`InventoryTransaction` row can reference a `LotNumber` with no corresponding `Lot` record
  (created before this feature existed, or simply never registered) - `GetLotAvailabilityQuery`/
  `GetLotHistoryQuery` are keyed on `(ProductId, LotNumber)` directly, not on a Lot's own Id, precisely so
  they still work in that case; registering a `Lot` record is informational enrichment, never a
  precondition for posting.
- `LotNumber` is immutable after Create (mirrors every other aggregate's own Code/Number field).
- Deleting a Lot is not supported this pass (only `Close`, a status transition, not a removal) - consistent
  with this platform's "never hard delete business data" rule, and because `StockItem`/`InventoryTransaction`
  rows referencing the same `LotNumber` must remain queryable regardless of the Lot record's own lifecycle.

## Dependencies

- Inventory Stock Ledger Foundation (`StockItem`, `IStockItemRepository.GetByLotAsync`/`GetAllLotsAsync`) -
  read-only dependency.
- Inventory's own `InventoryTransaction`/`IInventoryTransactionRepository` - read-only dependency for
  History/Traceability.
- Inventory's own `InventoryReservation`/`ReservationAllocation` - read-only dependency for Lot Reservation.
- Product module (`IProductValidationService`).
- Audit (every command is `IAuditableCommand`).
- No Workflow, no Attachment integration this pass (neither was named in this sprint's own "Implement" list,
  unlike Cycle Count/Stock Adjustment/Stock Transfer - Lot Management is a straightforward master-data
  aggregate with a quality-control status lifecycle, not an approval-driven document).

## Permission Matrix

| Permission | Notes |
|---|---|
| `Inventory.Lot.Create` | Create a new Lot record |
| `Inventory.Lot.Read` | GetById/Search/Availability/History/Reservations |
| `Inventory.Lot.Update` | Correct Manufacturing Date/Expiration Date/Supplier Lot Number/Remark |
| `Inventory.Lot.ManageStatus` | Quarantine/Release/Recall/Expire/Close - all five transitions share one permission, the same "one role manages this aggregate's whole quality lifecycle" reasoning already applied to RecordPhysicalCount/RequestRecount sharing `Inventory.CycleCount.Create` |

## Required Data

Lot: Id, TenantId, CompanyId, ProductId, LotNumber, ManufacturingDate, ExpirationDate, SupplierLotNumber,
Status, Remark, CreatedAt/By, UpdatedAt/By, DeletedAt/By, RowVersion.

## API Candidates

- `POST /api/v1/inventory/lots`
- `GET /api/v1/inventory/lots`
- `GET /api/v1/inventory/lots/{id}`
- `PUT /api/v1/inventory/lots/{id}`
- `POST /api/v1/inventory/lots/{id}/quarantine`
- `POST /api/v1/inventory/lots/{id}/release`
- `POST /api/v1/inventory/lots/{id}/recall`
- `POST /api/v1/inventory/lots/{id}/expire`
- `POST /api/v1/inventory/lots/{id}/close`
- `GET /api/v1/inventory/lots/{id}/availability`
- `GET /api/v1/inventory/lots/{id}/history`
- `GET /api/v1/inventory/lots/{id}/reservations`

## Database Candidates

`inventory.lots` (no owned child table - a Lot has no line items).

## Acceptance Criteria

- Given a Product with an existing `StockItem` lot (from a real Goods Receipt), when a `Lot` record is
  registered afterward with the same `LotNumber`, then `GetLotAvailabilityQuery` returns that `StockItem`'s
  own OnHand/Reserved/Available quantities.
- Given a Lot with Inventory Transactions posted by Goods Receipt, Cycle Count, and Stock Transfer (three
  different `ReferenceType`s), when `GetLotHistoryQuery` is called, then all three transactions are
  returned, each showing its own originating `ReferenceType`.
- Given a Lot in Active status, when Quarantine is called, then Status becomes Quarantined; when Release is
  called, then Status returns to Active.
- Given a Lot in Closed status, when any further status-transition command is called, then
  `LOT_INVALID_TRANSITION` is thrown.
- Given a Lot belonging to another Company, when read/updated/status-changed by a caller in a different
  Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's first line of
  code).

## Edge Cases

- A `StockItem`/`InventoryTransaction` row exists for a `LotNumber` with no registered `Lot`:
  `GetLotAvailabilityQuery`/`GetLotHistoryQuery` are not exposed for a non-existent Lot Id (they hang off
  `GetLotByIdQuery`'s own Id), so this gap is only reachable by *not* creating a Lot record for that
  `LotNumber` yet - an accepted, documented, non-blocking gap (Constraints).
- Two Products sharing the same `LotNumber` text: not a conflict - uniqueness is scoped to
  `(CompanyId, ProductId, LotNumber)`, matching how `StockItem` itself is scoped.

## Unit Test

- `LotTests`: Create guards (LotNumber required), all 5 status-transition guard clauses (valid/invalid
  source states), UpdateDetails.

## Integration Test

- `LotRepositoryTests`: round-trip, uniqueness constraint.
- `LotPermissionTests`: reflection-based policy assertions for all 4 permissions.
- `LotPipelineEndToEndTests`: Create a Lot, seed real `StockItem`/`InventoryTransaction` data via the
  existing `PostGoodsReceiptCommandHandler` and real `InventoryReservation` allocation via the existing
  reservation handler, then verify `GetLotAvailabilityQuery`/`GetLotHistoryQuery`/`GetLotReservationsQuery`
  read them correctly; full status-transition lifecycle; cross-company isolation.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Lots` folder, sibling to `StockTransfers`/`StockAdjustments`/`CycleCounts`/`Transactions`/
`Reservations`/`Stock`, inside the existing Inventory module - Domain/Application/Infrastructure/Api.

## Aggregate shape

| Lot (`CompanyOwnedAggregateRoot<Guid>`, `inventory` schema) | |
|---|---|
| ProductId | Guid |
| LotNumber | string, required, unique per `(CompanyId, ProductId)` |
| ManufacturingDate | DateOnly? |
| ExpirationDate | DateOnly? |
| SupplierLotNumber | string? |
| Status | `LotStatus`: Active=0, Quarantined=1, Recalled=2, Expired=3, Closed=4 |
| Remark | string? |

No owned child collection - a Lot has no lines (unlike every document-shaped feature this session has
built).

## "Lot shall not duplicate Stock Ledger" / "Stock Ledger references Lot" - the central design decision

`StockItem`/`InventoryTransaction` are **not** given a new `LotId` foreign key in this pass, and
`IInventoryPostingService`/`PostReceiptRequest`/`PostIssueRequest`/`PostAdjustmentRequest` are **not**
modified at all. Correlation between a `Lot` record and the Stock Ledger rows that share its `LotNumber` is
by the natural key `(CompanyId, ProductId, LotNumber)` only. This is a deliberate reading of both
Architecture Rules together, not a shortcut:

- **"Stock Ledger references Lot"** is satisfied because `StockItem.LotNumber`/`InventoryTransaction.LotNumber`
  already *are* the reference - the same string identity a `Lot` record is keyed by. A hard `LotId` Guid FK
  would be a second, redundant way to express the same reference, and would require either (a) making
  `IInventoryPostingService` responsible for finding-or-creating a `Lot` row on every post (coupling the
  Stock Ledger's write path to Lot Management's own lifecycle), or (b) leaving the FK nullable and
  best-effort (no stronger than the natural-key correlation already achieved). Given the next rule below,
  option (a) is explicitly the wrong direction.
- **"Lot lifecycle is independent from Inventory Transactions"** is the rule that rules out option (a) above:
  a Lot's own Create/Quarantine/Release/Recall/Expire/Close transitions must never be entangled with, block,
  or be triggered by `InventoryTransaction` posting. Keeping `IInventoryPostingService` completely unaware of
  `Lot` (as it already is, and remains, after this sprint) is what makes that independence real rather than
  aspirational.
- **"Lot shall not duplicate Stock Ledger"** is satisfied because `Lot` stores none of `StockItem`'s own
  quantity fields and none of `InventoryTransaction`'s own movement fields - every read query
  (`GetLotAvailabilityQuery`/`GetLotHistoryQuery`) computes its answer live from those two aggregates at
  query time.

This mirrors the same "read-only exception to strict aggregate isolation, same module, not a boundary
crossing" pattern already established for `CreateCycleCountPlanCommandHandler`'s own read of
`IStockItemRepository` - the difference here is that *every* Lot Management query is this kind of read, since
Lot Management has no posting responsibility of its own at all.

## CQRS shape

Commands: `CreateLotCommand`, `UpdateLotDetailsCommand`, `QuarantineLotCommand`, `ReleaseLotCommand`,
`RecallLotCommand`, `ExpireLotCommand`, `CloseLotCommand`. Queries: `GetLotByIdQuery`, `SearchLotsQuery`,
`GetLotAvailabilityQuery`, `GetLotHistoryQuery`, `GetLotReservationsQuery`.

## Module boundary confirmation

Product validation reuses the existing `IProductValidationService` unchanged. `IStockItemRepository`,
`IInventoryTransactionRepository`, and `InventoryReservation`'s own DbSet are all read directly (same
module, not a boundary crossing) by the three read queries - no new cross-module port is introduced, and
none of Goods Receipt/Purchase Return/Cycle Count/Stock Adjustment/Stock Transfer (in Purchase or Inventory)
requires any code change to be "integrated with" by this feature - the integration is entirely the reading
side, made possible because they already write into shared, already-existing ledger/reservation data.

# Inventory Module (Sales features 4–5 — Inventory Reservation, Shipment stock issuance; Phase 4.5 —
Inventory Stock Ledger Foundation)

Scaffolded as a genuine, separate module rather than embedded inside Sales, per
`docs/standards/module-boundary-standard.md` and `docs/knowledge/sales/sales-domain-knowledge.md`
("Sales never updates inventory... Sales publishes event, Inventory updates stock"). The user was
explicitly asked whether to (a) implement reservation mechanics inside Sales anyway, (b) skip the
feature, or (c) stand up a minimal Inventory module first — **option (c) was chosen**. Follows the
Sales module's own precedent of **multiple aggregates sharing one set of four projects**
(`ERP.Modules.Inventory.{Domain,Application,Infrastructure,Api}`), one shared `inventory` schema.

## What this module implements

Three aggregates, all `CompanyOwnedAggregateRoot<Guid>` (a third, `InventoryTransaction`, was added in
Phase 4.5 — see its own section below):

- **StockItem** (`Domain/Stock/`) — one on-hand stock record for a Product at a Warehouse, optionally
  scoped to a specific Lot/Batch (a distinct row per lot so FIFO/FEFO allocation can pick between them).
  This is the minimal stock ledger needed to make reservation real, not a full Goods Receipt/Transfer/
  Adjustment module. `AvailableQuantity` is **always computed** (`OnHandQuantity - ReservedQuantity`),
  never stored — `Reserve`/`ReleaseReservation` only ever mutate `ReservedQuantity`, `Receive`/
  `AdjustOnHand` only ever mutate `OnHandQuantity`, so "Reservation shall decrease Available Quantity.
  Reservation shall NOT decrease On-Hand Quantity" holds structurally, not by convention. **`Issue`**
  (added for Sales' Shipment feature) decreases `OnHandQuantity` and `ReservedQuantity` together, by the
  same amount — the one operation that permanently removes stock rather than just moving it between
  Available and Reserved.
- **InventoryReservation** (`Domain/Reservations/`) — one reservation request from another module's
  document (e.g. a Sales Order). Owns three child collections: `RequestLines` (what was asked for,
  correlated by `LineNumber`), `Allocations` (what was actually reserved, possibly split across
  multiple lots/warehouses per line — "Multiple Warehouse Reservation"), and `History` (immutable audit
  trail: Action/Operator/Warehouse/Lot/Serial/Quantity/Reason/Timestamp, exactly what this feature's
  Audit requirement calls for). `InventoryReservationStatus`: Requested → PartiallyReserved/Reserved →
  Released/Cancelled/Expired/**Fulfilled**. Each `ReservationAllocation` now also tracks
  `FulfilledQuantity` (how much of it a Shipment has actually issued from stock, distinct from
  `IsReleased` — "given back to available stock unshipped") via `FulfillAllocation`, and
  `CompleteFulfillment` releases whatever remains unfulfilled once a Shipment completes an order
  ("Shipment shall automatically release remaining reservation when shipment is completed").
- **`IStockAllocationStrategy`/`FifoFefoAllocationStrategy`** (`Domain/Reservations/Services/`) — a pure
  Domain Service (no I/O) that orders an already-loaded candidate lot list. FEFO is used whenever *any*
  candidate lot has an `ExpirationDate`; otherwise FIFO by `ReceivedDate`. There is no separate
  per-Product "is perishable" flag anywhere in this platform — the lot's own `ExpirationDate` presence
  is the signal, a deliberate simplification documented here rather than inventing a Product field.

## Application

- **`IReservationAllocationService`/`ReservationAllocationService`** — the shared allocation loop used
  by *both* the direct command and the event-driven handler below, so the two entry points cannot
  drift on what "allocate this reservation" means (mirrors Sales' `SalesOrderLineResolver` precedent).
  For each request line: loads candidate `StockItem` lots via `IStockItemRepository.GetAvailableAsync`,
  orders them via `IStockAllocationStrategy`, and greedily draws from each lot until the line is
  satisfied or candidates run out (Partial Reservation support).
- **Commands**: `ReserveInventoryCommand`, `ReleaseReservationCommand`, `CancelReservationCommand`,
  `RollbackAllocationCommand` (allocation-level rollback — e.g. correcting a bad lot pick without
  releasing the whole reservation).
- **Queries**: `GetReservationStatusQuery` (by id, or by `SourceModule`/`SourceEntityId`),
  `GetReservationDetailQuery`, `GetReservationHistoryQuery`, `SearchReservationsQuery`,
  `GetProductStockQuery`, `GetInventoryDashboardQuery`.
- **Event-driven integration**: `InventoryReservationRequestedHandler` /
  `InventoryReservationReleaseRequestedHandler` / **`InventoryStockIssueRequestedHandler`** consume the
  shared cross-module contracts (below); the first two use the exact same `IReservationAllocationService`
  as the direct `ReserveInventoryCommand` path, and the third issues stock from a reservation's own
  allocations (oldest allocation first) via `StockItem.Issue` + `InventoryReservation.FulfillAllocation`.
- **Cross-module validation ports**: `IProductValidationService`/`IWarehouseValidationService` — HTTP
  calls to Product's/Warehouse's own public REST APIs (never a direct repository/DbContext reference),
  same pattern as every other module's cross-module validation since Phase 1.

## Cross-module integration — how Sales requests a reservation

`ERP.BuildingBlocks.Application.Inventory.InventoryReservationRequested`/
`InventoryReservationReleaseRequested` — new shared contracts, living in `BuildingBlocks.Application`
(not Inventory's own Domain) so a publishing module never takes a compile-time dependency on Inventory,
the same pattern as `AuditEntryRequested`/`ApprovalOutcomeAnnounced`:

- **`SalesOrderApprovedReservationHandler`** (`Sales.Application/SalesOrders/EventHandlers/`) reacts to
  the existing `SalesOrderApproved` domain event (raised by `SalesOrder.Approve()`, dispatched
  automatically as `DomainEventNotification<SalesOrderApproved>` by `SalesUnitOfWork`), re-fetches the
  full order (for `TenantId`/`CompanyId`/`WarehouseId`/`Lines` — the domain event itself only carries
  `SalesOrderId`/`TotalAmount`), and publishes `InventoryReservationRequested`
  (`SourceModule="Sales.SalesOrder"`, `SourceEntityId=order.Id`) via `IPublisher`. This starts the
  "SalesOrderApproved → InventoryReserveRequested → InventoryReserved" choreography
  `sales-domain-knowledge.md` describes.
- **`SalesOrderCancelledReservationHandler`** reacts to `SalesOrderCancelled` and publishes
  `InventoryReservationReleaseRequested` — "Cancelled orders automatically release reservations".
- **Only Approved Sales Orders can reserve inventory** — enforced simply by *when* the event is
  published (on `SalesOrder.Approve()`, not earlier), not by a separate guard in Inventory.
- **"Modified orders trigger reservation recalculation" is not implemented.** No Sales capability
  exists to modify an Approved (and therefore already-reserved) Sales Order — `SalesOrder`'s domain
  model only allows editing (`AddLine`) while `Draft`. This requirement is genuinely N/A given Sales'
  current feature set, not a deferred gap; it becomes relevant once a "modify an Approved order"
  capability is built in Sales, at which point that feature should publish
  `InventoryReservationRequested` again (Inventory's handler already recalculates allocations from
  scratch per request, so no new Inventory-side work would be needed).
- **Rollback/reversibility**: `Release`/`Cancel`/`Expire` roll back every active allocation
  (document-level); `RollbackAllocation` rolls back a single allocation without releasing the whole
  reservation (allocation-level) — both restore the corresponding `StockItem.AvailableQuantity` via
  `StockItem.ReleaseReservation`.

### How a Shipment actually reduces stock

`ERP.BuildingBlocks.Application.Inventory.InventoryStockIssueRequested` — a second shared contract
(same file, same rationale) published by Sales' `ShipOrderCommandHandler` once a `Shipment` ships:

- **`InventoryStockIssueRequestedHandler`** finds the reservation by `SourceModule`/`SourceEntityId`
  (the same correlation `InventoryReservationRequestedHandler` established), then for each requested
  Product/Quantity, draws from that product's active (non-released, not-yet-fully-fulfilled)
  allocations in order, calling `StockItem.Issue` and `InventoryReservation.FulfillAllocation` for each
  one. If `ReleaseRemainingReservation` is set (computed by Sales — "this shipment covers everything
  still owed on the order"), every allocation with quantity left to fulfill is released back to
  available stock via `StockItem.ReleaseReservation`, then `InventoryReservation.CompleteFulfillment`
  marks the reservation `Fulfilled` — "Shipment shall automatically release remaining reservation when
  shipment is completed".
- Inventory itself has no notion of "is this the last shipment for this order" - that completeness
  check is entirely Sales' responsibility (summing shipped quantity across every Shipment for the
  order against what was actually ordered); Inventory only ever does what the `ReleaseRemainingReservation`
  flag tells it.

### How a Sales Return actually returns stock

`ERP.BuildingBlocks.Application.Inventory.InventoryStockReturnRequested` — a third shared contract
(same file, same rationale) published by Sales' `SalesReturnApprovedInventoryReturnHandler` once a
Sales Return is approved:

- **`InventoryStockReturnRequestedHandler`** (`Stock/EventHandlers/`) receives the returned goods as a
  new, distinctly-lotted `StockItem` (`StockItem.Receive`, lot number `RETURN-{SourceEntityId}`) —
  increasing On-Hand Quantity as genuinely new stock rather than restoring any prior reservation (the
  original shipment already permanently consumed that allocation via `StockItem.Issue`, so there is
  nothing to "give back" on that side of the ledger). The lot number doubles as an idempotency key:
  redelivering the same notification for the same return is a no-op rather than double-crediting stock.
- Unlike the Reservation/Shipment integrations, this one is one-directional and fire-and-forget — there
  is no reservation to correlate against, and Sales does not query anything back.

| Module | How | Port / Infrastructure class |
|---|---|---|
| Product | Exists/Active (candidate validation, if wired by a caller) | `IProductValidationService` / `HttpProductValidationService` |
| Warehouse | Exists/Active | `IWarehouseValidationService` / `HttpWarehouseValidationService` |
| Sales | Publishes `InventoryReservationRequested`/`InventoryReservationReleaseRequested` on Approve/Cancel, `InventoryStockIssueRequested` on Ship, and `InventoryStockReturnRequested` on Sales Return Approve | `SalesOrderApprovedReservationHandler`/`SalesOrderCancelledReservationHandler`/`ShipOrderCommandHandler`/`SalesReturnApprovedInventoryReturnHandler` (Sales.Application) |

## Inventory Transaction / Stock Ledger (Phase 4.5)

Full business analysis and architecture design live in
`docs/specifications/usecases/inventory/StockLedgerFoundation.md` (read that first for the complete rule
set). Built standalone, ahead of its primary consumer (Purchase's own future Goods Receipt feature),
following the exact "minimal Foundation ahead of its consumer" precedent Phase 3.5 (Attachment) set.

**`InventoryTransaction`** (`Domain/Transactions/`) — one immutable, append-only entry in the Inventory
Stock Ledger. The BA requirement listed "Inventory Stock Ledger," "Stock Movement," and "Inventory
Transaction" as three separate bullets; this feature deliberately consolidates them into **one** aggregate
rather than inventing three near-identical records with no behavioral difference — each row *is* one Stock
Movement, and the table collectively *is* the Stock Ledger. `ProductId`/`WarehouseId`/`TransactionType`
(`Receipt`/`Issue`/`Adjustment`)/`Direction` (`In`/`Out`, carries the sign so `Quantity` itself is always a
positive magnitude)/`LotNumber`/`BatchNumber`/`ExpirationDate`/`TransactionDate`/`ReferenceType`/
`ReferenceId`/`Remark`. Never mutated after `Create` — a correction is posted as a new, offsetting
transaction, mirroring Currency's own append-only `CurrencyExchangeRate` precedent.

**`IInventoryPostingService`/`InventoryPostingService`** (`Application/Transactions/Services/`) — the one
place a Receipt transaction and its corresponding `StockItem` balance change are created together, in one
`SaveChangesAsync` (relaxing "one aggregate, one transaction" only within this module, the same precedent
already accepted for Reservation's own `ReserveInventoryCommandHandler` above). `PostReceiptAsync` is
**idempotent by `(ReferenceType, ReferenceId, ProductId, WarehouseId)`** — posting the same reference twice
returns the original transaction's id unchanged, never double-crediting stock, the same idempotency
reasoning this module's own Sales Return integration already established via its `RETURN-{...}` lot number.
It reuses `StockItem.Receive` (new lot) / `StockItem.AdjustOnHand` (existing lot, found via the new
`IStockItemRepository.GetByLotAsync` — an exact-lot lookup regardless of availability, distinct from
`GetAvailableAsync` which excludes fully-reserved lots) **unchanged** — no new stock-mutation domain method
was added to `StockItem`. `PostIssueAsync`/`PostAdjustmentAsync` are **interface-only/placeholder this pass
per explicit instruction** — both throw a documented `NotSupportedException` rather than silently
succeeding or corrupting a balance; the existing reservation-fulfillment `StockItem.Issue` path (used by
Shipment) is a distinct, already-functional capability, unaffected by this placeholder.

**`PostGoodsReceiptCommand`/Handler** (`Application/Transactions/Commands/PostGoodsReceipt/`) — validates
Product/Warehouse (`Exists`/`IsActive`, reusing `IProductValidationService`/`IWarehouseValidationService`
unchanged) and requires a non-empty `ReferenceType`/`ReferenceId` — a Receipt must always be traceable to a
source document, the one requirement the pre-existing `ReceiveStockCommand` never had (that command remains
a separate, still-`Sales.Inventory.Override`-gated administrative escape hatch, not superseded by this
feature).

**Stock Balance Calculation** — `GetStockBalanceQuery`/`IStockBalanceReadStore.GetBalanceAsync`
(`Application/Transactions/Queries/GetStockBalance/`) sums `OnHandQuantity`/`ReservedQuantity` across
**every lot-scoped `StockItem` row** (via the new `IStockItemRepository.GetAllLotsAsync`) for one
Product/Warehouse — not one lot's own already-computed `AvailableQuantity` — a Product never received at a
Warehouse returns a zero balance, not an error. Additive to, not a replacement for, the existing per-lot
`GetProductStockQuery`. **Reservation integration required no new code** — Reserved Quantity continues to
be maintained entirely by the existing `InventoryReservation` aggregate; this query simply reads
`StockItem.ReservedQuantity` alongside On-Hand across lots, giving a future Purchase Goods Receipt caller
one Product/Warehouse-level view without needing to know Reservation exists as a separate aggregate.

## Permission

| Code (as used in `[Authorize(Policy = "...")]`) | Purpose |
|---|---|
| `Sales.Inventory.Read` | Search / GetById / GetStatus / GetStatusBySource / GetHistory / GetProductStock / GetDashboard |
| `Sales.Inventory.Reserve` | `POST /reservations` (direct reservation) |
| `Sales.Inventory.Release` | Release / Cancel a reservation |
| `Sales.Inventory.Override` | Allocation-level Rollback and the administrative `POST /stock/receive` bypass — an emergency escape hatch, not routine use |
| `Inventory.Transaction.Create` | `POST /transactions/receipts` (post a Goods Receipt) / `POST /transactions/issues` (post a Goods Issue, activated for Purchase Return - same permission, no new one) |
| `Inventory.Transaction.Read` | Search the ledger / `GET /stock/balance` |

`Sales.Inventory.*` is named after the *consuming* context exactly as that feature's own requirements
specified — Sales was the only consumer at the time. `Inventory.Transaction.*` (Phase 4.5) deliberately
does **not** repeat that exception: this Stock Ledger/posting capability is a foundation for multiple
future consumers (Purchase now, potentially others later), so it follows the platform's default
`<OwningModule>.<Aggregate>.<Action>` convention instead. As with every other module, no seeding/bootstrap
mechanism exists for the Permission catalog — registering these codes is a deployment-time `POST
/api/v1/core/permissions` action, not something this code change performs.

## API

`ReservationsController` (`/api/v1/inventory/reservations/*`), `StockController`
(`/api/v1/inventory/stock/*`, `/api/v1/inventory/dashboard`), and `InventoryTransactionsController`
(`/api/v1/inventory/transactions/*` — search the ledger, post a Goods Receipt, post a Goods Issue (activated
for Purchase Return); plus the nested `GET /api/v1/inventory/stock/balance`) — full REST surface, confirmed via
Swagger (10 routes registered) after wiring `AddInventoryModule` into `ERP.WebHost`'s `Program.cs`
alongside the other 14 modules.

## Frontend

`frontend/src/modules/inventory/reservations/` — combines Reservation List, Reservation Detail,
Reservation Status, Warehouse Allocation View, Lot/Batch Selection, and Reservation Timeline into two
pages rather than six: `ReservationListView` (search/filter by status) and `ReservationDetailView`
(status Tag + priority/expiry + Request Lines table + Allocations table — which already carries
Warehouse/Lot/Batch/Serial columns, so a separate "Allocation View" page would only duplicate this data
— + a PrimeVue `Timeline` for History + Release/Cancel/Rollback actions gated by
`auth.hasPermission(...)`). `ReservationDashboardView` covers Reserved/Available/On-Hand Stock, Expired
Reservations, Reservation Utilization, and Warehouse Reservation Statistics.

## Known deviations / deferred items

- **No real Goods Receipt/Transfer/Adjustment workflow.** `StockItem.Receive`/`ReceiveStockCommand` remain
  a minimal, `Sales.Inventory.Override`-gated entry point so reservation has real stock to allocate
  against — Phase 4.5 (above) closes this gap for Receipt specifically via `PostGoodsReceiptCommand`/
  `IInventoryPostingService`, but Purchase's own Goods Receipt document, a general Goods Issue posting
  path, and Stock Adjustment remain out of scope (the latter two interface-only/placeholder per explicit
  instruction).
- **No per-Product perishability flag.** FEFO triggers on lot `ExpirationDate` presence rather than a
  Product-level flag, since none exists in this platform.
- **No per-Product perishability flag.** FEFO triggers on lot `ExpirationDate` presence rather than a
  Product-level flag, since none exists in this platform.
- **"Modified orders trigger reservation recalculation" is N/A**, not deferred — see the Cross-module
  integration section above for why.
- **Reservation priority (`Priority`) is stored but not used to arbitrate between competing
  reservations** for the same scarce stock — allocation is first-come-first-served (whichever
  reservation's `ReserveInventoryCommand`/event handler runs first claims available quantity); a
  priority-aware allocation/pre-emption policy is a materially bigger feature and out of scope here.
- **No background sweep expires reservations past their `ExpiresAt`.** `InventoryReservation.Expire()`
  exists as a command but nothing schedules it — the same gap Workflow's own timeout/escalation
  processor and Sales' Quotation `ExpireIfPastDue` document (no scheduler exists anywhere in this
  platform yet).
- **Serial Number tracking is a plain string list**, not a separate Serial Number aggregate/module —
  none exists anywhere in this platform to reference.

## Self-review (Definition of Done)

### DDD Review

- `StockItem` and `InventoryReservation` are genuine Aggregate Roots with real invariants
  (`INSUFFICIENT_AVAILABLE_QUANTITY`, `RESERVATION_RELEASE_EXCEEDS_RESERVED`,
  `STOCK_ADJUSTMENT_BELOW_RESERVED`, `RESERVATION_NOT_ACTIVE`), not anemic data holders. Child entities
  (`ReservationRequestLine`, `ReservationAllocation`, `ReservationHistoryEntry`) have `internal`
  constructors/mutators, only ever called from within the owning aggregate — the same shape every prior
  aggregate in this platform uses.
- **"One Aggregate, One Transaction" is relaxed only within this one module**, matching
  `module-boundary-standard.md`'s own precedent (`SalesOrderApproval` + `SalesOrder` in Sales):
  `ReserveInventoryCommandHandler`/the event handlers load and mutate both `StockItem` and
  `InventoryReservation` instances, saving them together in one `SaveChangesAsync` call — this is not a
  cross-module transaction, both aggregates are owned by Inventory.
- `AvailableQuantity` being a computed property (never a stored, independently-mutable column) is the
  DDD mechanism that makes the "never decreases On-Hand" business rule impossible to violate by
  construction, not just by code review.

### CQRS Review

- Commands (`ReserveInventory`, `ReleaseReservation`, `CancelReservation`, `RollbackAllocation`,
  `ReceiveStock`) never return query-shaped data beyond an id; Queries
  (`GetReservationStatus`/`Detail`/`History`, `SearchReservations`, `GetProductStock`,
  `GetInventoryDashboard`) never mutate. Read stores (`IReservationSearchReadStore`,
  `IStockReadStore`, `IInventoryDashboardReadStore`) bypass the aggregates for list/aggregate
  projections, the same pattern as every Search/Dashboard query since Phase 2.
- The direct (`ReserveInventoryCommand`) and event-driven (`InventoryReservationRequestedHandler`)
  entry points share one `IReservationAllocationService` rather than duplicating the allocation loop,
  so a change to allocation logic cannot silently diverge between the two paths.

### Inventory Consistency Review

- **Overselling is structurally prevented**: `StockItem.Reserve()` throws
  `INSUFFICIENT_AVAILABLE_QUANTITY` the moment a requested quantity would exceed
  `OnHandQuantity - ReservedQuantity`; the check and the mutation happen inside the same aggregate
  method, so there is no window between "check available" and "commit the reservation" within a single
  save.
- **Optimistic concurrency** (`RowVersion`, `IsRowVersion()`) protects `StockItem` against two
  concurrent requests both reading the same "available" snapshot and both committing an overlapping
  reservation — the second writer's `SaveChangesAsync` throws `DbUpdateConcurrencyException` rather
  than silently overselling. Verified by
  `StockItemRepositoryTests.Reserve_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad`.
  **Known test-environment limitation**: SQL Server's `rowversion` column type auto-regenerates its
  value on every row change; SQLite (used for this module's integration tests, standing in for SQL
  Server per every prior phase's precedent) has no equivalent auto-generation, so that test manually
  simulates a concurrent writer's effect on the tracked entry rather than relying on real auto-generation
  — this proves EF's conflict *detection* works, not SQL Server's auto-generation (which cannot be
  exercised against SQLite). The same "empty byte[] vs SQL NULL" SQLite-only artifact also required the
  Rollback repository test to exercise its persistence via a single INSERT rather than an INSERT-then-
  UPDATE sequence — documented in that test's own comment.
- **Reversibility is exercised at both granularities**: `Release`/`Cancel`/`Expire` (whole reservation)
  and `RollbackAllocation` (single allocation) each correctly restore the corresponding
  `StockItem.AvailableQuantity` — covered by both domain unit tests and repository integration tests.

### Performance Review

- `GetAvailableAsync`/`GetAvailableQuantityAsync`/`GetOnHandQuantityAsync` are indexed on
  `(CompanyId, ProductId, WarehouseId)` (`IX_StockItem_Company_Product_Warehouse`) — the hot path for
  every allocation attempt.
- `ExpirationDate`/`ReceivedDate` are indexed (`IX_StockItem_ExpirationDate`,
  `IX_StockItem_ReceivedDate`) to support FIFO/FEFO ordering without a full table scan once lot counts
  grow.
- `(SourceModule, SourceEntityId)` is a **unique** index on `InventoryReservation`
  (`UX_InventoryReservation_Source`) — both the correctness guarantee (one reservation per requesting
  document) and the fast lookup path `GetBySourceAsync` (used by both the release-event handler and the
  "by-source" status query) relies on.
- No N+1 risk in the reservation detail/search paths: `RequestLines`/`Allocations`/`History` are all
  owned collections loaded in the same query as their parent (`OwnsMany`, not lazy-loaded separately).

### Security Review

- Every endpoint requires `[Authorize]` plus one of exactly the four policies this feature names
  (`Sales.Inventory.Read`/`Reserve`/`Release`/`Override`), verified by `ReservationPermissionTests`
  (reflection over `[Authorize(Policy = ...)]` attributes — a regression here fails a test, not just a
  code review). `Sales.Inventory.Override` is confirmed to gate exactly one `ReservationsController`
  action (`Rollback`).
- No new secrets; cross-module reads (Product/Warehouse validation) go through each module's own public
  HTTP API, the same trust boundary as every prior module's cross-module validation.

### Definition of Done Review

- **Database**: `StockItem`, `InventoryReservation`, `ReservationRequestLine`, `ReservationAllocation`,
  `ReservationHistoryEntry` tables in the `inventory` schema; indexes as listed above; soft delete via
  query filter, consistent with every other aggregate in this platform.
- **Testing**: 39 new automated tests (20 unit — `StockItem`, `InventoryReservation`,
  `FifoFefoAllocationStrategy` — + 19 integration — repository round-trips, the RowVersion-based
  concurrency test, and reflection-based permission tests). Solution-wide test count is now **322**,
  zero regressions, zero failures.
- **Migration**: `InitialCreate` (dedicated `inventory` schema).
- **Runtime verification**: `ERP.WebHost` boots cleanly with all 15 modules; `/health` returns Healthy;
  Swagger confirms all 10 `ReservationsController`/`StockController` routes are registered. One real
  startup bug was caught and fixed during this verification: `AddHttpClient<TClient,TImpl>` keys
  registrations by type name only (ignoring namespace), and Inventory's own
  `IProductValidationService`/`IWarehouseValidationService` collided with Sales' identically-named
  (different-namespace) ports — fixed by giving Inventory's HTTP clients explicit unique names.
  `frontend/` type-checks (`vue-tsc -b`) and builds (`vite build`) cleanly with the new Reservation
  List/Detail/Dashboard pages.
- No TODO/FIXME/stub left in source; every deferred item is listed above, not hidden.

### Addendum — Shipment stock issuance (Sales feature 5)

- **Database**: `ReservationAllocation` gained `FulfilledQuantity` (migration
  `AddStockIssueAndReservationFulfillment`).
- **Testing**: +8 tests this iteration (`StockItem.Issue` unit tests, `InventoryReservation.
  FulfillAllocation`/`CompleteFulfillment` unit tests) on top of this module's own 39 - see
  `src/Modules/Sales/README.md`'s Shipment self-review for the full solution-wide count (**361**).
- **Runtime verification**: re-confirmed `ERP.WebHost` boots cleanly and Swagger still serves every
  Inventory route unchanged - this addition only added Domain/Application code, no new endpoints.

### Addendum — Sales Return stock return (Sales feature 7)

- **Database**: no schema change - `InventoryStockReturnRequestedHandler` reuses `StockItem.Receive`
  as-is (a new row per return, distinguished only by its `RETURN-{...}` lot number).
- **Testing**: +2 tests this iteration (`InventoryStockReturnRequestedHandlerTests` covering the happy
  path and the lot-number idempotency guard) - see `src/Modules/Sales/README.md`'s Sales Return
  self-review for the full solution-wide count (**373**).
- **Runtime verification**: re-confirmed `ERP.WebHost` boots cleanly and Swagger still serves every
  Inventory route unchanged - this addition, like the Shipment one before it, only added Domain/
  Application code, no new endpoints.

### Addendum — Inventory Stock Ledger Foundation (Phase 4.5, 2026-07-16)

- **Architecture/DDD**: `InventoryTransaction` is a genuine, immutable Aggregate Root (no mutation methods
  beyond its `Create` factory - a ledger entry is a historical fact, not a mutable record). Consolidated
  the BA's three separate bullets ("Inventory Stock Ledger"/"Stock Movement"/"Inventory Transaction") into
  one aggregate rather than three near-duplicates - a deliberate anti-duplication decision, not an
  oversight. `IInventoryPostingService` orchestrates both `InventoryTransaction` and `StockItem` in one
  transaction, relaxing "one aggregate, one transaction" only within this module, the same precedent
  already accepted for Reservation. No new domain method was added to `StockItem` - `Receive`/
  `AdjustOnHand` were sufficient.
- **CQRS**: `PostGoodsReceiptCommand` never returns query-shaped data beyond an id; `GetStockBalanceQuery`/
  `SearchInventoryTransactionsQuery` never mutate. `IStockBalanceReadStore`/
  `IInventoryTransactionSearchReadStore` bypass the aggregates for their own projections, the same pattern
  as every other Search/Balance query in this platform.
- **Database**: new `InventoryTransaction` table in the existing `inventory` schema (migration
  `AddInventoryTransaction`); `Quantity` mapped `decimal(18,6)` per `database-standard.md` exactly (a
  deliberate non-match to `StockItem`'s own pre-existing `decimal(18,4)`, the same "follow the standard,
  not the sibling" decision RFQ's own `Quantity` column already documents). Indexes on `TenantId`/
  `CompanyId`/`ProductId`/`WarehouseId`/`TransactionType`/`(ReferenceType, ReferenceId, ProductId,
  WarehouseId)` (non-unique - idempotency is an Application-layer check, not a DB constraint). Soft-delete
  query filter applied for consistency, though this aggregate is never expected to be soft-deleted in
  practice (a ledger entry is never retired).
- **Security**: every `InventoryTransactionsController` endpoint requires an explicit
  `[Authorize(Policy = "Inventory.Transaction.*")]`, verified by `InventoryTransactionPermissionTests`. No
  load-by-id-by-caller-supplied-Guid path exists on this controller at all (Search/GetStockBalance are
  always scoped by the caller's own `CompanyId`; `PostGoodsReceipt` only ever creates new aggregates) - the
  cross-company IDOR class of bug RFQ's own review found structurally cannot occur here.
- **Testing**: 17 new tests (4 unit - `InventoryTransaction` factory guard clauses; 13 integration -
  repository round-trip/`GetByReferenceAsync`, a true end-to-end posting pipeline test proving new-lot-vs-
  existing-lot behavior and reference idempotency, Stock Balance aggregation across multiple lots including
  a zero-lot case, `PostIssueAsync`/`PostAdjustmentAsync` throwing `NotSupportedException`, and the
  permission-policy reflection tests) - solution total ~1000 → ~1020, zero regressions.
- Migration: `AddInventoryTransaction` generated (`InventoryTransaction` table under the `inventory`
  schema).
- No TODO/FIXME/stub left in source beyond the explicitly-instructed `PostIssueAsync`/`PostAdjustmentAsync`
  placeholders, which are documented, not hidden. **`PostIssueAsync` was subsequently activated - see the
  addendum below.**

### Addendum — `PostIssueAsync` activation for Purchase Return (2026-07-16)

Purchase Return's own explicit "Return shall create Inventory Issue transactions" requirement made
activating `PostIssueAsync` a direct, unavoidable prerequisite - not scope creep, the same reasoning that
justified pulling Phase 4.5 forward for Goods Receipt in the first place. Changes, all deliberate and
minimal:

- **`InventoryTransaction.CreateIssue(...)`** (Domain) - mirrors `CreateReceipt` exactly (`TransactionType =
  Issue`, `Direction = Out`, the same `Validate` helper reused unchanged, no new invariant).
- **`InventoryPostingService.PostIssueAsync`** (Application) rewritten from the `NotSupportedException`
  placeholder to a real implementation: idempotent by the same `(ReferenceType, ReferenceId, ProductId,
  WarehouseId)` key as `PostReceiptAsync` (the existing `IInventoryTransactionRepository
  .GetByReferenceAsync`, unchanged), finds the exact lot via the existing
  `IStockItemRepository.GetByLotAsync` (added for Receipt's own new-lot-vs-existing-lot decision, reused
  unchanged here), a new explicit `INSUFFICIENT_ON_HAND_FOR_ISSUE` guard for a clearer error than relying
  solely on the next step's own side effect, then `StockItem.AdjustOnHand(-quantity, actorId)` - **the exact
  same existing domain method** Receipt's own "existing lot" path already calls, just with a negative delta;
  no new `StockItem` domain method was introduced. `AdjustOnHand`'s own guard (`newOnHand < ReservedQuantity`)
  remains a second, structural safety net.
- **`PostIssueRequest`** (the port's own request record) gained a `LotNumber` field it did not have before -
  a caller must specify exactly which lot to decrease (the FIFO/FEFO selection algorithm allocation uses is
  irrelevant here, since the caller - Purchase Return - already knows precisely which lot to reverse).
- New **`PostGoodsIssueCommand`/Handler** (mirrors `PostGoodsReceiptCommand` exactly) and
  **`POST /api/v1/inventory/transactions/issues`** endpoint, reusing the existing
  `Inventory.Transaction.Create` permission (the same general "post a transaction" capability, not a new
  permission).
- **`PostAdjustmentAsync` (Stock Adjustment) remains completely untouched, still placeholder** - this
  addendum only activated Issue, per Purchase Return's own explicit scope.
- **Testing**: replaced the now-obsolete `PostIssueAsync_Should_ThrowNotSupported` test with 4 real behavior
  tests (decrease-on-hand + transaction creation, idempotency, insufficient-on-hand rejection, lot-not-found
  rejection) - net +3 integration tests - plus 2 new unit tests for `InventoryTransaction.CreateIssue`'s own
  guard clauses. 5 tests net-new/changed, solution total ~1055 → ~1096 (measured alongside Purchase Return's
  own new tests in the same pass - see `src/Modules/Purchase/README.md`'s own Purchase Return section for
  the full breakdown).
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors; no new endpoints beyond
  the one `/issues` route documented above.

### Addendum — Cycle Count (Phase 5, 2026-07-16)

Full business feature per `docs/specifications/usecases/inventory/CycleCount.md`. A `CycleCountPlan`
aggregate (`Domain/CycleCounts/`) owns a collection of `CycleCountTask` entities - one per (Product, Lot)
being counted, scoped to the Plan's single Warehouse. Unlike every prior Purchase-side feature, Cycle Count
lives *inside* Inventory itself, so it calls the module's own `IInventoryPostingService` directly (no HTTP
hop, no duplicate cross-module port).

- **Aggregate shape**: `CycleCountPlanStatus` (Draft/Submitted/Approved/Completed/Cancelled - Approved and
  Completed deliberately separate, mirroring `PurchaseReturnStatus`'s own Approved/Returned split) and
  `CycleCountTaskStatus` (Pending/Counted only - a Recount simply resets Counted back to Pending rather than
  inventing a third state).
- **System Quantity capture is read-only**: `CreateCycleCountPlanCommandHandler` resolves each Task's
  `SystemQuantity` by reading the matching `StockItem` via the existing `IStockItemRepository.GetByLotAsync`
  (the same exact-lot lookup `PostReceiptAsync` already uses) - the one handler in this feature that reads
  `StockItem` directly (same module, not a boundary crossing), and only ever reads it, never writes it.
- **"Cycle Count shall never modify stock directly"** is enforced structurally: the `CycleCountPlan`/
  `CycleCountTask` aggregates have no knowledge of `StockItem` at all. The only quantity-changing call
  anywhere in this feature is `IInventoryPostingService.PostAdjustmentAsync`, called from
  `CompleteCycleCountPlanCommandHandler` - and only once per Task with non-zero Variance (a Task whose count
  matched the book is skipped entirely, nothing is posted for it).
- **`PostAdjustmentAsync` activated** (from the `NotSupportedException` placeholder Phase 4.5 left in place) -
  the third and final posting method on `IInventoryPostingService`, following the exact same activation
  discipline as `PostReceiptAsync` (Phase 4.5) and `PostIssueAsync` (Purchase Return): `PostAdjustmentRequest`
  gained a `LotNumber` field; `InventoryTransaction.CreateAdjustment(...)` mirrors `CreateReceipt`/
  `CreateIssue` exactly except `Direction` is caller-supplied (a variance can be a surplus or a shortage);
  `Direction.In` reuses the existing new-lot-vs-existing-lot branch (`StockItem.Receive`/`AdjustOnHand`
  unchanged) and `Direction.Out` reuses `PostIssueAsync`'s own "must exist, must have sufficient OnHand"
  guard shape (`INSUFFICIENT_ON_HAND_FOR_ADJUSTMENT`). No new `StockItem` domain method was introduced. The
  general-purpose, ad-hoc "Stock Adjustment" feature named separately in `PROGRESS.md`'s Phase 5 checklist
  remains a distinct, future capability that will call this same now-real method, not reimplement it.
- **New `IWorkflowService`/`HttpWorkflowService`** (Inventory's own local copy, this module's first-ever
  Workflow integration) - registered with an explicit named `HttpClient` (`"Inventory.IWorkflowService"`),
  the same collision-avoidance fix Purchase's own `IInventoryPostingService` registration already documents,
  since Purchase/Sales each already register their own same-named `IWorkflowService`.
- **CQRS shape**: `CreateCycleCountPlanCommand`, `RecordPhysicalCountCommand`,
  `RequestCycleCountTaskRecountCommand`, `SubmitCycleCountPlanCommand`, `CompleteCycleCountPlanCommand`,
  `CancelCycleCountPlanCommand`; `GetCycleCountPlanByIdQuery`, `SearchCycleCountPlansQuery`,
  `GetCountSheetQuery` (Count Sheet is a read projection of the Plan's own Tasks, not a separate persisted
  aggregate).
- **Company isolation applied from this feature's first line of code** - `CycleCountPlanCompanyGuard`
  (fail-secure `EntityNotFoundException`, never `Forbidden`), the lesson carried forward from the Phase 4.1
  Purchase Security Hotfix, not deferred.
- **API**: `POST/GET /api/v1/inventory/cycle-count-plans`, `GET /{id}/count-sheet`,
  `POST /{id}/tasks/{taskId}/count`, `POST /{id}/tasks/{taskId}/recount`, `POST /{id}/submit`,
  `POST /{id}/complete`, `POST /{id}/cancel`. Permissions: `Inventory.CycleCount.Create/Read/Submit/
  Complete/Cancel` (RecordPhysicalCount/RequestRecount reuse `.Create`, the same "finishing the Draft
  document" reasoning `GoodsReceipt.RecordInspection` already applies).
- **Frontend**: `frontend/src/modules/inventory/cycle-counts/` (List/Create/Detail/CountSheet views),
  `AttachmentPanel` for `Inventory.CycleCountPlan`, Approve/Reject via the shared `workflowApi`.
- **Testing**: `CycleCountPlanTests` (15 unit tests - Create guards, RecordCount/RequestRecount variance and
  guard clauses, full lifecycle, Cancel-from-every-non-terminal-state); `CycleCountPlanRepositoryTests` (3),
  `CycleCountPlanPermissionTests` (reflection-based, all 5 policies + the blanket
  "every action has an explicit policy" check), `CycleCountPlanPipelineEndToEndTests` (8 - full pipeline
  proving a real `StockItem.OnHandQuantity` change, zero-variance skip, incomplete-Plan Submit guard, Recount,
  rejected-Workflow-outcome Cancel, Cancel-from-Draft, and two cross-company isolation regressions); plus 6
  new `PostAdjustmentAsync` behavior tests replacing the obsolete `PostAdjustmentAsync_Should_ThrowNotSupported`
  placeholder in `InventoryPostingPipelineEndToEndTests`, and 2 new `InventoryTransaction.CreateAdjustment`
  unit tests. Measured: Inventory Unit 36 → 53 (+17), Inventory Integration 42 → 63 (+21); full solution suite
  run afterward with 0 failures across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures; frontend `npm run type-check`
  (`vue-tsc -b`) 0 errors.

### Addendum — Stock Adjustment (Phase 5, 2026-07-16)

Full business feature per `docs/specifications/usecases/inventory/StockAdjustment.md`. A `StockAdjustment`
aggregate (`Domain/StockAdjustments/`) owns a collection of `StockAdjustmentLine` entities - the
general-purpose, ad-hoc counterpart to Cycle Count's own narrower "Adjustment Proposal": a standalone
document a user can raise at any time, for any Product/Warehouse/Lot, with its own Reason and an optional,
unvalidated Reference Document (e.g. a Cycle Count Plan Id, captured as plain metadata, never a foreign
key).

- **Zero changes to `IInventoryPostingService`**: unlike the Cycle Count sprint, this feature required no
  new posting-service work at all - `PostAdjustmentAsync`, `PostAdjustmentRequest`, and
  `InventoryTransaction.CreateAdjustment` (all activated for Cycle Count) are reused completely unchanged.
  `CompleteStockAdjustmentCommandHandler` is simply this method's second call site, translating this
  aggregate's own `StockAdjustmentDirection` (Positive/Negative) into `InventoryTransactionDirection`
  (In/Out) at the posting boundary - proving the method was built generally enough to serve an
  independently-designed second consumer without modification.
- **Aggregate shape**: `StockAdjustmentStatus` (Draft/Submitted/Approved/Completed/Cancelled - Approved and
  Completed deliberately separate, mirroring `CycleCountPlanStatus`/`PurchaseReturnStatus`). No per-line
  "counted" gate exists (unlike Cycle Count) - every line is already fully specified at Create time, so
  Submit is available directly from Draft.
- **"No direct modification of stock balances"** enforced structurally exactly like Cycle Count - the
  aggregate never touches `StockItem`; `CompleteStockAdjustmentCommandHandler` is the only place that calls
  `IInventoryPostingService.PostAdjustmentAsync`, once per line, using each line's own Id as the posting
  `ReferenceId`.
- **Reuses Inventory's own `IWorkflowService`/`HttpWorkflowService`** (built for Cycle Count) completely
  unchanged - no new Workflow registration needed.
- **CQRS**: `CreateStockAdjustmentCommand`, `SubmitStockAdjustmentCommand`, `CompleteStockAdjustmentCommand`,
  `CancelStockAdjustmentCommand`; `GetStockAdjustmentByIdQuery`, `SearchStockAdjustmentsQuery`.
- **Company isolation applied from this feature's first line of code** -
  `StockAdjustmentCompanyGuard`, the same fail-secure pattern as every prior feature.
- **API**: `POST/GET /api/v1/inventory/stock-adjustments`, `POST /{id}/submit`, `POST /{id}/complete`,
  `POST /{id}/cancel`. Permissions: `Inventory.StockAdjustment.Create/Read/Submit/Complete/Cancel`.
- **Frontend**: `frontend/src/modules/inventory/stock-adjustments/` (List/Create/Detail views),
  `AttachmentPanel` for `Inventory.StockAdjustment`, Approve/Reject via the shared `workflowApi`.
- **Migration**: `AddStockAdjustment` (Inventory module, `inventory` schema).
- **Testing**: 10 new unit tests (`StockAdjustmentTests` - Create guards, lifecycle transition guards,
  Cancel-from-every-non-terminal-state); `StockAdjustmentRepositoryTests` (3),
  `StockAdjustmentPermissionTests` (reflection-based, all 5 policies + the blanket check),
  `StockAdjustmentPipelineEndToEndTests` (5 - full pipeline proving both a Positive line creating a new lot
  and a Negative line decreasing a seeded lot via the real, unmodified `PostAdjustmentAsync`, Cancel,
  rejected-Workflow-outcome Cancel, and 2 cross-company isolation regressions). Measured: Inventory Unit
  53 → 66 (+13), Inventory Integration 63 → 78 (+15); full solution suite run afterward with 0 failures
  across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures; frontend
  `npm run type-check` (`vue-tsc -b`) 0 errors.

### Addendum — Stock Transfer (Phase 5, 2026-07-16)

Full business feature per `docs/specifications/usecases/inventory/StockTransfer.md`. A `StockTransfer`
aggregate (`Domain/StockTransfers/`) owns a collection of `StockTransferLine` entities - a request to move
one or more Product/Lot balances from one Warehouse to another. Unlike Cycle Count's "Adjustment Proposal"
or Stock Adjustment (each posting exactly one transaction per line), a Stock Transfer line always produces
**two**: a Goods Issue at the source Warehouse and a Goods Receipt at the destination Warehouse.

- **Zero changes to `IInventoryPostingService`**: `PostIssueAsync` (activated for Purchase Return) and
  `PostReceiptAsync` (Phase 4.5) are both reused completely unchanged - `CompleteStockTransferCommandHandler`
  calls both per line, proving each method generalizes across independently-designed consumers (three for
  `PostReceiptAsync`: Goods Receipt, Stock Transfer, and Cycle Count's new-lot branch; three for
  `PostIssueAsync`: Purchase Return, Cycle Count's negative-variance branch, and Stock Transfer) without any
  modification.
- **"Bin to Bin transfer (if bins are enabled)"**: this platform's Inventory Stock Ledger has no bin/location
  granularity - `StockItem` is Warehouse-scoped only. Each `StockTransferLine` still captures an optional,
  purely descriptive, unvalidated `SourceZoneCode`/`DestinationZoneCode` (the same "placeholder" treatment
  Lot/Batch already get) - documentation for the physical pick/put-away instruction, never enforced
  inventory granularity and never a foreign-key lookup against Warehouse's own `WarehouseZone`.
- **Aggregate shape**: `StockTransferStatus` (Draft/Submitted/Approved/Completed/Cancelled) mirrors
  `StockAdjustmentStatus`/`CycleCountPlanStatus` exactly. `Create` rejects a same-Warehouse transfer
  (`STOCK_TRANSFER_SAME_WAREHOUSE`) - a transfer that starts and ends at the same Warehouse is not a
  transfer.
- **"No direct StockItem modification. No direct Inventory table access."** enforced structurally - the
  aggregate never touches `StockItem`; `CompleteStockTransferCommandHandler` is the only place that calls
  `IInventoryPostingService`, once Issue + once Receipt per line, using each line's own Id as the posting
  `ReferenceId` for both calls (safe, since the two calls target different `WarehouseId`s and the idempotency
  key includes `WarehouseId`).
- **Reuses Inventory's own `IWorkflowService`/`HttpWorkflowService`** completely unchanged.
- **CQRS**: `CreateStockTransferCommand`, `SubmitStockTransferCommand`, `CompleteStockTransferCommand`,
  `CancelStockTransferCommand`; `GetStockTransferByIdQuery`, `SearchStockTransfersQuery`.
- **Company isolation applied from this feature's first line of code** - `StockTransferCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/stock-transfers`, `POST /{id}/submit`, `POST /{id}/complete`,
  `POST /{id}/cancel`. Permissions: `Inventory.StockTransfer.Create/Read/Submit/Complete/Cancel`.
- **Frontend**: `frontend/src/modules/inventory/stock-transfers/` (List/Create/Detail views),
  `AttachmentPanel` for `Inventory.StockTransfer`, Approve/Reject via the shared `workflowApi`.
- **Migration**: `AddStockTransfer` (Inventory module, `inventory` schema).
- **Testing**: 13 new unit tests (`StockTransferTests` - Create guards including the same-Warehouse
  rejection, lifecycle transition guards, Cancel-from-every-non-terminal-state); `StockTransferRepositoryTests`
  (3), `StockTransferPermissionTests` (reflection-based, all 5 policies + the blanket check),
  `StockTransferPipelineEndToEndTests` (5 - full pipeline proving both the source lot decreasing and the
  destination lot receiving via the real, unmodified posting service, Cancel, rejected-Workflow-outcome
  Cancel, 2 cross-company isolation regressions). Measured: Inventory Unit 66 → 79 (+13), Inventory
  Integration 78 → 93 (+15); full solution suite run afterward with 0 failures across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures; frontend
  `npm run type-check` (`vue-tsc -b`) 0 errors.

### Addendum — Lot Management (Phase 5, 2026-07-16)

Full business feature per `docs/specifications/usecases/inventory/LotManagement.md`. A new `Lot` aggregate
(`Domain/Lots/`) promotes "Lot" from a plain string scattered across `StockItem`/`InventoryTransaction`/
every posting document's own lines into a first-class, Inventory-owned master-data aggregate - PROGRESS.md's
Phase 5 checklist item "Lot (as a first-class aggregate, not a string)". Unlike Cycle Count/Stock Adjustment/
Stock Transfer, this feature has **no Workflow integration and no posting responsibility of its own** - it
was not in this sprint's own "Implement" list, and `Lot` never calls `IInventoryPostingService` at all.

- **The central architecture decision**: `StockItem`/`InventoryTransaction` are **not** given a new `LotId`
  foreign key, and `IInventoryPostingService`/`PostReceiptRequest`/`PostIssueRequest`/`PostAdjustmentRequest`
  are **not** modified at all - zero changes to any of the Stock Ledger's own types. Correlation between a
  `Lot` record and the Stock Ledger rows sharing its identity is by the natural key
  `(CompanyId, ProductId, LotNumber)` only. This is the deliberate reading of "Stock Ledger references Lot"
  (the `LotNumber` string already *is* the reference) together with "Lot lifecycle is independent from
  Inventory Transactions" (a hard FK would require `IInventoryPostingService` to find-or-create a `Lot` row
  on every post, entangling the two) - see the spec's own Architecture Notes for the full reasoning.
- **Lot Creation is independent of posting**: a Lot can be registered before or after a Goods Receipt first
  posts a `StockItem` row under the same `LotNumber` - neither order is required. A `StockItem`/
  `InventoryTransaction` row can reference a `LotNumber` with no corresponding `Lot` record at all (an
  accepted, documented gap) - registering a Lot is informational enrichment, never a posting precondition.
- **Lot Status** (`LotStatus`: Active/Quarantined/Recalled/Expired/Closed) is purely informational/
  traceability this pass - it does not gate `PostReceiptAsync`/`PostIssueAsync`/`PostAdjustmentAsync`, which
  remain completely unaware `Lot` exists.
- **Lot Traceability/Inquiry/History/Availability/Reservation are pure reads**: `GetLotAvailabilityQuery`
  reads `StockItem` across every Warehouse for the Lot's own `(ProductId, LotNumber)`;
  `GetLotHistoryQuery` reads every `InventoryTransaction` row for the same key (already covering Goods
  Receipt/Purchase Return/Cycle Count/Stock Adjustment/Stock Transfer, since each already tags its own
  `ReferenceType` - no code changed in any of those five features); `GetLotReservationsQuery` reads existing
  `ReservationAllocation` rows (owned by `InventoryReservation`, unchanged) matching the same key. `Lot`
  itself stores none of this - no duplication of Stock Ledger data.
- **CQRS**: `CreateLotCommand`, `UpdateLotDetailsCommand`, `QuarantineLotCommand`, `ReleaseLotCommand`,
  `RecallLotCommand`, `ExpireLotCommand`, `CloseLotCommand`; `GetLotByIdQuery`, `SearchLotsQuery`,
  `GetLotAvailabilityQuery`, `GetLotHistoryQuery`, `GetLotReservationsQuery`.
- **Company isolation applied from this feature's first line of code** - `LotCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/lots`, `PUT /{id}`, `POST /{id}/quarantine|release|recall|expire|close`,
  `GET /{id}/availability|history|reservations`. Permissions: `Inventory.Lot.Create/Read/Update/ManageStatus`
  (all 5 status transitions share `ManageStatus` - the same "one role manages this aggregate's whole quality
  lifecycle" reasoning already applied to Cycle Count's `RecordPhysicalCount`/`RequestRecount` sharing
  `.Create`).
- **Frontend**: `frontend/src/modules/inventory/lots/` (List/Create/Detail views - Detail shows master data,
  status actions, and the three read-only sections: Availability, History, Reservations).
- **Migration**: `AddLot` (Inventory module, `inventory` schema; unique index on
  `(CompanyId, ProductId, LotNumber)`).
- **Two real SQLite-provider bugs caught by the integration test suite and fixed before completion**:
  `LotHistoryReadStore`'s original `OrderBy(TransactionDate).ThenBy(CreatedAt)` failed under SQLite
  (`DateTimeOffset` cannot appear in an `ORDER BY` translated to SQLite SQL) - fixed by materializing the
  primary sort server-side, then applying the full sort (including `CreatedAt`) client-side.
  `LotReservationsReadStore`'s original `SelectMany` over the owned `Allocations` collection with a
  parent-property projection required the SQL `APPLY` operator, unsupported by SQLite - fixed by
  materializing matching `InventoryReservation` aggregates server-side (`Where` with `Allocations.Any(...)`)
  and flattening/projecting client-side. Both fixes are provider-agnostic (work identically against SQL
  Server).
- **Testing**: 20 new unit tests (`LotTests` - Create guards, all 5 status-transition guard clauses in both
  directions, UpdateDetails); `LotRepositoryTests` (4, including the `(CompanyId, ProductId, LotNumber)`
  uniqueness constraint), `LotPermissionTests` (reflection-based, all 4 permissions),
  `LotPipelineEndToEndTests` (8 - Availability/History/Reservations read real seeded `StockItem`/
  `InventoryTransaction`/`InventoryReservation` data correctly, full status lifecycle via both the
  Recall→Close and Expire→Close paths, 2 cross-company isolation regressions). Measured: Inventory Unit
  79 → 95 (+16), Inventory Integration 93 → 117 (+24); full solution suite run afterward with 0 failures
  across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures; frontend
  `npm run type-check` (`vue-tsc -b`) 0 errors.

### Addendum — Batch Management (Phase 5, 2026-07-16)

Full business feature per `docs/specifications/usecases/inventory/BatchManagement.md`. A new `Batch`
aggregate (`Domain/Batches/`) gives Batch the same first-class, Inventory-owned master-data treatment Lot
Management gave Lot - mirroring `Lot`'s own shape one-for-one (no owned child collection, no posting
responsibility, identical five-state `BatchStatus` lifecycle), plus one addition: an optional `LotId`
reference to the `Lot` this Batch belongs to ("Batch references Lot where applicable" - a genuine FK between
two Inventory-owned master-data aggregates, validated at Create/Update time, distinct from the Stock
Ledger's own natural-key-only correlation to Lot/Batch).

- **No `BatchId` foreign key on `StockItem`/`InventoryTransaction`** - "Inventory Transactions reference
  Batch by business key" is satisfied by the already-existing `BatchNumber` string field on both types,
  exactly mirroring Lot Management's own central architecture decision.
- **A real, additive fix to `IInventoryPostingService` this sprint's own test-writing discovered**: unlike
  `LotNumber` (which already flowed completely through `PostReceiptRequest`/`PostIssueRequest`/
  `PostAdjustmentRequest`/`CreateReceipt`/`CreateIssue`/`CreateAdjustment` when Lot Management was built),
  `BatchNumber` only ever flowed through `PostReceiptRequest`/`CreateReceipt` - `PostIssueRequest`,
  `PostAdjustmentRequest`, and `InventoryTransaction.CreateAdjustment` had no `BatchNumber` parameter at all,
  so every Issue and Adjustment transaction silently recorded `BatchNumber = null` regardless of which batch
  was actually affected. Since this sprint's own explicit Architecture Rule is "Inventory Transactions
  reference Batch by business key," leaving this gap unaddressed would have left that rule only partially
  true. Fixed with a small, additive, backward-compatible change (new optional trailing parameters,
  defaulting to `null` - no existing call site broke): `PostIssueRequest`/`PostAdjustmentRequest` gained a
  `BatchNumber` field; `InventoryTransaction.CreateAdjustment` gained a `batchNumber` parameter
  (`CreateIssue` already had one, just never received it); `InventoryPostingService.PostIssueAsync`/
  `PostAdjustmentAsync` now thread it through. The three Inventory-internal `Complete*CommandHandler`s that
  already had a `BatchNumber` on their own lines (`CompleteCycleCountPlanCommandHandler`,
  `CompleteStockAdjustmentCommandHandler`, `CompleteStockTransferCommandHandler`'s Issue call) now pass it.
  Purchase Return's own cross-module `PostPurchaseReturnLineRequest` (a Purchase-module type, out of this
  sprint's scope) still does not carry `BatchNumber` - an accepted, documented, forward-compatible gap for a
  future Purchase-side fix, not touched here.
- **Batch Creation, Manufacturing Date, Expiration Date, Supplier Batch Number, Batch Status** - identical
  independence-from-posting rules and quality-control lifecycle (Active/Quarantined/Recalled/Expired/Closed)
  as Lot Management.
- **Batch Traceability/Inquiry/Availability/History/Reservation are pure reads** - `GetBatchAvailabilityQuery`/
  `GetBatchHistoryQuery`/`GetBatchReservationsQuery` mirror `GetLotAvailabilityQuery`/`GetLotHistoryQuery`/
  `GetLotReservationsQuery` exactly (same read-store shape, same two SQLite-provider-agnostic query patterns
  carried forward from Lot Management: primary sort applied server-side with the full sort client-side, and
  matching aggregates materialized server-side before flattening owned collections client-side).
- **CQRS**: `CreateBatchCommand`, `UpdateBatchDetailsCommand`, `QuarantineBatchCommand`, `ReleaseBatchCommand`,
  `RecallBatchCommand`, `ExpireBatchCommand`, `CloseBatchCommand`; `GetBatchByIdQuery`, `SearchBatchesQuery`,
  `GetBatchAvailabilityQuery`, `GetBatchHistoryQuery`, `GetBatchReservationsQuery`.
- **Company isolation applied from this feature's first line of code** - `BatchCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/batches`, `PUT /{id}`, `POST /{id}/quarantine|release|recall|expire|close`,
  `GET /{id}/availability|history|reservations`. Permissions: `Inventory.Batch.Create/Read/Update/
  ManageStatus`.
- **Frontend**: `frontend/src/modules/inventory/batches/` (List/Create/Detail views - Detail links to the
  parent Lot when one is set).
- **Migration**: `AddBatch` (Inventory module, `inventory` schema; unique index on
  `(CompanyId, ProductId, BatchNumber)`).
- **Testing**: 22 new unit tests (`BatchTests` - Create guards, all 5 status-transition guard clauses,
  UpdateDetails including re-linking/unlinking `LotId`) + 2 new unit tests for
  `InventoryTransaction.CreateAdjustment`'s new `batchNumber` parameter; `BatchRepositoryTests` (4),
  `BatchPermissionTests` (reflection-based, all 4 permissions), `BatchPipelineEndToEndTests` (9 - Lot linking
  and product-mismatch rejection, Availability/History/Reservations read real seeded data correctly
  (including proving the `BatchNumber` propagation fix across a Receipt + a Cycle-Count-sourced Adjustment),
  full status lifecycle via both the Recall→Close and Expire→Close paths, 2 cross-company isolation
  regressions). Measured: Inventory Unit 95 → 113 (+18), Inventory Integration 117 → 143 (+26); full solution
  suite run afterward with 0 failures across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures; frontend
  `npm run type-check` (`vue-tsc -b`) 0 errors.

### Addendum — Serial Number Management (Phase 5, 2026-07-17)

Full business feature per `docs/specifications/usecases/inventory/SerialNumberManagement.md` - the third and
final planned promotion of a Stock Ledger identifier into a first-class, Inventory-owned master-data
aggregate (after Lot and Batch). A new `Serial` aggregate (`Domain/Serials/`) identifies one physical unit,
mirroring `Lot`/`Batch`'s own shape (no owned children, no posting responsibility, identical five-state
status lifecycle), plus two independent optional references - `LotId` and `BatchId` ("Serial references
Batch and/or Lot where applicable"), each validated at Create/Update against Company and Product,
independently of each other. Deliberately narrower than Lot/Batch - no Manufacturing/Expiration Date, no
Supplier identifier, since this sprint's own Business Requirements name none of those for Serial.

- **The one genuinely new piece of Stock Ledger surface this sprint required**: unlike `LotNumber`/
  `BatchNumber` (both already present on `StockItem`/`InventoryTransaction` since Phase 4.5, both already
  fully threaded through every posting method as of the Lot/Batch Management sprints), **no serial-level
  business key existed anywhere in the Stock Ledger before this sprint** - only
  `ReservationAllocation.SerialNumbers` (built for reservation tracking, unrelated to posting). Because a
  single transaction can cover many physical units at once, the natural shape is a collection, not a single
  string: `InventoryTransaction` gained a new, optional `SerialNumbers` (`IReadOnlyCollection<string>`,
  comma-joined column, reusing `ReservationAllocation.SerialNumbers`'s own already-established EF
  `ValueConverter`/`ValueComparer` pattern exactly). `PostReceiptRequest`/`PostIssueRequest`/
  `PostAdjustmentRequest`, `InventoryTransaction.CreateReceipt`/`CreateIssue`/`CreateAdjustment`, and (for
  genuine end-to-end usability through the real API surface) `PostGoodsReceiptCommand`/`PostGoodsIssueCommand`
  and their own API contracts, each gained a new optional trailing `SerialNumbers` parameter - every existing
  call site across Goods Receipt, Purchase Return, Cycle Count, Stock Adjustment, and Stock Transfer
  continues to compile and behave identically unchanged, since none of them currently populates serials.
- **Serial Availability is derived, not read from `StockItem`**: unlike Lot/Batch (which sum `StockItem`
  rows, since `StockItem` itself is Lot/Batch-scoped), there is no per-serial `StockItem` row -
  `GetSerialAvailabilityQuery` nets `In`-direction minus `Out`-direction `Quantity` across every
  `InventoryTransaction` whose own `SerialNumbers` contains this Serial (materialized Company+Product-scoped
  server-side, then filtered by exact collection membership client-side - never a SQL `LIKE`/substring
  match, which would risk `"SN-1"` incorrectly matching `"SN-10"`), cross-referenced against
  `ReservationAllocation.SerialNumbers` for reservation status.
- **Two different kinds of "reference to Lot/Batch"** - the Stock Ledger's own correlation
  (`InventoryTransaction.SerialNumbers`, business-key-only, no FK) versus `Serial.LotId`/`Serial.BatchId`
  (genuine FKs between Inventory-owned master-data aggregates) - the same distinction Batch Management
  already documented for its own `LotId`, now extended to a third aggregate with two such references
  instead of one.
- **CQRS**: `CreateSerialCommand`, `UpdateSerialDetailsCommand`, `QuarantineSerialCommand`,
  `ReleaseSerialCommand`, `RecallSerialCommand`, `ExpireSerialCommand`, `CloseSerialCommand`;
  `GetSerialByIdQuery`, `SearchSerialsQuery`, `GetSerialAvailabilityQuery`, `GetSerialHistoryQuery`,
  `GetSerialReservationsQuery`.
- **Company isolation applied from this feature's first line of code** - `SerialCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/serials`, `PUT /{id}`, `POST /{id}/quarantine|release|recall|expire|close`,
  `GET /{id}/availability|history|reservations`. Permissions: `Inventory.Serial.Create/Read/Update/
  ManageStatus`.
- **Frontend**: `frontend/src/modules/inventory/serials/` (List/Create/Detail views - Detail links to both
  the parent Lot and parent Batch when set).
- **Migration**: `AddSerialAndInventoryTransactionSerialNumbers` (Inventory module, `inventory` schema;
  unique index on `(CompanyId, ProductId, SerialNumber)`; adds the `SerialNumbers` column to the existing
  `InventoryTransaction` table).
- **Testing**: 21 new unit tests (`SerialTests` - Create guards, all 5 status-transition guard clauses,
  UpdateDetails including re-linking/unlinking both `LotId` and `BatchId` independently) + 4 new unit tests
  for `InventoryTransaction`'s new `SerialNumbers` parameter across `CreateReceipt`/`CreateIssue`/
  `CreateAdjustment`; `SerialRepositoryTests` (4), `SerialPermissionTests` (reflection-based, all 4
  permissions), `SerialPipelineEndToEndTests` (9 - Lot/Batch linking and product-mismatch rejection,
  Availability correctly flipping from On Hand to Not On Hand across a real Receipt then Issue, History
  spanning two different `ReferenceType`s, Reservations reading a real allocation, full status lifecycle via
  both the Recall→Close and Expire→Close paths, 2 cross-company isolation regressions). Measured: Inventory
  Unit 113 → 134 (+21), Inventory Integration 143 → 169 (+26); full solution suite run afterward with 0
  failures across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures; frontend
  `npm run type-check` (`vue-tsc -b`) 0 errors.

### Addendum — Inventory Costing (Phase 5, 2026-07-17)

Full business feature per `docs/specifications/usecases/inventory/InventoryCosting.md` - a structurally
different kind of addition from Lot/Batch/Serial: not another master-data identity promoted off the Stock
Ledger, but a monetary-valuation computation layer sitting on top of it. Three new aggregates in
`Domain/Costing/`:

| Aggregate | Shape | Purpose |
| --- | --- | --- |
| `CostingPolicy` | `CompanyOwnedAggregateRoot<Guid>`, keyed by `(CompanyId, ProductId, WarehouseId)` unique | Records which `CostingMethod` (`Fifo`/`Average`/`Standard`) applies, plus the `LastRecalculated*` snapshot from the last Cost Recalculation |
| `CostLayer` | `CompanyOwnedAggregateRoot<Guid>` | One FIFO layer (`Quantity`/`RemainingQuantity`/`UnitCost`/`ReceivedDate`) - only ever created or consumed by Cost Recalculation's own replay |
| `CostAdjustment` | `CompanyOwnedAggregateRoot<Guid>`, immutable/append-only | A manual monetary correction - no status lifecycle at all (no Close/Cancel), since an adjustment is a fact, not something with a quality-control state |

- **"Cost shall never be manually modified" resolved without contradicting "Standard Cost is
  manually-settable"**: `CostingPolicy`'s computed snapshot fields (`LastRecalculatedOnHandQuantity/
  AverageCost/TotalValue/At`) are write-once-per-recalculation, set exclusively by
  `ApplyRecalculationSnapshot`, called only by `RecalculateCostCommandHandler` - no other command mutates
  them. `StandardCost` is the one field a user may set directly (`UpdateStandardCostCommand`), because a
  Standard Cost is by definition a manually-chosen target, not a computed actual cost - the distinction that
  keeps both rules simultaneously true.
- **The one genuinely new piece of Stock Ledger surface this sprint required**: unlike `LotNumber`/
  `BatchNumber`/`SerialNumbers` (each a business-key/identity field), Costing needed a monetary field that
  never existed anywhere in the ledger before - `InventoryTransaction` gained a new, optional `UnitCost`
  (`decimal(18,6)`). Applied the by-now-three-times-proven additive pattern (`PostReceiptRequest`/
  `PostAdjustmentRequest`, `InventoryTransaction.CreateReceipt`/`CreateAdjustment`, `PostGoodsReceiptCommand`
  and its API contract, each gained a new optional trailing `UnitCost` parameter) - with one new nuance:
  `PostIssueRequest`/`CreateIssue` deliberately did **not** gain the parameter, since an Issue's cost is
  always *derived* by FIFO/Average consumption logic at Cost Recalculation time, never caller-supplied.
- **`CostRecalculationService`** (`Application/Costing/Services/`) is a pure function with no I/O of its
  own - it replays an already-loaded, ordered list of `InventoryTransaction` snapshots into either FIFO cost
  layers or a single moving-average `(Quantity, TotalValue)` pair. `RecalculateCostCommandHandler` owns all
  persistence: it deletes every existing `CostLayer` row for the Product/Warehouse
  (`ICostLayerRepository.RemoveAllForProductWarehouseAsync`), replays via the pure function, inserts the
  surviving layers, and writes the snapshot onto `CostingPolicy` - a full replace, never an incremental
  update, which is what makes recalculating twice against unchanged history provably idempotent (covered by
  dedicated unit and end-to-end tests). Standard Cost is never replayed - it has no `CostLayer` rows at all;
  its valuation is a live `on-hand quantity x StandardCost` multiplication computed at query time
  (`IStockItemRepository.GetOnHandQuantityAsync`).
- **Inventory Value History is a pure read-time replay projection**
  (`InventoryValueHistoryProjector`), not a persisted ledger of its own - mirrors Lot/Batch/Serial's own
  History queries, which never independently store what the Stock Ledger already implies.
- **CQRS**: `CreateCostingPolicyCommand`, `ChangeCostingMethodCommand`, `UpdateStandardCostCommand`,
  `RecalculateCostCommand`, `CreateCostAdjustmentCommand`; `GetCostingPolicyByIdQuery`,
  `GetCostingPolicyByProductWarehouseQuery`, `GetInventoryValuationQuery`, `GetCostLayersQuery`,
  `GetInventoryValueHistoryQuery`, `SearchCostAdjustmentsQuery`.
- **Company isolation applied from this feature's first line of code** - `CostingPolicyCompanyGuard`,
  `CostAdjustmentCompanyGuard`.
- **API**: single `CostingController` (not one controller per aggregate, since Cost Layer/Cost Adjustment
  are always addressed through a CostingPolicy's own Product/Warehouse, mirroring how Batch/Serial
  Reservations are sub-resources rather than their own top-level controller) -
  `POST/GET /api/v1/inventory/costing/policies`, `PUT /policies/{id}/method|standard-cost`,
  `POST /policies/{id}/recalculate`, `GET /valuation|layers|value-history|adjustments`,
  `POST /adjustments`. Permissions: `Inventory.Costing.Create/Read/Update/Recalculate/Adjust`.
- **Frontend**: `frontend/src/modules/inventory/costing/` (Lookup view by Product/Warehouse since there is
  no list-all-policies endpoint by design, Create view, Detail view showing Valuation/Cost Layers/Value
  History/Cost Adjustments with Recalculate/Update Standard Cost/Record Adjustment actions).
- **Migration**: `AddInventoryCosting` (Inventory module, `inventory` schema; adds the `UnitCost` column to
  the existing `InventoryTransaction` table; creates `CostingPolicy` with a unique index on
  `(CompanyId, ProductId, WarehouseId)`, `CostLayer`, and `CostAdjustment`).
- **Testing**: 35 new unit tests (`CostingPolicyTests` 11, `CostLayerTests` 6, `CostAdjustmentTests` 5,
  `CostRecalculationServiceTests` 9 covering FIFO multi-layer consumption/layer-dropping, moving-average
  cost, and - critically - idempotency when replayed twice against unchanged history, plus 4 new
  `InventoryTransaction.UnitCost` tests); `CostingRepositoryTests` (6), `CostingPermissionTests`
  (reflection-based, all 11 endpoints x their expected policy), `CostRecalculationEndToEndTests` (10 - full
  pipeline Receipt/Issue seeding through real `PostGoodsReceiptCommandHandler`/`PostGoodsIssueCommandHandler`,
  FIFO/Average recalculation against the real database, idempotency at the persistence level, Standard vs.
  Fifo valuation, Inventory Value History, Cost Adjustment create/search). One real bug caught and fixed
  during this pass: `CostLayer.Create` always initializes `RemainingQuantity = Quantity`, so
  `RecalculateCostCommandHandler` must explicitly `Consume` a newly-created layer down to its replay-derived
  remaining quantity for partially-consumed layers - missed by the pure-function unit tests (which only
  assert the in-memory `CostRecalculationResult`, not the persisted `CostLayer` row) and only caught by the
  end-to-end test that reloads from the database. Measured: Inventory Unit 134 → 169 (+35), Inventory
  Integration 169 → 197 (+28); full solution suite run afterward with 0 failures across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures; frontend
  `npm run type-check` (`vue-tsc -b`) 0 errors.

### Addendum — Inventory Finance Readiness (Phase 5.8, 2026-07-17)

Built per `docs/specifications/usecases/inventory/InventoryFinanceReadiness.md`, in response to the Chief
Architect's Inventory Module Acceptance Review, which flagged two Critical gaps: Inventory Costing had no
integration surface for a future Finance module to build Journal Entries from, and no aggregate carried a
currency. This sprint closes both **without building Finance itself** - no Journal Entry, GL Account, or
Finance DbContext reference exists anywhere in this change; Inventory remains fully independent, exactly per
this sprint's own Architecture Rules.

- **Finance integration hooks (events only)**: `InventoryTransactionPosted` (Stock Ledger Foundation) gained
  a nullable, additive `UnitCost` field. `CostingPolicyRecalculated` was replaced by **`InventoryValuePosted`**
  - now carrying `Method`/`OnHandQuantity`/`AverageCost`/`TotalValue`/`CurrencyId`/`RecalculatedAt`, not just
  an Id - raised by `CostingPolicy.ApplyRecalculationSnapshot`, never for Standard Cost (never replayed).
  `CostAdjustmentCreated` was replaced by **`InventoryCostAdjusted`** - now carrying `Amount`/`CurrencyId`/
  `Reason`/`AdjustedAt` in addition to the identifiers, raised by `CostAdjustment.Create`. No new publishing
  infrastructure was needed - all three flow through the same `InventoryUnitOfWork.SaveChangesAsync` →
  MediatR `DomainEventNotification<T>` dispatch every other Inventory domain event already uses; a future
  Finance module subscribes the same way any other handler would.
- **Currency support**: `Guid? CurrencyId` added to `CostingPolicy` (set once at Create, immutable
  afterward), `CostLayer` (populated from the owning `CostingPolicy.CurrencyId` at recalculation time - never
  independently settable), and `CostAdjustment` (caller-supplied, validated). All three additive/nullable,
  following the exact "optional trailing parameter, default null" pattern this module has used for every
  prior extension (`BatchNumber`, `SerialNumbers`, `UnitCost`) - chosen specifically so no existing call site
  needed to change.
- **`ICurrencyValidationService`** (`Application/Common/Ports/`) - a new Inventory-local port mirroring
  Purchase's/Sales' own identically-shaped port exactly (no shared library, per module-boundary-standard.md).
  `HttpCurrencyValidationService` (Infrastructure) validates against the Currency module's public REST API,
  registered with its own named `HttpClient` to avoid the same cross-module DI-key collision documented for
  `IProductValidationService`/`IWarehouseValidationService`/`IWorkflowService`.
  `CreateCostingPolicyCommand`/`CreateCostAdjustmentCommand` validate a supplied `CurrencyId` before
  proceeding, throwing `CURRENCY_NOT_FOUND` otherwise.
- **Inventory Valuation is now currency-aware**: `InventoryValuationDto`/`CostingPolicyDto`/`CostLayerDto`/
  `CostAdjustmentDto` each surface `CurrencyId` - every valuation answer states what currency it is
  denominated in, for both the live Standard-Cost path and the persisted Fifo/Average snapshot path.
- **Migration**: `AddInventoryFinanceReadiness` - purely additive nullable `CurrencyId` column on
  `CostingPolicy`/`CostLayer`/`CostAdjustment`; no existing column, index, or table altered - fully backward
  compatible (existing rows read `CurrencyId = NULL`).
- **Testing**: 10 new unit tests (`CostingPolicyTests` +3, `CostAdjustmentTests` +3, `CostLayerTests` +2,
  `InventoryTransactionTests` +2) covering `CurrencyId` presence/absence and full event-payload correctness.
  5 new integration tests (`CostRecalculationEndToEndTests` +4 - currency-not-found rejection for both
  commands, `CurrencyId` propagation from `CostingPolicy` onto recalculated `CostLayer` rows, `CostAdjustment`
  currency persistence; `CostingRepositoryTests` +1 - `CurrencyId` EF round-trip for all three aggregates).
  Two pre-existing unit test assertions were updated (not broken) for the renamed events. Measured: Inventory
  Unit 169 → 179 (+10), Inventory Integration 197 → 202 (+5); full solution suite re-run afterward with 0
  failures across every module.
- **Runtime verification**: full solution build (`dotnet build ERP.slnx`) 0 errors, only pre-existing
  unrelated NuGet-advisory warnings; `dotnet test` (whole solution) 0 failures.

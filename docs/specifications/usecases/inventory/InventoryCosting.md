# Inventory Costing

## Business Goal

Give the Inventory Stock Ledger a monetary dimension - every quantity movement `InventoryTransaction` already
records has, in reality, a cost, and this feature computes and reports that cost without ever storing an
independently-maintained, driftable "current value" that could disagree with what the ledger itself implies.
Three costing methods are supported (FIFO, Average, Standard), and every computed value must be
**reproducible**: recalculating from the same `InventoryTransaction` history must always yield the same
result, because `InventoryTransaction` is the source of truth, never Costing's own state.

## Actors

- **Finance/Inventory Controller** - configures which costing method applies to a Product/Warehouse, sets
  Standard Cost when that method is chosen, triggers Cost Recalculation, records a Cost Adjustment when a
  real-world valuation correction is needed (e.g. a landed-cost allocation).
- **Any authenticated user with `Inventory.Costing.Read`** - looks up current valuation, cost layers, value
  history, and adjustment history (Cost Inquiry).

## Preconditions

- The Inventory Stock Ledger Foundation, Inventory Posting Service, Lot Management, Batch Management, and
  Serial Number Management already exist (all five verified present before starting this sprint, per its own
  explicit prerequisite check).
- A `CostingPolicy` must be registered for a Product/Warehouse before Cost Recalculation or Inquiry is
  meaningful for it (an unregistered Product/Warehouse simply has no costing data - not an error, just
  nothing to report).

## Input

- Product, Warehouse.
- Costing Method: FIFO, Average, or Standard.
- Standard Cost (only meaningful when Method = Standard).
- Cost Adjustment: Amount, Reason, Adjustment Date, optional Reference Document.
- Optionally, at Goods Receipt / Stock Adjustment (Direction.In) posting time: Unit Cost for the movement
  (see Business Rule 2 - this is the one piece of new Stock Ledger surface this sprint requires).

## Business Rules

1. **CostingPolicy** is the aggregate root (`Domain/Costing/`) that records which method applies to a
   `(CompanyId, ProductId, WarehouseId)` combination, plus the last-computed snapshot from Cost
   Recalculation (`LastRecalculatedOnHandQuantity`, `LastRecalculatedAverageCost`,
   `LastRecalculatedTotalValue`, `LastRecalculatedAt`). **The snapshot fields are write-once-per-
   recalculation, never independently editable** - they are set exclusively by `RecalculateCostCommand`'s
   own deterministic replay, satisfying "Cost shall never be manually modified" for every method's actual
   computed value. `StandardCost` is the one field a user may set directly (`UpdateStandardCostCommand`,
   only valid when `Method = Standard`) - this is not a contradiction: a Standard Cost is by definition a
   manually-chosen target cost, not a computed actual cost, which is exactly what distinguishes it from
   FIFO/Average.
2. **The one genuinely new piece of Stock Ledger surface this sprint requires**: costing needs to know the
   monetary cost of each unit that entered the ledger, and no such field existed on `InventoryTransaction`
   before this sprint. `InventoryTransaction` gains a new, optional `UnitCost` (`decimal?`).
   `PostReceiptRequest` and `PostAdjustmentRequest` (only meaningful for `Direction.In` - a positive
   adjustment that discovers previously-unknown stock is, cost-wise, exactly like a Receipt) each gain a new,
   optional, trailing `UnitCost` parameter - every existing call site across Goods Receipt, Purchase Return,
   Cycle Count, Stock Adjustment, and Stock Transfer continues to compile and behave identically unchanged,
   mirroring the identical additive discipline the Batch Management (`BatchNumber`) and Serial Number
   Management (`SerialNumbers`) sprints already established. `PostIssueRequest` is **not** extended - an
   Issue's cost is never caller-supplied, it is always derived by FIFO/Average consumption logic at
   recalculation time (Business Rule 4/5). `PostGoodsReceiptCommand` (and its own API contract) also gains
   the optional field, for genuine end-to-end usability through the real API surface, exactly as
   `PostGoodsIssueCommand` already did for `BatchNumber`/`SerialNumbers`.
3. **Cost Layer** (FIFO only): `CostLayer` is its own aggregate root - one layer per `Direction.In`
   transaction (Receipt, or Adjustment with `Direction.In`) carrying a `UnitCost`, with `Quantity` (original)
   and `RemainingQuantity` (decremented as later `Direction.Out` transactions consume it, oldest layer
   first). **Only `RecalculateCostCommand` ever creates or consumes a `CostLayer`** - no other command
   touches it, and existing layers for a Product/Warehouse are entirely replaced (deleted and rebuilt) on
   every recalculation, which is what makes the result reproducible rather than incrementally-drifting.
4. **FIFO Cost**: `RecalculateCostCommand`, for a `CostingPolicy` with `Method = Fifo`, replays every
   `InventoryTransaction` for the Product/Warehouse in `TransactionDate` order: each `Direction.In`
   transaction creates a new `CostLayer` (`UnitCost` from the transaction, defaulting to `0` if the caller
   never supplied one - an accepted, documented limitation, not a computation error); each `Direction.Out`
   transaction consumes `RemainingQuantity` from the oldest remaining layers first, computing that
   transaction's own cost-of-goods-out as the sum of (quantity taken from a layer × that layer's `UnitCost`)
   across however many layers it had to draw from. Current Inventory Valuation for FIFO is the sum of every
   remaining layer's `RemainingQuantity × UnitCost`.
5. **Average Cost**: `RecalculateCostCommand`, for a `CostingPolicy` with `Method = Average`, replays the
   same transaction history maintaining a single running `(Quantity, TotalValue)` pair (a moving average) -
   each `Direction.In` transaction adds `Quantity × UnitCost` to `TotalValue` and `Quantity` to the running
   quantity (recomputing the average); each `Direction.Out` transaction removes `Quantity × CurrentAverageCost`
   from `TotalValue` and `Quantity` from the running quantity. No `CostLayer` rows are created for this
   method - the final running `(Quantity, TotalValue)` pair is written directly onto `CostingPolicy`'s own
   snapshot fields (Business Rule 1).
6. **Standard Cost**: no replay is needed - Inventory Valuation is simply the Product/Warehouse's current
   on-hand quantity (read live from `StockItem`, via the existing `IStockItemRepository
   .GetOnHandQuantityAsync`) multiplied by `CostingPolicy.StandardCost`. Recalculation for this method only
   refreshes the snapshot's `LastRecalculatedOnHandQuantity`/`LastRecalculatedTotalValue`/
   `LastRecalculatedAt` for Cost Inquiry convenience - `StandardCost` itself is never touched by
   recalculation (Business Rule 1).
7. **Cost Recalculation** (`RecalculateCostCommand`) is the **only** write path for any computed cost value,
   for any method - explicit, on-demand, idempotent, and a pure function of `(InventoryTransaction` history,
   `CostAdjustment` history, `CostingPolicy.Method`/`StandardCost)` - running it twice in a row with no new
   transactions in between produces byte-for-byte identical results (Architecture Rule: "Cost calculation
   must be reproducible").
8. **Cost Adjustment**: `CostAdjustment` is its own aggregate root - an immutable, append-only record
   (mirrors `InventoryTransaction`'s own "never mutated after Create" invariant) capturing a monetary
   valuation correction (`Amount`, positive or negative; `Reason`, required; `AdjustmentDate`; optional
   `ReferenceDocumentType`/`ReferenceDocumentId`) that is **never** applied by editing `CostingPolicy`'s own
   snapshot fields directly - `GetInventoryValuationQuery` (Business Rule 9) always adds the sum of every
   `CostAdjustment.Amount` for that Product/Warehouse on top of the last-recalculated base value at query
   time. This is how "Cost Adjustment" satisfies "Cost shall never be manually modified": the correction is
   its own new, auditable record, never a mutation of an existing computed value.
9. **Inventory Valuation / Cost Inquiry**: `GetInventoryValuationQuery` returns
   `(base value from CostingPolicy's last recalculation, computed per Business Rules 4-6) + (sum of all
   CostAdjustment.Amount for that Product/Warehouse)` as the current total value. `GetCostLayersQuery`
   exposes the current FIFO layers (empty for Average/Standard). `SearchCostAdjustmentsQuery` exposes the
   adjustment history.
10. **Inventory Value History**: `GetInventoryValueHistoryQuery` is a **read-time replay projection, not a
    new persisted ledger** - it walks the same `InventoryTransaction` history `RecalculateCostCommand` would,
    returning the running valuation *as of* each transaction (a chronological timeline), so "Inventory
    Transaction is the source of truth" holds for history the same way it holds for the current snapshot -
    nothing about value history is ever independently stored.

## Constraints

- `RecalculateCostCommand` fully replaces any existing `CostLayer` rows for the Product/Warehouse (FIFO) or
  overwrites the snapshot fields (Average/Standard) - it is not incremental, by design, so reproducibility
  never depends on "what order recalculations happened to run in."
- A `Direction.In` transaction with no supplied `UnitCost` contributes cost `0` to a new layer/the running
  average - an accepted, documented gap (mirrors Lot/Batch/Serial's own "not every existing row has full
  data" acceptance), not a blocking validation error, since retroactively requiring cost on every historical
  transaction would break existing Goods Receipt/Purchase Return/Cycle Count/Stock Adjustment/Stock Transfer
  callers that do not yet supply it.
- `CostAdjustment` is never deleted or edited (`Close`/`Cancel` do not exist for this aggregate - it is
  simpler than Lot/Batch/Serial's own status lifecycle, since an adjustment is a fact, not something with a
  quality-control state).
- No Workflow, no Attachment integration this pass (same scope boundary already established for Lot/Batch/
  Serial Number Management).

## Dependencies

- Inventory Stock Ledger Foundation (`InventoryTransaction`, extended per Business Rule 2) - read-only
  dependency for recalculation, plus the one additive posting-side extension.
- `IStockItemRepository.GetOnHandQuantityAsync` - read-only dependency for Standard Cost valuation.
- Product module (`IProductValidationService`) / Warehouse module (`IWarehouseValidationService`).
- Audit (every command is `IAuditableCommand`).

## Permission Matrix

| Permission | Notes |
|---|---|
| `Inventory.Costing.Create` | Register a new `CostingPolicy` for a Product/Warehouse |
| `Inventory.Costing.Read` | Valuation/Cost Layers/Value History/Adjustment Inquiry |
| `Inventory.Costing.Update` | Change Method, Update Standard Cost |
| `Inventory.Costing.Recalculate` | Trigger Cost Recalculation |
| `Inventory.Costing.Adjust` | Record a Cost Adjustment |

## Required Data

CostingPolicy: Id, TenantId, CompanyId, ProductId, WarehouseId, Method, StandardCost (nullable),
LastRecalculatedOnHandQuantity, LastRecalculatedAverageCost, LastRecalculatedTotalValue,
LastRecalculatedAt (nullable), CreatedAt/By, UpdatedAt/By, DeletedAt/By, RowVersion.

CostLayer: Id, TenantId, CompanyId, ProductId, WarehouseId, LotNumber (nullable), Quantity, RemainingQuantity,
UnitCost, ReceivedDate, ReferenceType, ReferenceId, CreatedAt/By, RowVersion.

CostAdjustment: Id, TenantId, CompanyId, ProductId, WarehouseId, Amount, Reason, AdjustmentDate,
ReferenceDocumentType (nullable), ReferenceDocumentId (nullable), CreatedAt/By, RowVersion.

`InventoryTransaction` gains: UnitCost (nullable decimal).

## API Candidates

- `POST /api/v1/inventory/costing-policies`
- `GET /api/v1/inventory/costing-policies/{id}`
- `GET /api/v1/inventory/costing-policies/by-product-warehouse?productId=&warehouseId=`
- `PUT /api/v1/inventory/costing-policies/{id}/method`
- `PUT /api/v1/inventory/costing-policies/{id}/standard-cost`
- `POST /api/v1/inventory/costing-policies/{id}/recalculate`
- `GET /api/v1/inventory/costing-policies/{id}/valuation`
- `GET /api/v1/inventory/costing-policies/{id}/cost-layers`
- `GET /api/v1/inventory/costing-policies/{id}/value-history`
- `POST /api/v1/inventory/cost-adjustments`
- `GET /api/v1/inventory/cost-adjustments`

## Database Candidates

`inventory.costing_policies`, `inventory.cost_layers`, `inventory.cost_adjustments` (all Inventory-owned, no
cross-module FK). `inventory.InventoryTransaction` gains a `UnitCost` column.

## Acceptance Criteria

- Given two Receipts at UnitCost 10 (qty 5) and UnitCost 12 (qty 5), FIFO method, when 7 units are then
  issued and Recalculate is run, then Valuation reflects 3 remaining units from the second layer at cost 12
  (= 36), the first layer fully consumed.
- Given the same transaction history, Average method, when Recalculate is run, then Valuation = 3 units ×
  ((5×10 + 5×12)/10 = 11) = 33.
- Given a Product/Warehouse with Standard Cost 15 and on-hand quantity 20, Standard method, then Valuation =
  300.
- Given any method, when Recalculate is run twice in a row with no new transactions, then both runs produce
  identical `CostLayer` rows (or identical snapshot fields) - proving reproducibility.
- Given a Cost Adjustment of +50 recorded after recalculation, then `GetInventoryValuationQuery` reports the
  recalculated base value plus 50, without any change to `CostingPolicy`'s own snapshot fields.
- Given a `CostingPolicy` belonging to another Company, when read/updated/recalculated by a caller in a
  different Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's
  first line of code).

## Edge Cases

- Recalculating for a Product/Warehouse with zero transactions: valuation `0`, no layers, no error.
- An Issue quantity exceeding total remaining layer quantity (a data-integrity situation that should not
  arise if `IInventoryPostingService`'s own guards are respected, but recalculation replays independently):
  the shortfall is treated as consuming from a synthetic zero-cost layer rather than throwing, so
  recalculation never fails outright on inconsistent historical data - documented as a defensive, non-fatal
  fallback, not a silent correctness claim.
- Switching `CostingPolicy.Method` does not retroactively recompute anything by itself - a `Recalculate` call
  is required afterward (explicit, not implicit, mirroring this platform's "one explicit action per effect"
  convention).

## Unit Test

- `CostingPolicyTests`: Create guards, `ChangeMethod`, `UpdateStandardCost` guard (only when Method =
  Standard), snapshot-update method used internally by recalculation.
- `CostLayerTests`: Create guards, `Consume` guard clauses (cannot over-consume).
- `CostAdjustmentTests`: Create guards (Reason required).
- `InventoryTransactionTests`: `CreateReceipt`/`CreateAdjustment` accept and store an optional `UnitCost`
  unchanged when omitted.

## Integration Test

- `CostingPolicyRepositoryTests`, `CostLayerRepositoryTests`, `CostAdjustmentRepositoryTests`: round-trips.
- `CostingPermissionTests`: reflection-based policy assertions for all 5 permissions.
- `CostRecalculationEndToEndTests`: seed real Receipt/Issue transactions (with `UnitCost`) via the extended
  `PostGoodsReceiptCommandHandler`/`PostGoodsIssueCommandHandler`, run `RecalculateCostCommand` for each of
  the three methods, verify `GetInventoryValuationQuery`/`GetCostLayersQuery` match the Acceptance Criteria's
  own worked examples; verify recalculating twice is reproducible (identical results); verify
  `CreateCostAdjustmentCommand` affects valuation additively without mutating the snapshot; cross-company
  isolation.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Costing` folder, sibling to `Serials`/`Batches`/`Lots`/`StockTransfers`/`StockAdjustments`/
`CycleCounts`/`Transactions`/`Reservations`/`Stock`, inside the existing Inventory module.

## Aggregate shape

| CostingPolicy (`CompanyOwnedAggregateRoot<Guid>`, `inventory` schema) | |
|---|---|
| ProductId / WarehouseId | Guid / Guid - unique per `(CompanyId, ProductId, WarehouseId)` |
| Method | `CostingMethod`: Fifo=0, Average=1, Standard=2 |
| StandardCost | decimal? - the one manually-settable value, only meaningful when Method=Standard |
| LastRecalculatedOnHandQuantity / LastRecalculatedAverageCost / LastRecalculatedTotalValue | decimal / decimal / decimal - write-once-per-recalculation, never directly editable |
| LastRecalculatedAt | DateTimeOffset? |

| CostLayer (`CompanyOwnedAggregateRoot<Guid>`) | |
|---|---|
| ProductId / WarehouseId / LotNumber | Guid / Guid / string? |
| Quantity / RemainingQuantity | decimal / decimal |
| UnitCost | decimal |
| ReceivedDate | DateOnly |
| ReferenceType / ReferenceId | string / Guid - the originating `InventoryTransaction`'s own reference |

| CostAdjustment (`CompanyOwnedAggregateRoot<Guid>`, append-only) | |
|---|---|
| ProductId / WarehouseId | Guid / Guid |
| Amount | decimal - signed |
| Reason | string, required |
| AdjustmentDate | DateOnly |
| ReferenceDocumentType / ReferenceDocumentId | string? / Guid? |

## The one genuinely new piece of Stock Ledger surface this sprint adds

`InventoryTransaction.UnitCost` (`decimal?`) - mirrors exactly how Batch Management added `BatchNumber` to
`PostIssueRequest`/`PostAdjustmentRequest` and Serial Number Management added `SerialNumbers`: a new,
optional, trailing parameter on `PostReceiptRequest`/`PostAdjustmentRequest` (not `PostIssueRequest` - Issue
cost is always derived, never caller-supplied), threaded through `InventoryPostingService` to
`InventoryTransaction.CreateReceipt`/`CreateAdjustment` (each gaining the matching optional parameter), and
up through `PostGoodsReceiptCommand`/its API contract for real end-to-end usability. Zero existing callers
are required to change.

## CQRS shape

Commands: `CreateCostingPolicyCommand`, `ChangeCostingMethodCommand`, `UpdateStandardCostCommand`,
`RecalculateCostCommand`, `CreateCostAdjustmentCommand`. Queries: `GetCostingPolicyByIdQuery`,
`GetCostingPolicyByProductWarehouseQuery`, `GetInventoryValuationQuery`, `GetCostLayersQuery`,
`GetInventoryValueHistoryQuery`, `SearchCostAdjustmentsQuery`.

`RecalculateCostCommandHandler` is the one handler with real algorithmic complexity - a
`CostRecalculationService` (Application-layer domain service, no I/O of its own) implements the FIFO/Average
replay logic as a pure function over an ordered list of `InventoryTransaction` snapshots, called by the
handler after loading the relevant transactions - kept unit-testable in isolation from persistence.

## Module boundary confirmation

Product/Warehouse validation reuse existing ports unchanged. `IInventoryTransactionRepository`'s own DbSet
and `IStockItemRepository.GetOnHandQuantityAsync` are read directly (same module, not a boundary crossing).
No code changes are required in Goods Receipt/Purchase Return/Cycle Count/Stock Adjustment/Stock Transfer,
or in Lot/Batch/Serial Management, to be "integrated with" by this feature - the one shared piece of new
surface (`InventoryTransaction.UnitCost`) is opt-in for every existing and future caller, exactly as
`BatchNumber`/`SerialNumbers` already are.

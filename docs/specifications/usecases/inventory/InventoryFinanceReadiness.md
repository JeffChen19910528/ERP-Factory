# Inventory Finance Readiness

## Business Goal

Close the two Critical gaps flagged by the Inventory Module Acceptance Review (Phase 5 sign-off, 2026-07-17):
Inventory Costing produced no integration surface a future Finance module could use to post a Journal Entry,
and no aggregate in Costing carried a currency. This is a remediation sprint (Phase 5.8), not a new business
feature and not the Finance module itself - it adds the minimal, extensible contract Finance will later
subscribe to, and makes valuation currency-aware, while leaving Inventory's own behavior and every existing
API response shape otherwise unchanged.

## Non-Goals (explicit, per this sprint's own Architecture Rules)

- Do **not** implement General Ledger, Journal Entry, Voucher, or any Finance aggregate.
- Do **not** add a Finance DbContext reference, a Finance repository call, or any other direct dependency
  from Inventory onto Finance - Inventory remains fully independent; Finance will subscribe to Inventory's
  own domain events once it exists (module-boundary-standard.md's "Cross-module business changes must use
  Events" rule).
- Do **not** change Cost Recalculation's own math, FIFO/Average algorithm, or reproducibility guarantees -
  those are untouched by this sprint.

## Scope

1. **Finance integration hooks** - enrich/introduce three domain events, each carrying enough information for
   a future Finance module to construct a Journal Entry without querying Inventory back:
   - `InventoryTransactionPosted` (already existed, from Stock Ledger Foundation) - gained a nullable,
     additive trailing `UnitCost` field.
   - `InventoryValuePosted` (replaces `CostingPolicyRecalculated`, which carried only an Id) - raised by
     `CostingPolicy.ApplyRecalculationSnapshot`, carrying `CostingPolicyId`, `TenantId`, `CompanyId`,
     `ProductId`, `WarehouseId`, `Method`, `OnHandQuantity`, `AverageCost`, `TotalValue`, `CurrencyId`,
     `RecalculatedAt`. Never raised for Standard Cost (never replayed/persisted).
   - `InventoryCostAdjusted` (replaces `CostAdjustmentCreated`, which carried only Id/Product/Warehouse/
     Amount) - raised by `CostAdjustment.Create`, carrying `CostAdjustmentId`, `TenantId`, `CompanyId`,
     `ProductId`, `WarehouseId`, `Amount`, `CurrencyId`, `Reason`, `AdjustedAt`.

   All three are published exactly the way every other Inventory domain event already is - via
   `InventoryUnitOfWork.SaveChangesAsync`'s existing MediatR `DomainEventNotification<T>` dispatch (see
   `Infrastructure/Persistence/InventoryUnitOfWork.cs`) - no new publishing infrastructure was needed or
   built; a future Finance module registers its own `INotificationHandler<DomainEventNotification<...>>` the
   same way any other subscriber would.

2. **Currency support** - `Guid? CurrencyId` added to `CostingPolicy`, `CostLayer`, `CostAdjustment`:
   - Nullable and additive everywhere (Domain, EF column, migration, DTOs, commands, API contracts) - the
     same "optional trailing parameter, default null" pattern this module has used for every prior additive
     extension (`BatchNumber`, `SerialNumbers`, `UnitCost`), chosen specifically so **no existing call site,
     test, or migration needed to change** to accommodate it.
   - `CostingPolicy.CurrencyId` is set only at `Create` (immutable afterward - a Costing Policy's currency is
     a property of what it is valuing, not something that gets edited in place).
   - `CostLayer.CurrencyId` is populated from the owning `CostingPolicy`'s own `CurrencyId` at recalculation
     time (`RecalculateCostCommandHandler` threads `policy.CurrencyId` into every new `CostLayer.Create`
     call) - never independently settable.
   - `CostAdjustment.CurrencyId` is caller-supplied at `Create`, validated the same way Product/Warehouse
     already are.
   - `ICurrencyValidationService` - a new Inventory-local port (`Application/Common/Ports/`), mirroring
     Purchase's and Sales' own identically-named, identically-shaped port exactly (module-boundary-standard's
     no-shared-library convention: every module gets its own copy, never a shared library reference).
     `HttpCurrencyValidationService` (Infrastructure) validates against the Currency module's public REST API
     the same way `HttpProductValidationService`/`HttpWarehouseValidationService` already do.
   - `CreateCostingPolicyCommand`/`CreateCostAdjustmentCommand` gained an optional trailing `CurrencyId`;
     when supplied, the handler validates it exists via `ICurrencyValidationService.GetAsync` before
     proceeding, throwing `CURRENCY_NOT_FOUND` otherwise (same shape as `PRODUCT_NOT_FOUND`/
     `WAREHOUSE_NOT_FOUND`).
   - `GetInventoryValuationQuery`'s own `InventoryValuationDto` now surfaces `CurrencyId` - Inventory
     Valuation is "currency-aware" in the sense the task requires: every valuation answer states which
     currency it is denominated in, for both the live Standard-Cost path and the persisted Fifo/Average
     snapshot path.

## Architecture Rules Compliance

- **Inventory remains independent of Finance** - grep-verified zero references to any Finance type/
  namespace/DbContext anywhere in this sprint's changes.
- **Finance will subscribe to Inventory events later** - the three events above are the entire integration
  surface; no Finance-side code exists or is assumed.
- **No Journal Entries, no GL Accounts** - none created; `CurrencyId` is a plain `Guid?` business-key
  reference to the existing Currency master data module, not a Finance concept.
- **No Finance DbContext dependency** - none added; `ICurrencyValidationService` talks only to the Currency
  module's own public REST API (the same integration style already used for Product/Warehouse/Workflow).

## Database Changes

Migration `AddInventoryFinanceReadiness` - purely additive: `AddColumn<Guid>(CurrencyId, nullable: true)` on
`CostingPolicy`, `CostLayer`, `CostAdjustment` (all `inventory` schema). No existing column, index, or table
is altered. Fully backward compatible - any existing row simply has `CurrencyId = NULL`.

## API

No new endpoints. `CreateCostingPolicyRequest`/`CreateCostAdjustmentRequest` gained an optional trailing
`CurrencyId`; `CostingPolicyDto`/`CostLayerDto`/`CostAdjustmentDto`/`InventoryValuationDto` each gained a
`CurrencyId` field. Every existing request/response shape remains valid without it.

## Acceptance Criteria

- Given a CostingPolicy is created with a `CurrencyId`, when Cost Recalculation runs, then every resulting
  `CostLayer` carries that same `CurrencyId`, and the `InventoryValuePosted` event carries it too.
- Given a `CreateCostAdjustmentCommand` supplies a `CurrencyId` that does not exist in the Currency module,
  when the command is handled, then it throws `CURRENCY_NOT_FOUND` and no `CostAdjustment` is persisted.
- Given no `CurrencyId` is supplied anywhere (every pre-existing call site), when any Costing command/query
  runs, then behavior is unchanged from before this sprint (`CurrencyId` reads as `null`).
- Given a Receipt is posted with a `UnitCost`, when its `InventoryTransactionPosted` event is raised, then
  the event's own `UnitCost` field equals the transaction's `UnitCost`.
- Given Cost Recalculation completes for a non-Standard CostingPolicy, when `ApplyRecalculationSnapshot` runs,
  then an `InventoryValuePosted` event (not `CostingPolicyRecalculated`) is raised, carrying the full
  valuation payload.

## Testing

10 new unit tests (`CostingPolicyTests` +3, `CostAdjustmentTests` +3, `CostLayerTests` +2,
`InventoryTransactionTests` +2) covering `CurrencyId` presence/absence and full event-payload correctness for
`InventoryValuePosted`/`InventoryCostAdjusted`/`InventoryTransactionPosted`. 5 new integration tests
(`CostRecalculationEndToEndTests` +4: currency-not-found rejection for both commands, `CurrencyId`
propagation from `CostingPolicy` onto recalculated `CostLayer` rows, `CostAdjustment` currency persistence;
`CostingRepositoryTests` +1: `CurrencyId` round-trip through EF for all three aggregates). Two pre-existing
unit test assertions were updated (not broken) to expect the renamed events
(`CostingPolicyRecalculated` → `InventoryValuePosted`, `CostAdjustmentCreated` → `InventoryCostAdjusted`).
Measured: Inventory Unit 169 → 179 (+10), Inventory Integration 197 → 202 (+5). Full solution suite re-run
afterward with 0 failures across every module.

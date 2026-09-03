# Use Case Specification

Version: 1.0

Module: Inventory

UseCase: Inventory Stock Ledger Foundation

Priority: Critical (blocking dependency for Purchase's Goods Receipt)

Type: Platform/Foundation Capability

Aggregate Roots:

InventoryTransaction

---

# Business Goal

Give the platform a real, auditable, append-only record of every stock-quantity movement — an **Inventory
Stock Ledger** — so that Purchase's future Goods Receipt feature (and, later, Sales/Manufacturing Goods
Issue and Stock Adjustment) can post a movement through one shared, correct mechanism instead of each
business module inventing its own ad-hoc stock mutation. Today `StockItem.Receive`/`ReceiveStockCommand`
exist only as a minimal, `Sales.Inventory.Override`-gated escape hatch built to give Reservation something
real to allocate against (see `src/Modules/Inventory/README.md`'s "Known deviations") — it is explicitly
documented as **not** the eventual Purchase/Manufacturing-driven receipt flow. This feature replaces that
placeholder's role for Receipt specifically with a production-ready posting path, while stopping short of
building Goods Receipt itself (a future Purchase feature), Goods Issue as a formal posting path (Issue
already exists in a narrower, reservation-fulfillment-only shape — `StockItem.Issue` — used by Shipment; a
general, not-reservation-scoped Goods Issue posting path is out of scope here, interface-only), or Stock
Adjustment (placeholder interface only).

This is a **foundation** capability, following the exact precedent Attachment Foundation (Phase 3.5) set:
built standalone, ahead of its primary consumer (Purchase's Goods Receipt), against Inventory's own already-
existing `StockItem`/`InventoryReservation` aggregates, so the next sprint's Goods Receipt feature has a real,
tested, permission-gated Inventory capability to call through Inventory's public REST API — never through a
shared library, a cross-module repository, or a direct DbContext reference (`module-boundary-standard.md`).

---

# Actors

Purchase (future consumer — Goods Receipt will call `POST /api/v1/inventory/transactions/receipts` through
its own new Purchase-owned HTTP port, mirroring every other cross-module validation service in this
platform; not built in this pass)

Inventory Administrator (can post a Receipt directly through this feature's own API for testing/manual
correction, gated the same as every other Inventory mutation)

System (raises `InventoryTransactionPosted` for future subscribers; enforces idempotency)

API Integration

---

# Preconditions

User authenticated, belongs to Company, holds the relevant `Inventory.Transaction.*` permission.

Referenced Product and Warehouse exist and are Active (validated via the existing
`IProductValidationService`/`IWarehouseValidationService` — no new cross-module port needed).

---

# Business Rules

## Inventory Stock Ledger, Stock Movement, and Inventory Transaction are one concept, not three

The BA requirement lists "Inventory Stock Ledger," "Stock Movement," and "Inventory Transaction" as separate
bullets. Modeling three near-identical aggregates (one immutable append-only record of a quantity change,
described three ways) would violate CLAUDE.md's anti-duplication rule and invent distinctions with no
behavioral difference. This feature consolidates them into **one** aggregate, `InventoryTransaction`: each
row **is** one Stock Movement, and the `InventoryTransaction` table collectively **is** the Stock Ledger — an
append-only, never-updated, never-deleted log (`CreatedAt`/`CreatedBy` audit columns only; no
`UpdatedAt`/`UpdatedBy`/`DeletedAt`/`DeletedBy` mutation path exists on this aggregate, since a ledger entry
is a historical fact, not a mutable record — a correction is posted as a new, offsetting transaction, never
an edit to a prior one, exactly like Currency's own append-only `CurrencyExchangeRate` precedent). No
separate "Stock Movement" or "Stock Ledger" aggregate/table is introduced.

## InventoryTransaction shape

Every transaction records: `ProductId`, `WarehouseId`, `TransactionType` (`Receipt` / `Issue` / `Adjustment`),
`Direction` (`In` / `Out` — Receipt is always `In`; Issue is always `Out`; Adjustment may be either, since a
correction can move stock in either direction), `Quantity` (always a positive magnitude — direction carries
the sign, not the stored value, avoiding the "was this negative on purpose or a bug" ambiguity a signed
column invites), `LotNumber`/`BatchNumber`/`ExpirationDate` (optional, mirroring `StockItem`'s own optional
lot scoping), `TransactionDate`, `ReferenceType` (a plain string identifying the source document's module/
aggregate, e.g. `"Purchase.GoodsReceipt"` — the same "plain string, no code dependency" convention Attachment
Foundation's own `EntityType` established), `ReferenceId` (the source document's own id), `Remark`.

## Idempotency by reference

Posting the same `(ReferenceType, ReferenceId, ProductId, WarehouseId)` twice must not double-credit or
double-debit stock — a retried API call (network timeout, at-least-once delivery) is expected, not
exceptional. `IInventoryPostingService.PostReceiptAsync` checks
`IInventoryTransactionRepository.ExistsByReferenceAsync` first; if a transaction already exists for that
exact combination, the existing transaction's id is returned unchanged and **no new transaction is created,
no `StockItem` is mutated a second time** — mirrors the exact idempotency reasoning Sales Return's own
`RETURN-{SourceEntityId}` lot-number guard already established for `InventoryStockReturnRequestedHandler`
(`src/Modules/Inventory/README.md`'s "How a Sales Return actually returns stock").

## Posting a Receipt updates StockItem through the existing aggregate, not a parallel mechanism

`IInventoryPostingService.PostReceiptAsync` is the one place a Receipt transaction and its corresponding
`StockItem` balance change are created together, in one `SaveChangesAsync` — both aggregates are owned by
Inventory, so this relaxes "one aggregate, one transaction" only within this one module, the same precedent
`module-boundary-standard.md` already accepts for Reservation's own `ReserveInventoryCommandHandler`
(`StockItem` + `InventoryReservation` together). It reuses `StockItem.Receive` (new lot) unchanged when no
existing lot-scoped `StockItem` row matches `(ProductId, WarehouseId, LotNumber)`, or `StockItem.AdjustOnHand`
(existing lot, positive delta) when one does — **no new stock-mutation domain method is introduced on
`StockItem`**, since both already exist and already enforce every invariant a Receipt needs (quantity > 0,
never drops on-hand below reserved for the adjust path). `InventoryTransaction` itself never touches
`StockItem`'s own columns directly — the posting service, not the ledger entry, orchestrates both.

## Stock Balance Calculation

A Product/Warehouse's balance (`OnHandQuantity`/`ReservedQuantity`/`AvailableQuantity`) is a **sum across
every non-deleted `StockItem` lot row** for that `(CompanyId, ProductId, WarehouseId)` — not a single lot's
own already-computed `AvailableQuantity`, since a Product/Warehouse pair may have many lot-scoped rows
(FIFO/FEFO's whole reason for existing). `GetStockBalanceQuery`/`IStockBalanceReadStore.GetBalanceAsync`
performs this aggregation read-only (CQRS — no `StockItem` row is loaded as a tracked aggregate for this
query, a projection query exactly like every other Search/Dashboard read in this platform). This is
additive to, not a replacement for, `GetProductStockQuery`'s existing per-lot view.

## Goods Receipt (real, this pass)

`PostGoodsReceiptCommand` → `IInventoryPostingService.PostReceiptAsync` is the fully implemented path this
feature delivers. Validates `ProductId`/`WarehouseId` (`Exists`/`IsActive`) via the existing ports, requires
`Quantity > 0`, requires a non-empty `ReferenceType`/`ReferenceId` (a Receipt must always be traceable to a
source document — never posted anonymously, unlike the pre-existing `ReceiveStockCommand`, which remains a
separate, still-`Sales.Inventory.Override`-gated escape hatch with no reference requirement, documented as a
distinct, narrower capability, not superseded by this one).

## Goods Issue (interface only, this pass)

`IInventoryPostingService.PostIssueAsync` exists on the port so a future Sales/Manufacturing/Purchase-Return
Goods Issue feature has a stable contract to implement against, but its Inventory-side implementation this
pass throws a documented `NotSupportedException` ("Goods Issue posting is not yet implemented — reserved for
a future feature; the existing reservation-fulfillment `StockItem.Issue` path, used by Shipment, is
unaffected and remains fully functional") rather than silently no-op-ing. This is a deliberate placeholder
per this task's explicit instruction ("Goods Issue (interface only)"), not an oversight — CLAUDE.md's general
"no stub" rule yields to an explicit, scoped instruction the same way Attachment Foundation's own
`IAttachmentVirusScanner` no-op hook does.

## Stock Adjustment (placeholder interface only, this pass)

`IInventoryPostingService.PostAdjustmentAsync` exists on the port for the same forward-compatibility reason;
its implementation this pass throws the same documented `NotSupportedException` shape. No Adjustment reason-
code taxonomy, approval workflow, or variance reporting is designed here — that is Phase 5's own Stock
Adjustment feature's job, explicitly out of scope per this task's own "Do NOT implement: ... Adjustment" line.

## Reservation (integration only, no new code)

Reserved Quantity already lives on `StockItem.ReservedQuantity`, maintained entirely by the existing
`InventoryReservation` aggregate/`ReserveInventoryCommand`/event handlers — nothing in this feature changes
that mechanism. `GetStockBalanceQuery`'s own aggregation simply sums the existing `ReservedQuantity` column
across lots alongside `OnHandQuantity`, giving Purchase (and any future consumer) one Product/Warehouse-level
view of on-hand, reserved, and available quantity without needing to know Reservation exists as a separate
aggregate at all — this is the "integration," not a new Reservation capability.

---

# Constraints

No Goods Receipt document itself — Purchase's own future feature; this pass only builds the Inventory-side
posting capability it will call.

No Cycle Count, Transfer, Adjustment (beyond the placeholder interface), Lot Management, Batch Management,
Serial Number, or Warehouse Optimization — explicitly out of scope per this task.

No background reconciliation job that recomputes `StockItem` balances by replaying the entire
`InventoryTransaction` ledger from scratch — the ledger is the audit trail proving how a balance was reached,
not (in this pass) the sole source of truth `StockItem` is rebuilt from on every read; `StockItem` remains the
fast, directly-mutated balance cache, exactly as it is today. Full ledger-is-source-of-truth reconciliation
tooling is a larger, future capability, not implied by "Stock Balance Calculation" as scoped here.

No multi-currency or costing concern — this ledger tracks quantity movements only, not value/cost (Finance's
own future Inventory valuation concern, out of scope).

---

# Dependencies

Product (MasterData.Product), Warehouse (MasterData.Warehouse) — existing, reused unchanged
(`IProductValidationService`/`IWarehouseValidationService`, already registered for Inventory).

`StockItem`/`IStockItemRepository` — existing, reused unchanged (no new domain method on `StockItem`).

Audit (`IAuditableCommand`) — existing.

---

# Workflow

None — posting a transaction is a direct, permission-gated action, not a multi-party approval chain (same
category of decision RFQ's own transitions represent: a system-of-record action, not a business decision
requiring review).

---

# Permission Matrix

| Action | Permission |
| --- | --- |
| Post Goods Receipt | `Inventory.Transaction.Create` |
| Read ledger / Get Stock Balance | `Inventory.Transaction.Read` |

Named after the *owning* module (`Inventory.Transaction.*`), not the consumer — unlike the pre-existing
`Sales.Inventory.*` permissions (named after Sales, the sole consumer at the time those were built per that
feature's own explicit requirement wording), this ledger/posting capability is being built as a foundation
for multiple future consumers (Purchase now, potentially Sales/Manufacturing later), so it follows the
platform's default convention (`<OwningModule>.<Aggregate>.<Action>`) instead of repeating the
consumer-named exception.

---

# Required Data

`InventoryTransaction`: Id, TenantId, CompanyId, ProductId, WarehouseId, TransactionType (enum), Direction
(enum), Quantity, LotNumber (nullable), BatchNumber (nullable), ExpirationDate (nullable), TransactionDate,
ReferenceType, ReferenceId, Remark (nullable), CreatedAt, CreatedBy, RowVersion.

---

# API Candidates

`POST /api/v1/inventory/transactions/receipts` (post a Goods Receipt transaction)

`GET /api/v1/inventory/transactions` (search the ledger, filterable by `productId`/`warehouseId`/
`referenceType`/`referenceId`)

`GET /api/v1/inventory/stock/balance?productId=&warehouseId=` (Stock Balance Calculation — aggregated
on-hand/reserved/available across lots)

---

# Database Candidates

`inventory` schema (existing), new table: `InventoryTransaction`.

Indexes: `TenantId`, `CompanyId`, `ProductId`, `WarehouseId`, `TransactionType`, `(ReferenceType,
ReferenceId, ProductId, WarehouseId)` (the idempotency lookup's own access path — not unique, since a
legitimate Adjustment could reference the same document as an already-posted Receipt; idempotency is
enforced in the Application layer's own existence check, not a database constraint, so a future legitimate
second transaction type against the same reference is never blocked at the schema level).

---

# Acceptance Criteria

Posting a Goods Receipt with a new `(ProductId, WarehouseId, LotNumber)` combination creates a new
lot-scoped `StockItem` with the posted quantity and a corresponding `InventoryTransaction` (Receipt, In).

Posting a Goods Receipt against an existing lot increases that `StockItem`'s `OnHandQuantity` by the posted
quantity via `AdjustOnHand`, not a second `StockItem` row.

Posting the identical `(ReferenceType, ReferenceId, ProductId, WarehouseId)` twice creates exactly one
`InventoryTransaction` and applies the stock increase exactly once.

`GetStockBalanceQuery` returns the correct summed on-hand/reserved/available quantity across every lot for a
Product/Warehouse, including lots that predate this feature (created via the pre-existing
`ReceiveStockCommand`).

Every endpoint enforces its documented permission policy (verified by reflection-based permission tests).

Calling `PostIssueAsync`/`PostAdjustmentAsync` throws a documented `NotSupportedException` rather than
silently succeeding or corrupting a balance.

---

# Edge Cases

Two concurrent Receipt postings against the same new `(ProductId, WarehouseId, LotNumber)` — the second
`StockItem` insert's own unique-lot expectation is not database-enforced (multiple lot rows for the same
key are structurally permitted, mirroring existing `StockItem` design), so this is documented as an accepted
minor duplication risk under true concurrency, not fixed via a new unique constraint this pass — the same
category of accepted concurrency gap RFQ's own `RfqNumberGenerator` documents for its sequence table.

A Receipt posted with a `Quantity` of zero or negative — rejected by `StockItem.Receive`/`AdjustOnHand`'s own
existing guard (`STOCK_QUANTITY_INVALID`), not a new check.

A Receipt referencing a Product/Warehouse that does not exist or is inactive — rejected
(`PRODUCT_NOT_FOUND`/`WAREHOUSE_NOT_FOUND`/`*_NOT_ACTIVE`), same pattern as every other cross-module
validation in this platform.

---

# Unit Test

`InventoryTransaction` factory guard clauses (Quantity > 0, ReferenceType/ReferenceId required).

`InventoryPostingService` (or its pure helper) balance-aggregation logic for `GetStockBalanceQuery` — sums
correctly across multiple lots, including zero-lot (Product never received) returning a zero balance rather
than an error.

---

# Integration Test

`InventoryTransaction` repository round-trip, `ExistsByReferenceAsync` correctness.

End-to-end: `PostGoodsReceiptCommand` against a new lot creates a `StockItem` and one `InventoryTransaction`;
a second post with the same reference is a no-op on stock but still returns the original transaction id.

End-to-end: `PostGoodsReceiptCommand` against an existing lot increases `OnHandQuantity` via `AdjustOnHand`.

`GetStockBalanceQuery` returns correct aggregated quantities across multiple lots, including lots created by
the pre-existing `ReceiveStockCommand`.

Permission-policy reflection tests for the new controller actions.

---

# AI Generation

Claude Code must generate

`InventoryTransaction` aggregate (Domain)

`IInventoryPostingService`/`InventoryPostingService` (Application)

`PostGoodsReceiptCommand`, `GetStockBalanceQuery` (Application, CQRS)

`IInventoryTransactionRepository`/`InventoryTransactionRepository`, EF Configuration, Migration
(Infrastructure)

REST API (new controller or extension of `StockController`)

Permission (`Inventory.Transaction.Create`/`Read`)

Audit

Unit Tests, Integration Tests

Documentation

No additional business rule may be invented beyond what is written above. Goods Issue and Stock Adjustment
posting remain interface-only/placeholder, per explicit instruction — do not fully implement them.

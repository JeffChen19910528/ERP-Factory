# Bin / Location Management

## Business Goal

Give Warehouse Supervisors a structured, queryable model of *where* inside a physical Warehouse stock can
be placed - Zone, Aisle, Rack, Shelf, and Bin - as the first feature of a new **Warehouse Management**
module (Phase 6, `MODULES.md`'s "Warehouse Management" section: Picking, Packing, Loading, Put Away, Dock,
**Bin Location**, Wave Picking, Cross Dock, Warehouse Task, Barcode, RF Device). This sprint scopes **only**
Bin Location; the remaining Warehouse Management capabilities stay in Backlog for later Phase 6 sprints.

This is explicitly a **Foundation** sprint, following the same precedent Phase 3.5 (Attachment Foundation)
and Phase 4.5 (Inventory Stock Ledger Foundation) already established in this platform: build the minimal,
reusable capability standalone, ahead of the modules that will eventually consume it, rather than bolting a
one-off version onto Inventory/Purchase directly. Today, Inventory's Stock Ledger (`StockItem`/
`InventoryTransaction`) is Warehouse-scoped only - no Bin/location granularity exists anywhere in the
platform (confirmed in `docs/specifications/usecases/inventory/StockTransfer.md`'s own Business Rule 3,
which captured `SourceZoneCode`/`DestinationZoneCode` as unvalidated free-text specifically because "no
inventory-level bin tracking exists to enable" real validation). This sprint replaces that gap with a real,
validated Bin model and publishes the read contract Inventory/Purchase will consume in a **future** sprint -
it does not itself modify Inventory, Purchase, or `StockItem`/`InventoryTransaction`.

## Actors

- **Warehouse Supervisor** - defines and maintains a Warehouse's Bin layout (create/update Bins, change Bin
  Status).
- **Warehouse Staff** - reads Bin/location data to know where to pick from or put away to (read-only from
  this module; actual pick/put-away transactions remain a later Phase 6 sprint - Put Away/Wave Picking are
  out of scope here).
- **System (future consumers)** - Inventory (Stock Ledger, Stock Transfer), Purchase (Goods Receipt,
  Purchase Return) will reference a Bin by `Id`/`Code` once each of those modules adds its own optional
  `BinId` in its own future sprint. Not built by this sprint (see "Integration Points").

## Preconditions

- The referenced Warehouse must already exist in the MasterData `Warehouse` module and be Active (validated
  via a new `IWarehouseValidationService` port, mirroring the identical port every other module - Purchase,
  Sales, Inventory - already maintains its own copy of, per this platform's established
  no-shared-library-reference rule).
- MasterData's own `WarehouseZone` (a lightweight `Code`/`Name` child entity of `Warehouse`, added earlier
  as "a nod to sub-warehouse zoning ... without taking on full WMS scope in Master Data") already exists and
  is **not** modified, extended, or referenced by this feature - see "Relationship to MasterData
  `WarehouseZone`" below for why the two coexist without merging.

## Input

- Warehouse (reference, required).
- Zone Code, Aisle Code, Rack Code, Shelf Code (the structured location path - required strings, see
  Business Rule 1 for why these are not separate aggregates).
- Bin Code (required, unique within Warehouse).
- Bin Type.
- Bin Capacity (optional maximum quantity + unit of measure label).
- Remark (optional).

## Business Rules

1. **Bin is the only new aggregate; Zone/Aisle/Rack/Shelf are a structured location path on Bin, not
   separate aggregates.** None of this sprint's business requirements ask for an independent lifecycle,
   approval, capacity, or status *for a Zone/Aisle/Rack/Shelf by itself* - only Bin carries Status/Capacity/
   Type/Availability. Promoting all four levels to their own aggregates (as this platform did for Lot/Batch/
   Serial Number, each of which *does* need its own independent status/reservation/history) would be
   over-engineering: four extra tables and CRUD surfaces whose only real consumer is "compose a location
   path for a Bin." Instead, `Bin` carries `ZoneCode`/`AisleCode`/`RackCode`/`ShelfCode` as four required,
   independently-indexed string columns (not one opaque concatenated string, so each level stays queryable/
   filterable) plus its own `Code`. If a future sprint needs Zone-level capacity, Zone-level blocking, or
   Zone-level approval workflows independent of any single Bin, promoting `Zone` alone to a first aggregate
   at that point is a small, additive change - not blocked by this decision.
2. **Bin Code is unique per Warehouse** (`BIN_CODE_DUPLICATE_IN_WAREHOUSE`) - not globally unique, since two
   different Warehouses commonly reuse the same short codes (e.g. every Warehouse having an "A-01-01-01").
3. **Bin Type** (`BinType` enum): `Storage`, `Picking`, `Staging`, `Receiving`, `Shipping`, `Quarantine`,
   `Damage`, `Returns` - describes the operational purpose of a Bin, informing later Phase 6 sprints (Wave
   Picking picks only from `Picking`-type Bins; Cross Dock stages through `Staging`; Purchase Return's future
   Bin integration would post to `Returns`/`Quarantine`). Required at Create, changeable via `UpdateBin`.
4. **Bin Status** (`BinStatus` enum): `Active`, `Blocked`, `Full`, `Maintenance`, `Inactive`. Only `Active`
   Bins are Available (see Business Rule 6). Status transitions are explicit commands
   (`ActivateBin`/`BlockBin`/`SetBinUnderMaintenance`/`DeactivateBin`/`MarkBinFull`), never a raw enum
   setter, mirroring every other Status field in this platform (Lot/Batch/Serial Status, Purchase document
   Status, etc.).
5. **Bin Capacity** is a static location attribute set by the Warehouse Supervisor (`CapacityMaxQuantity`
   decimal?, `CapacityUnitOfMeasure` string? - both optional; a null `CapacityMaxQuantity` means
   "unconstrained"). It is **not** derived from or validated against actual on-hand quantity, because **Bin
   shall not own inventory quantities** (hard architecture constraint) and Inventory does not yet reference
   Bin at all (see "Integration Points"). Capacity this sprint is descriptive reference data only - a
   ceiling a future Inventory-side put-away/allocation rule can check against once Inventory carries a
   `BinId`. Recording a false "is this Bin currently full by actual quantity" is explicitly out of scope
   this sprint; `Full` is instead one of the five *manually set* Status values (Business Rule 4), set by a
   human or a future automated process once that integration exists.
6. **Bin Availability** is a **computed, Status-derived value**, not a stored field: a Bin is Available if
   and only if `Status == Active`. This is an intentionally honest, minimal definition - a
   quantity-aware Availability (e.g. "Available AND capacity not exceeded by actual on-hand") cannot be
   built truthfully until Inventory's Stock Ledger references Bin, which this sprint does not add (see
   "Integration Points"). `GetBinAvailabilityQuery` exposes this computed boolean today so that once
   Inventory integration lands, only the query's internal implementation needs to change - its contract
   (a boolean Availability per Bin) does not.
7. **No inventory quantities on Bin.** `Bin` has no on-hand/reserved/available-quantity field of any kind.
   Inventory's Stock Ledger (`StockItem`/`InventoryTransaction`) remains the sole source of truth for
   quantities, per this platform's non-negotiable architecture rule.
8. **Bin CRUD is direct, permission-gated Warehouse Supervisor action - no Workflow approval.** Mirrors
   every other master-data-shaped aggregate in this platform (Warehouse, Product, Customer, Supplier): none
   of them route through the Workflow module, since a Bin definition is operational reference data, not a
   business transaction requiring multi-party sign-off.
9. **Soft delete only, and only from `Inactive`.** `DeleteBin` (`Bin.Delete`) is blocked
   (`BIN_MUST_BE_INACTIVE_TO_DELETE`) unless the Bin's Status is already `Inactive` - a structural guard
   only, this sprint. Once a future sprint wires Inventory/Purchase to reference `BinId`, that sprint must
   add its own cross-module "is this Bin still referenced by any Stock Ledger entry" check before Delete;
   this sprint cannot add that check because no such reference exists yet to check.
10. **Attachment support** (`EntityType = "WarehouseManagement.Bin"`) - e.g. a layout photo/diagram -
    reusing Attachment Foundation exactly as every other document-shaped aggregate in this platform does.

## Constraints

- `ZoneCode`, `AisleCode`, `RackCode`, `ShelfCode`, and `Code` are required, non-empty strings - this sprint
  does not support a "no location hierarchy, flat Bin only" mode; every Bin fully specifies its path.
- `CapacityMaxQuantity`, if provided, must be strictly positive.
- Bin's `WarehouseId` is immutable after creation - moving a Bin to a different Warehouse is not supported
  (mirrors this platform's general "header identity fields are immutable" convention); a relocation is
  modeled as Delete-then-Create, consistent with Bin carrying no quantities of its own to migrate.
- This sprint introduces **no** change to `IWarehouseValidationService`'s cross-module contract as consumed
  by Purchase/Sales/Inventory - Warehouse Management's own copy is a new, independent port instance (same
  established one-port-per-consuming-module pattern), not a shared library.

## Relationship to MasterData `WarehouseZone`

MasterData's `Warehouse.Zones` (`WarehouseZone`: `Code`/`Name` only) already exists as, in its own code
comment, "a lightweight nod to sub-warehouse zoning ... without taking on full WMS scope in Master Data."
It has no consumers today beyond that documentation nod, and it is **not** modified, read, or referenced by
this feature - the two Zone concepts are deliberately allowed to coexist unmerged:

- MasterData `WarehouseZone` remains simple Warehouse-owned reference data (a name/code pair), available if
  some future feature wants a lightweight zone label without any Bin-level detail.
- Warehouse Management's own `ZoneCode` (on `Bin`) is part of the operational four-level location path this
  feature owns, with real Type/Status/Capacity semantics one level down at the Bin itself.

Unifying them (e.g. having `Bin.ZoneCode` validate as a foreign key against MasterData's `WarehouseZone`)
is explicitly deferred - it would require extending `IWarehouseValidationService`'s contract for a benefit
no current requirement asks for, and MasterData's `WarehouseZone` was never designed to be a FK target (it
has no uniqueness constraint documented today). Revisit only if a concrete future requirement needs it.

## Dependencies

- MasterData `Warehouse` module (new `IWarehouseValidationService` port, module-local copy).
- Attachment Foundation (`EntityType = "WarehouseManagement.Bin"`).
- Audit (every command is `IAuditableCommand`).
- Permission module (new `WarehouseManagement.Bin.*` permissions).
- Explicitly **not** a dependency this sprint: Inventory (Stock Ledger/Lot/Batch/Serial/Stock Transfer) or
  Purchase (Goods Receipt/Purchase Return) - see "Integration Points."

## Workflow

Bin has no approval workflow (Business Rule 8). Its only lifecycle is Status:

```
(Create) --> Active --Block--> Blocked --Activate--> Active
Active --SetUnderMaintenance--> Maintenance --Activate--> Active
Active --MarkFull--> Full --Activate--> Active
Any (except Inactive) --Deactivate--> Inactive --Delete--> (soft-deleted)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `WarehouseManagement.Bin.Create` | Create a Bin |
| `WarehouseManagement.Bin.Read` | Read/search Bins, query Availability |
| `WarehouseManagement.Bin.Update` | Update Type/Capacity/Remark |
| `WarehouseManagement.Bin.ChangeStatus` | Activate/Block/SetUnderMaintenance/MarkFull/Deactivate |
| `WarehouseManagement.Bin.Delete` | Soft-delete an Inactive Bin |

All five are owning-module-named (`WarehouseManagement.*`), not consumer-named, mirroring the Inventory
Stock Ledger Foundation's own naming precedent - this is a foundation multiple future consumers will use.

## Required Data

Bin: `Id`, `TenantId`, `CompanyId`, `WarehouseId`, `Code`, `ZoneCode`, `AisleCode`, `RackCode`, `ShelfCode`,
`BinType`, `BinStatus`, `CapacityMaxQuantity` (nullable), `CapacityUnitOfMeasure` (nullable), `Remark`
(nullable), `CreatedAt`/`By`, `UpdatedAt`/`By`, `DeletedAt`/`By`, `RowVersion`.

## API Candidates

- `POST /api/v1/warehouse-management/bins`
- `GET /api/v1/warehouse-management/bins`
- `GET /api/v1/warehouse-management/bins/{id}`
- `GET /api/v1/warehouse-management/bins/{id}/availability`
- `PUT /api/v1/warehouse-management/bins/{id}`
- `POST /api/v1/warehouse-management/bins/{id}/activate`
- `POST /api/v1/warehouse-management/bins/{id}/block`
- `POST /api/v1/warehouse-management/bins/{id}/maintenance`
- `POST /api/v1/warehouse-management/bins/{id}/mark-full`
- `POST /api/v1/warehouse-management/bins/{id}/deactivate`
- `DELETE /api/v1/warehouse-management/bins/{id}`

## Database Candidates

`warehouse_management.bins` - new schema (`warehouse_management`), new module, no cross-module FK (only a
loosely-validated `WarehouseId` Guid, checked at write time via `IWarehouseValidationService`, never a
physical FK to MasterData's own database - per `module-boundary-standard.md`, no module owns another
module's database).

## Acceptance Criteria

- Given a Warehouse that exists, when a Bin is created with a unique Code within that Warehouse, then the
  Bin is persisted with Status `Active` and is reported Available.
- Given a Bin Code that already exists within the same Warehouse, when Create is attempted, then
  `BIN_CODE_DUPLICATE_IN_WAREHOUSE` is thrown; the same Code in a *different* Warehouse succeeds.
- Given a Bin with Status `Blocked`/`Full`/`Maintenance`/`Inactive`, when `GetBinAvailabilityQuery` runs,
  then Availability is `false`; given Status `Active`, Availability is `true`.
- Given a Bin not in `Inactive` status, when Delete is attempted, then `BIN_MUST_BE_INACTIVE_TO_DELETE` is
  thrown.
- Given a Bin belonging to another Company, when read/updated/status-changed/deleted by a caller in a
  different Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's
  first line of code, per every prior Purchase/Inventory security-review lesson in this platform).
- Given a Warehouse that does not exist or is Inactive, when Create is attempted, then a validation error is
  raised via `IWarehouseValidationService`.

## Edge Cases

- Two Bins in different Warehouses sharing the identical full location path (Zone/Aisle/Rack/Shelf/Code):
  allowed - uniqueness is scoped per Warehouse only (Business Rule 2).
- A Bin created with `CapacityMaxQuantity` but no `CapacityUnitOfMeasure` (or vice versa): both remain
  independently optional this sprint - no cross-field requirement, since neither is validated against real
  quantity yet.
- Attempting to reactivate a `Full` Bin back to `Active` before any integration exists to know if it is
  still physically full: allowed - Status is a manual signal this sprint (Business Rule 5), not derived.

## Unit Test

- `BinTests`: Create guards (required fields, capacity positivity), Status transition guards (every legal/
  illegal transition pair), Delete guard (`BIN_MUST_BE_INACTIVE_TO_DELETE`).

## Integration Test

- `BinRepositoryTests`: round-trip persistence, soft-delete filter.
- `BinPermissionTests`: reflection-based policy assertions for all 5 permissions.
- `BinCompanyGuardTests`: cross-company isolation on every load-by-id path.
- `BinPipelineEndToEndTests`: Create -> Update -> Block -> Activate -> Deactivate -> Delete; duplicate-code
  rejection within a Warehouse and acceptance across two Warehouses; Availability query reflecting each
  Status.
- Attachment `[Theory]` case added for `EntityType = "WarehouseManagement.Bin"`.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New top-level module, sibling to `Inventory`/`Purchase`/`Sales` (not under `MasterData` - it is an
operational module, not master data): `src/Modules/WarehouseManagement/` containing
`ERP.Modules.WarehouseManagement.Domain/Application/Infrastructure/Api`, schema `warehouse_management`.
`Bins/` is the first folder inside it (mirrors Inventory's own `Transactions/`, `StockTransfers/` per-feature
folder convention) - Zone/Aisle/Rack/Shelf are fields on `Bin`, not their own folders (Business Rule 1).

## Aggregate shape

| Bin (`CompanyOwnedAggregateRoot<Guid>`, `warehouse_management` schema) | |
|---|---|
| WarehouseId | Guid, immutable after Create |
| Code | string, unique per WarehouseId |
| ZoneCode / AisleCode / RackCode / ShelfCode | string, string, string, string - required, independently indexed |
| BinType | `BinType` enum: Storage=0, Picking=1, Staging=2, Receiving=3, Shipping=4, Quarantine=5, Damage=6, Returns=7 |
| BinStatus | `BinStatus` enum: Active=0, Blocked=1, Full=2, Maintenance=3, Inactive=4 |
| CapacityMaxQuantity | decimal?, > 0 if set |
| CapacityUnitOfMeasure | string? |
| Remark | string? |

No owned child entities - Bin is a flat aggregate (Business Rule 1's outcome).

## CQRS shape

Commands: `CreateBinCommand`, `UpdateBinCommand`, `ActivateBinCommand`, `BlockBinCommand`,
`SetBinUnderMaintenanceCommand`, `MarkBinFullCommand`, `DeactivateBinCommand`, `DeleteBinCommand`.
Queries: `GetBinByIdQuery`, `SearchBinsQuery` (filter by WarehouseId/ZoneCode/AisleCode/RackCode/ShelfCode/
BinType/BinStatus), `GetBinAvailabilityQuery`.

## Module boundary confirmation

New `IWarehouseValidationService` port (module-local copy, same pattern Purchase/Sales/Inventory each
already independently maintain) validates `WarehouseId` against MasterData's `Warehouse` module through its
public API only - no DbContext/repository reference. No dependency on Inventory or Purchase is introduced by
this sprint in either direction. `module-boundary-standard.md` gains a new "Warehouse Management Module"
section (Owns: Bin; May Read: Warehouse; Never Updates: Inventory, Purchase, Sales, Finance).

## Integration Points (future sprints, not built now)

This sprint publishes the contract; it does not wire any consumer:

- **Inventory Stock Ledger** (`InventoryTransaction`/`StockItem`): a future Inventory sprint would add an
  optional, additive `BinId` (mirroring the exact rollout precedent this platform already used repeatedly -
  Batch/Serial/`UnitCost`/`CurrencyId` were each added as optional, backward-compatible fields onto existing
  Inventory aggregates without breaking existing callers). Once that lands, `GetBinAvailabilityQuery` can be
  extended to also weigh actual on-hand quantity against `CapacityMaxQuantity`.
- **Lot / Batch / Serial Number**: no direct relationship - these remain Inventory-owned identifiers
  correlated by natural key, orthogonal to where (which Bin) they physically sit.
- **Stock Transfer**: today captures `SourceZoneCode`/`DestinationZoneCode` as unvalidated free text
  (`StockTransfer.md` Business Rule 3); a future Inventory sprint could replace those with a real `BinId`
  validated against this module's new `GET /api/v1/warehouse-management/bins/{id}` endpoint.
- **Goods Receipt / Purchase Return** (Purchase module): a future Purchase sprint could add an optional
  `BinId` per line (put-away location for a Receipt, or return-to location for a Purchase Return),
  validated the same way.

None of the above are implemented by this sprint - Warehouse Management ships standalone, exactly as
Attachment Foundation (Phase 3.5) and Inventory Stock Ledger Foundation (Phase 4.5) each did ahead of their
own real consumers.

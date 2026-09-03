# Warehouse Module

Follows the Customer module's reference architecture (see `src/Modules/MasterData/Customer/README.md` for the full shape).

## What's different from Customer (and why)

- **`WarehouseZone` replaces Address/Contact** as the owned child collection — a lightweight nod to sub-warehouse zoning (docs/product/MODULES.md lists Bin Location/Dock under the separate Warehouse Management module) without taking on full WMS scope in Master Data. Unique per warehouse by `Code`.
- **`IsDefault` with a cross-aggregate invariant**: only one Warehouse can be the default per Company. `SetDefaultWarehouseCommand` loads both the target and the current default (same aggregate type, different instances) and updates both within a single `IUnitOfWork.SaveChangesAsync` call — one transaction, not a distributed one, since both rows belong to the same module/DbContext. This is different from Customer/Supplier/Product, which never touch a second instance of their own aggregate.
- **`Deactivate` has an extra guard**: the default warehouse cannot be deactivated (`WAREHOUSE_IS_DEFAULT`) — a new default must be assigned first. Neither Customer nor Supplier nor Product has an equivalent "can't remove the thing everything depends on" rule.
- **Embedded single address, not a collection**: unlike Customer/Supplier (multiple addresses, one primary per type), a Warehouse has exactly one physical location, so `Line1`/`City`/`PostalCode`/`CountryCode` are plain scalar properties on the aggregate itself rather than an owned child collection.

## Known deviations / deferred items

- No specification file exists for Warehouse (same gap as every other Phase 2 module).
- `WarehouseType` (Main/Branch/Virtual/Transit) is a minimal classification; docs/product/MODULES.md's full Warehouse Management module (Picking/Packing/Dock/Bin Location/Wave Picking/RF Device) is explicitly out of scope — Warehouse here is Master Data only (the "where is it" reference record), not the operational WMS.
- Not yet implemented: RemoveZone, capacity/dimensions, Frontend, Dashboard, Reports, Excel/CSV import-export.

## Self-review (Definition of Done)

- Architecture/Database/Security: identical pattern to Customer — `master` schema, unique `(CompanyId, Code)` and `(WarehouseId, ZoneCode)`, soft delete via query filter, `[Authorize(Policy = "Warehouse.*")]` on every endpoint.
- Testing: 7 unit tests (lifecycle, default-warehouse invariants, zone duplication) + 3 integration tests (SQLite-backed round-trip, default-warehouse query, soft-delete filter). All pass.
- Migration: `InitialCreate` generated (Warehouse, WarehouseZone tables under the `master` schema).
- No TODO/FIXME/stub left in source.

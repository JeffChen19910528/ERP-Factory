# Product Module

Follows the Customer module's reference architecture (see `src/Modules/MasterData/Customer/README.md` for the full shape).

## What's different from Customer (and why)

- **One child collection instead of two**: `ProductAlternateCode` (Barcode/SupplierSku/Alias) replaces Address/Contact — a Product doesn't have addresses or contacts, but it commonly has multiple identifiers (a barcode, a supplier's own SKU, an internal alias), which is the same "owned collection with a Type discriminator" shape as Customer's Address/Contact.
- **Independent capability flags instead of a linear status-adjacent field**: `IsSaleable`, `IsPurchasable`, `TrackInventory` are plain booleans, not part of the `Status` enum. This is deliberate, not an accidental violation of docs/standards/database-standard.md's "never use multiple Boolean flags" — that rule targets using booleans as a substitute for a *state machine* (e.g. `IsActive` + `IsBlocked` + `IsArchived` instead of one `Status` enum). These three flags are orthogonal capabilities that combine freely (a Service product can be saleable and non-purchasable, in-stock or not tracked) and don't represent mutually exclusive states, so a single enum can't cleanly express them. `Status` itself remains a proper enum (`Draft/Active/Discontinued/Archived`).
- **Lifecycle terminology**: `Discontinue`/`Archive` instead of `Deactivate`/`Archive` — "Discontinued" is the standard ERP term for a product no longer sold/bought, matching `Active → Discontinued → Archived` with `Discontinued → Active` (Reactivate via `Activate()`) allowed, same shape as Customer's `Active → Inactive → Archived`.
- **No Block/Unblock** — a product doesn't get "blocked" the way a customer/supplier does; the closest equivalent (temporarily unsaleable) is covered by `SetSaleable(false)`.

## Known deviations / deferred items

- **CategoryId and UnitOfMeasureId are unvalidated opaque Guids.** docs/product/MODULES.md lists Product Category, Brand, and Unit as separate Master Data modules, but the user's Phase 2 instruction named exactly 7 modules (Customer, Supplier, Product, Warehouse, Currency, Tax, Price List) — Category/Brand/Unit are out of scope. Add existence validation once/if those modules are built.
- No specification file exists for Product (same gap as every other Phase 2 module).
- Not yet implemented: RemoveAlternateCode, BOM/kit composition, multi-warehouse stock fields (that's Inventory module territory, Phase 5), Frontend, Dashboard, Reports, Excel/CSV import-export.

## Self-review (Definition of Done)

- Architecture/Database/Security: identical pattern to Customer — `master` schema, unique `(CompanyId, Code)`, soft delete via query filter, `[Authorize(Policy = "Product.*")]` on every endpoint.
- Testing: 9 unit tests (lifecycle, business rules, capability flags, duplicate alternate-code rejection) + 3 integration tests (SQLite-backed round-trip, company-scoped uniqueness, soft-delete filter). All pass.
- Migration: `InitialCreate` generated (Product, ProductAlternateCode tables under the `master` schema).
- No TODO/FIXME/stub left in source.

# PriceList Module

Follows the Customer module's reference architecture (see `src/Modules/MasterData/Customer/README.md` for the full shape). This is the last of the 7 Phase 2 Master Data modules.

## What's different from Customer (and why)

- **`PriceListItem` keys on `(ProductId, MinQuantity)`, not a single Type discriminator** — quantity-break pricing (sales-domain-knowledge.md Pricing Strategy) means the same Product can legitimately appear multiple times on one list at different price points, one per minimum-quantity threshold. `AddItem` rejects an exact `(ProductId, MinQuantity)` duplicate; `GetPrice(productId, quantity)` returns the highest threshold at or below the requested quantity — the same "most specific match wins" shape as Tax's effective-date-range lookup, but keyed on quantity instead of date.
- **`PriceListType` (Sales/Purchase)** — docs/product/MODULES.md lists Price List under both Sales (Customer Pricing) and Purchase; one aggregate covers both, distinguished by this field, rather than two separate modules.
- **`EffectiveFrom`/`EffectiveTo` date range on the list itself**, plus `IsUsable(asOf)` combining the range with `Status == Active` — closer to Tax's range-based validity than Customer's simple status check.
- **Two opaque cross-module references per item**: `CurrencyId` (list-level) and `ProductId` (item-level), both unvalidated Guids for the same reason as every other module's forward references — Currency and Product are separate modules built earlier in this same phase, but no HTTP-based existence check has been wired up yet (see Known deviations).

## Known deviations / deferred items

- No specification file exists for PriceList (same gap as every other Phase 2 module).
- `CurrencyId`/`ProductId` are not validated for existence — unlike Identity→Permission's HTTP-based cross-module check from Phase 1, none of the 7 Master Data modules call each other's APIs yet. This is consistent within Phase 2 (Customer's `PreferredCurrencyId`, Supplier's `PreferredTaxProfileId`, etc. are all equally unvalidated) but is a real gap worth closing before Sales/Purchase (Phase 3+) start relying on this data being correct.
- Not yet implemented: RemoveItem, customer-specific/tiered pricing beyond quantity breaks, promotional/discount stacking (docs/rules/sales/discount.rule.md's Rule Engine is explicitly separate machinery, not this module), Frontend, Dashboard, Reports, Excel/CSV import-export.

## Self-review (Definition of Done)

- Architecture/Database/Security: identical pattern to Customer — `master` schema, unique `(CompanyId, Code)` and `(PriceListId, ProductId, MinQuantity)`, soft delete via query filter, `[Authorize(Policy = "PriceList.*")]` on write endpoints, plain `[Authorize]` on the cross-module price-resolution read (mirrors Currency's `/exchange-rate` and Tax's `/rate` endpoints).
- Testing: 8 unit tests (lifecycle, effective-range validation, quantity-break resolution, duplicate-item rejection) + 3 integration tests (SQLite-backed round-trip, company-scoped uniqueness, soft-delete filter). All pass.
- Migration: `InitialCreate` generated (PriceList, PriceListItem tables under the `master` schema).
- No TODO/FIXME/stub left in source.

---

## Phase 2 complete

All 7 Master Data modules (Customer, Supplier, Product, Warehouse, Currency, Tax, PriceList) are built following the architecture Customer established. See each module's own README for its specific deviations from the reference shape and what's deferred.

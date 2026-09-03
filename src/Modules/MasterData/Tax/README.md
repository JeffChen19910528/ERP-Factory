# Tax Module

Follows the Customer module's reference architecture (see `src/Modules/MasterData/Customer/README.md` for the full shape). The aggregate is named `TaxProfile`, not `Tax` — so unlike every other Phase 2 module, this one **does not** hit the root-namespace/class-name collision documented in Customer/Supplier/Product/Warehouse/Currency's READMEs, and needs no `global::` alias workaround.

## What's different from Customer (and why)

- **`TaxRate` is append-only with an effective/expiry range**, not a single point-in-time date like Currency's `CurrencyExchangeRate`. `AddRate` still rejects a duplicate `EffectiveDate` (`TAX_RATE_IMMUTABLE`) and additionally rejects an expiry before its own effective date (`TAX_RATE_EXPIRY_BEFORE_EFFECTIVE`). `GetRateAsOf(date)` only returns a rate whose range actually covers that date — a rate that has expired returns nothing, unlike Currency's open-ended "most recent rate" lookup.
- **`TaxType`** (Vat/Gst/SalesTax/WithholdingTax/ImportTax/ExportTax) replaces Currency's decimal-places/symbol fields — the classification docs/knowledge/finance/accounting-principles.md's "Tax" section names.
- **Company-owned, not Tenant-owned** (unlike Currency) — tax jurisdiction and registration genuinely differ per legal entity, matching Customer/Supplier/Product/Warehouse.

## Known deviations / deferred items

- No specification file exists for Tax (same gap as every other Phase 2 module).
- Tax calculation/application logic (compound taxes, tax-inclusive vs. exclusive pricing, multi-tax stacking) is out of scope — this module is the master-data catalog of rates only; accounting-principles.md is explicit that actual posting belongs to Finance (Phase 4+).
- Not yet implemented: Frontend, Dashboard, Reports, Excel/CSV import-export.

## Self-review (Definition of Done)

- Architecture/Database/Security: identical pattern to Customer — `master` schema, unique `(CompanyId, Code)` and `(TaxProfileId, EffectiveDate)`, soft delete via query filter, `[Authorize(Policy = "Tax.*")]` on write endpoints, plain `[Authorize]` on the cross-module rate-resolution read (mirrors Currency's `/exchange-rate` endpoint).
- Testing: 7 unit tests (lifecycle, rate validation, effective/expiry range lookup) + 3 integration tests (SQLite-backed round-trip, company-scoped uniqueness, soft-delete filter). All pass.
- Migration: `InitialCreate` generated (TaxProfile, TaxRate tables under the `master` schema).
- No TODO/FIXME/stub left in source.

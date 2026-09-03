# Currency Module

Follows the Customer module's reference architecture (see `src/Modules/MasterData/Customer/README.md` for the full shape), with one structural difference explained below.

## What's different from Customer (and why)

- **`TenantOwnedAggregateRoot`, not `CompanyOwnedAggregateRoot`.** Every other Phase 2 module (Customer, Supplier, Product, Warehouse) is owned by a Company, because those entities genuinely differ per legal entity. Currency codes and their exchange-rate history are shared across every Company within a Tenant — Company.md's `CurrencyId` is a per-Company *choice* of base currency, not a per-Company *definition* of the currency itself. This is the first Master Data module to make that distinction explicit.
- **`CurrencyExchangeRate` is append-only, not upsert.** `AddExchangeRate` throws `CURRENCY_EXCHANGE_RATE_IMMUTABLE` if a rate already exists for that exact effective date — docs/knowledge/finance/accounting-principles.md is explicit: "Never overwrite historical rate." `GetRateAsOf(date)` returns the most recent rate on or before a given date, which is how a rate gets "frozen" for a transaction (sales-domain-knowledge.md: "Exchange Rate frozen after approval").
- **A public cross-module read is included from day one**: `GET /api/v1/master/currencies/{id}/exchange-rate?asOfDate=...` — Sales/Purchase/Finance will call this once they exist (Phase 3+), the same pattern as Identity calling Permission's `/resolve` endpoint in Phase 1.

## Known deviations / deferred items

- No specification file exists for Currency (same gap as every other Phase 2 module).
- No "base currency" concept lives here — which Currency a Company treats as its base/reporting currency is Company.md's `CurrencyId` field (Organization module, Phase 1), not something Currency itself tracks.
- Not yet implemented: bulk/scheduled rate import from an external FX provider, Frontend, Dashboard, Reports, Excel/CSV import-export.

## Self-review (Definition of Done)

- Architecture/Security: identical pattern to Customer except tenant-scoped instead of company-scoped; `[Authorize(Policy = "Currency.*")]` on every write endpoint, plain `[Authorize]` on the cross-module rate-resolution read (any authenticated caller may resolve a rate, mirroring Permission's `/resolve`).
- Database: `master` schema, unique `(TenantId, Code)` and `(CurrencyId, EffectiveDate)`, soft delete via query filter, RowVersion nullable at the DB level for the cross-provider reason documented in the Identity module. Rate stored as `decimal(18,8)` per docs/standards/database-standard.md's "Exchange Rate: decimal(18,8)".
- Testing: 9 unit tests (lifecycle, code/decimal-place validation, exchange-rate immutability, as-of lookup) + 3 integration tests (SQLite-backed round-trip, tenant-scoped uniqueness, soft-delete filter). All pass.
- Migration: `InitialCreate` generated (Currency, CurrencyExchangeRate tables under the `master` schema).
- No TODO/FIXME/stub left in source.

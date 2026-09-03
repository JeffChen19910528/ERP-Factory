# Supplier Module

Follows the Customer module's reference architecture exactly (see `src/Modules/MasterData/Customer/README.md` for the full shape every Master Data module copies).

## What's different from Customer (and why)

Supplier is the AP side of the relationship — the business owes the supplier, not the other way around — so the credit-side fields don't apply as-is:

| Customer | Supplier | Why |
|---|---|---|
| `CreditLimit` | *(none)* | We don't extend credit to our suppliers |
| `CreditRating` | `SupplierRating` (Unrated/Low/Medium/High) | Vendor performance rating (docs/product/MODULES.md "Vendor Evaluation"), not a risk-of-default rating |
| `CustomerCategory` (Standard/VIP/Government/...) | `SupplierCategory` (Standard/Preferred/Strategic/Blacklisted) | Sourcing classification, not a sales-discount classification |
| `PreferredWarehouseId` | *(none)* | Receiving-warehouse choice is a Purchase-module decision, not master data |
| *(none)* | `PaymentTermDays` | The AP-side equivalent of a payment agreement — how many days we have to pay this supplier |

Everything else — `SupplierAddress`/`SupplierContact` child entities, the `Draft → Active ⇄ Blocked`, `Active → Inactive → Archived` lifecycle, `Block` requiring a reason, company-scoped unique `Code`, the `global::` type-alias convention for the namespace/class-name collision — is identical to Customer by design.

## Known deviations / deferred items

- Same specification gap as Customer: no `docs/specifications/core/Supplier.md` exists; modeled from `docs/product/MODULES.md`'s Purchase/Master-Data sections and the same reasoning applied to Customer.
- `PreferredCurrencyId`/`PreferredTaxProfileId` are unvalidated opaque Guids for the same reason as Customer — Currency and Tax are built later in this phase.
- Not yet implemented: RemoveAddress/RemoveContact, vendor evaluation scorecards beyond the single `Rating` enum, Frontend, Dashboard, Reports, Excel/CSV import-export.

## Self-review (Definition of Done)

- Architecture/Database/Security: identical pattern to Customer — `master` schema, unique `(CompanyId, Code)`, soft delete via query filter, `[Authorize(Policy = "Supplier.*")]` on every endpoint.
- Testing: 9 unit tests (full lifecycle + business rules) + 3 integration tests (SQLite-backed round-trip, company-scoped uniqueness, soft-delete filter). All pass.
- Migration: `InitialCreate` generated (Supplier, SupplierAddress, SupplierContact tables under the `master` schema).
- No TODO/FIXME/stub left in source.

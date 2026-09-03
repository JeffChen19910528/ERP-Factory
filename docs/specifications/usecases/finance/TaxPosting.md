# Tax Posting

## Business Summary

Tax Posting turns tax already calculated against the existing Tax master data (`TaxProfile`/`TaxRate`) into a
real accounting posting, on top of the existing Finance posting infrastructure (Voucher/Journal/General
Ledger/Financial Closing). It never duplicates Tax master data (no new rate catalog, no new tax-type
taxonomy) and never creates a second posting engine - every real balance mutation still happens exclusively
through the pre-existing `CreateVoucherCommand`/`VoucherPostingService.PostAsync` pipeline, identical to every
prior Phase 7 Finance sprint (Exchange Difference, Depreciation, Fixed Asset, Budget, Financial Closing, ...).

Input Tax (tax paid on a Supplier Invoice, reclaimable) is posted to a configured tax-receivable Account.
Output Tax (tax charged on a Customer Invoice, owed) is posted to a configured tax-payable Account. Periodic
Tax Settlement nets the two together for one Tax Profile in one Fiscal Period and clears both accumulated
Accounts through one consolidated Voucher.

## What Already Exists — Verified, Not Rebuilt

- **Tax master data** (`src/Modules/MasterData/Tax`): `TaxProfile`/`TaxRate` - the rate catalog. `GetRateAsOf`
  is the public cross-module read this feature consumes, exactly as `SalesOrderLine.ApplyTax` already does.
  `TaxProfile`/`TaxRate` carry **no** GL account fields - Tax Posting supplies its own routing
  (`TaxAccountMapping`).
- **Voucher/Journal/General Ledger** (`src/Modules/Finance/.../Vouchers`, `JournalEntries`, `LedgerBalances`):
  the only path any Finance feature ever creates a real posting through.
- **Financial Closing** (`FiscalPeriod`/`FiscalYear`): "Tax Period" is not a new concept - every Fiscal Period
  reference in this feature IS the existing `FiscalPeriod`. `FiscalPeriodResolution.RequireOpenAsync` is
  reused verbatim.
- **Accounts Payable / Accounts Receivable** (`SupplierInvoice`/`CustomerInvoice`): existing Approve lifecycle
  and `SupplierInvoiceApproved`/`CustomerInvoiceApproved` domain events. Their Lines previously carried no tax
  fields at all (unlike `SalesOrderLine`/`PurchaseOrderLine`) - this sprint adds the minimal, additive,
  optional `TaxProfileId` needed to close that integration gap; it is not a new business transaction type.

## Objectives

- Post Input/Output Tax derived from an approved AP/AR source document, automatically, idempotently.
- Support manual Tax Adjustment (explicitly auditable, linked to the original posting) and Reversal.
- Support periodic Tax Settlement (net Input vs Output for one Tax Profile/Period).
- Never bypass closed-period protection, company isolation, or permission enforcement.

## Domain Model — Aggregates

### `TaxAccountMapping` (Company-owned)

Finance-owned configuration only - maps an existing `TaxProfileId` + `TaxDirection` (`Input`/`Output`) to an
existing Chart-of-Accounts `AccountId`. Unique per (Company, TaxProfile, Direction). `IsActive` toggle.

### `TaxPosting` (Company-owned)

One accounting posting per source transaction. `Direction`, `SourceReferenceType`/`SourceReferenceId` (e.g.
`"Finance.SupplierInvoice"` + the Invoice Line's own Id), `TaxProfileId`, `TaxRate`/`TaxableAmount`/
`TaxAmount` (all snapshotted at calculation time - never re-read live from Tax master data once Created),
`CurrencyId` (nullable - AP/AR invoices in this platform carry no currency, a pre-existing, documented
limitation), `FiscalPeriodId`, `TaxAccountId` (resolved from `TaxAccountMapping`, snapshotted). `Status`:
`Draft` → `Posted`/`Skipped` (exemption); `Posted` → `Reversed`. `AdjustmentOfTaxPostingId`/`AdjustmentReason`
link an adjustment back to the posting it adjusts. `TaxSettlementId` (nullable, set only while Posted) guards
against double-settling.

### `TaxSettlement` (Company-owned)

The periodic net settlement of accumulated Input Tax against Output Tax for one Tax Profile in one Fiscal
Period. Aggregates every still-unclaimed Posted `TaxPosting` for that scope. `NetAmount` = `TotalOutputTax` −
`TotalInputTax` (positive = payable, negative = refundable). `Status`: `Draft` → `Settled` → `Reversed`.
`IncludedTaxPostingIdsCsv` mirrors `RevaluationRun.ScopeAccountIdsCsv`'s own documented comma-joined-string
deviation - this codebase has no existing list-of-ids column convention.

### `TaxPostingCalculationService` (Domain-hosted static service)

Pure, deterministic, zero-infrastructure - the identical documented deviation
`ExchangeDifferenceCalculationService`/`DepreciationCalculationService` already established, since
`ERP.Modules.Finance.Domain` has no `ProjectReference` to `ERP.Modules.Finance.Application`.

- `ComputeTaxAmount(taxableAmount, rate)` = `Round(taxableAmount × rate / 100)`. Rate convention: a percentage
  (10 means 10%), matching Sales' own established convention for consuming the Tax module's rate.
- `IsExempt(taxProfileId, taxableAmount, rate)` - true when no Tax Profile, a non-positive taxable amount, or
  a zero resolved rate. A Skip is recorded for audit; no zero-amount posting line is ever fabricated.
- `BuildPostingDirection(direction, taxAmount)` - the always-balanced four-amount Debit/Credit pair. Input Tax
  debits the tax-receivable Account against a credit to the contra side; Output Tax credits the tax-payable
  Account against a debit to the contra side.

## Contra Account — the one real accounting decision here

A Tax Posting's contra side is **the source document Line's own Account** (its Expense/Revenue Account,
already posted at tax-inclusive Amount by AP/AR's own existing Voucher), never the Invoice's own
Payable/Receivable Account. Tax Posting reclassifies the tax portion out of that Account into the configured
Tax Account - it does not touch AP/AR's own Payable/Receivable posting at all.

## Lifecycle

1. **Preview** (`PreviewTaxPostingQuery`, read-only) - resolves the rate via `ITaxProfileService`, computes
   the Tax Amount and Skip/Post outcome, reports whether the source transaction is already Posted. No
   persistence, no Voucher.
2. **Post** (`PostTaxPostingCommand`) - idempotent: a retried call for the same
   `(SourceReferenceType, SourceReferenceId)` short-circuits to the already-Posted row. Persists a Draft, then
   either Skips (exemption) or Posts through `TaxPostingPostingService` (Voucher/Journal pipeline).
3. **AP/AR automatic trigger** - `SupplierInvoiceApprovedTaxPostingHandler`/
   `CustomerInvoiceApprovedTaxPostingHandler` react to `DomainEventNotification<...InvoiceApproved>` and call
   `PostTaxPostingCommand` once per taxed Line, using the Line's own Id as `SourceReferenceId`.
4. **Adjust** (`AdjustTaxPostingCommand`) - creates a new, linked `TaxPosting` (never mutates the original),
   requires a reason, posts through the identical pipeline. A negative amount reverses the Debit/Credit sides.
5. **Reverse** (`ReverseTaxPostingCommand`) - Posted → Reversed, through the pre-existing
   `ReverseVoucherCommand`; clears `PostedIdempotencyKey`.
6. **Settlement**: `CreateTaxSettlementCommand` aggregates unsettled Posted postings into a Draft and claims
   them (`TaxSettlementId` set); `SettleTaxSettlementCommand` posts one consolidated clearing Voucher;
   `ReverseTaxSettlementCommand` reverses it and releases every included posting's claim.

## Idempotency — a real database guarantee

`TaxPosting.PostedIdempotencyKey` = `"{SourceReferenceType}|{SourceReferenceId}"`, NULL unless Posted, cleared
only by an explicit Reversal. Backed by a filtered unique index,
`UX_TaxPosting_Company_PostedIdempotencyKey` on `(CompanyId, PostedIdempotencyKey) WHERE PostedIdempotencyKey
IS NOT NULL` - the identical single-column design `UX_RevaluationResult_Company_PostedIdempotencyKey` already
established. The Application-layer pre-check in `PostTaxPostingCommandHandler` handles the ordinary retried
case; the index is the real backstop for a genuine concurrent race.

## Business Rules

1. Tax Posting must use the existing Voucher/Journal posting pipeline - never a direct `LedgerBalance`
   mutation, never a second posting engine.
2. Input Tax posts to the configured tax-receivable Account; Output Tax to the configured tax-payable Account
   - resolved from `TaxAccountMapping`, never hardcoded.
3. A Tax Adjustment must be a new, explicitly auditable posting, never a mutation of the original.
4. A Tax Reversal must use the established Voucher reversal mechanism.
5. Closed Fiscal Periods reject Tax Posting/Adjustment/Settlement - re-checked at create/adjust/settle time.
6. The same source transaction must never generate duplicate Tax Postings (Idempotency).
7. A `TaxPosting` already claimed by a `TaxSettlement` cannot be reversed directly - the Settlement must be
   reversed first.
8. Company isolation: every by-id load path re-validates ownership, surfacing a mismatch as 404, never a 403
   (no IDOR).

## API

- `TaxAccountMappingsController` (`/api/v1/finance/tax-account-mappings`): `POST`, `GET` (search), `GET /{id}`,
  `PUT /{id}`, `PATCH /{id}/activate`, `PATCH /{id}/deactivate`.
- `TaxPostingsController` (`/api/v1/finance/tax-postings`): `POST /preview`, `POST`, `GET` (history, filter by
  status/direction/period/source), `GET /{id}`, `POST /{id}/adjust`, `POST /{id}/reverse`,
  `GET /api/v1/finance/tax-period-status`.
- `TaxSettlementsController` (`/api/v1/finance/tax-settlements`): `POST /preview`, `POST`, `GET /{id}`,
  `POST /{id}/settle`, `POST /{id}/reverse`, `GET /api/v1/finance/tax-settlement-status`.

## Permission Matrix

| Permission | Grants |
|---|---|
| `Finance.TaxAccountMapping.Create` | Create a mapping |
| `Finance.TaxAccountMapping.Read` | View/search mappings |
| `Finance.TaxAccountMapping.Update` | Update/activate/deactivate a mapping |
| `Finance.TaxPosting.Preview` | Preview (no side effects) |
| `Finance.TaxPosting.Post` | Post a Tax Posting |
| `Finance.TaxPosting.Read` | View/search Tax Postings, Tax Period Status |
| `Finance.TaxPosting.Adjust` | Create a Tax Adjustment |
| `Finance.TaxPosting.Reverse` | Reverse a Posted Tax Posting |
| `Finance.TaxSettlement.Create` | Preview/Create a Tax Settlement |
| `Finance.TaxSettlement.Read` | View a Tax Settlement, Tax Settlement Status |
| `Finance.TaxSettlement.Settle` | Settle a Draft Tax Settlement |
| `Finance.TaxSettlement.Reverse` | Reverse a Settled Tax Settlement |

## Known Limitations (accepted, documented, not fixed this sprint)

- `PostTaxPostingCommandHandler` has no Application-layer translated retry on the rare concurrent-duplicate-
  Post race - the losing `SaveChangesAsync` surfaces a raw database exception, the same accepted approach
  `CreateRevaluationRunCommandHandler` already established. The persisted state is never inconsistent (the
  unique index is the real backstop); only the losing caller's error message is unrefined.
- Tax Settlement's clearing-account design (one caller-supplied Account nets the Input-vs-Output difference,
  rather than two separately configured payable/refundable clearing Accounts) is a reasonable default that has
  not been reviewed against real-world VAT/GST return presentation requirements.
- AP/AR invoices carry no currency in this platform (a pre-existing limitation, not introduced here) - a Tax
  Posting sourced from one carries `CurrencyId = null`.

## Out of Scope (this sprint)

- Tax Exemption Certificate management, multi-jurisdiction tax rate stacking.
- Financial Dashboard, Financial Reports.

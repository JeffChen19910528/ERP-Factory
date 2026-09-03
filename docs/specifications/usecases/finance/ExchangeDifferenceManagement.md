# Exchange Difference Management

Module: Finance
Phase: 7
Status: Implemented (2026-08-29)
Specification Version: 1.0

Foreign Currency Revaluation and realized/unrealized exchange difference recognition — Phase 7's thirteenth
sprint, and the last remaining *transactional* Finance capability before Tax posting, the Financial Dashboard
and Financial Reports (all three explicitly out of scope here).

This sprint follows the exact architectural boundary every prior Phase 7 sprint has now applied twelve times
running: **Exchange Difference owns the revaluation document and its approval; Voucher owns the accounting
document; Journal owns the accounting entry; Ledger owns the balance.** Exchange Difference never creates a
Journal Entry, never mutates a `LedgerBalance`, and never defines a second Voucher engine. It posts
exclusively through the pre-existing `CreateVoucherCommand` / `VoucherPostingService` pipeline, and reverses
exclusively through the pre-existing `ReverseVoucherCommand`.

---

## Business Summary

A company that transacts in more than one currency carries balances whose value in the company's own
reporting (functional) currency moves whenever the exchange rate moves, even when nothing about the
underlying balance changes. Two distinct accounting facts arise:

- **Unrealized exchange difference** — at a reporting date (typically a period end), every monetary balance
  still *held* in a foreign currency is restated at the closing rate. The difference between the balance's
  previously-carried functional value and its newly-restated functional value is an unrealized exchange gain
  or loss. It is a real posting, but it describes a balance that has not yet been settled.
- **Realized exchange difference** — when a foreign-currency balance is actually *settled* (a foreign-currency
  supplier invoice is paid, a foreign-currency customer collection lands in the bank), the rate at settlement
  differs from the rate at which the item was originally booked. That difference is realized: it is locked in
  and will never reverse.

Without this capability, a multi-currency company's General Ledger silently drifts: the functional-currency
balances of its foreign-currency accounts are frozen at whatever rate happened to apply when each posting was
made, and no financial statement produced from that ledger is defensible. This sprint closes that gap for
this platform, and closes the two gaps that Cash Management's and Bank Management's own specifications
explicitly deferred to "Exchange Difference remains its own separate, still-future Phase 7 roadmap line".

---

## Objectives

1. Give Finance a **Revaluation Run** — a previewable, approvable, postable, reversible document that restates
   a defined scope of foreign-currency balances at a rate as of a revaluation date, and recognizes the
   resulting exchange gain or loss through the existing Voucher pipeline.
2. Make the calculation itself a **pure, deterministic, independently unit-testable function** — no MediatR,
   no EF Core, no repository — mirroring `DepreciationCalculationService`, so the arithmetic (conversion,
   rounding, gain/loss classification, debit/credit direction by `AccountGroup`) can be proved correct in
   isolation from any infrastructure.
3. Consume the **existing Currency module** for every exchange rate. This sprint defines no exchange-rate
   master data, no rate table, no rate-import job — only a read port over the Currency module's already-public
   `GET /api/v1/master/currencies/{id}/exchange-rate?asOfDate=` endpoint.
4. Respect the **existing Chart of Accounts**. Exchange Gain and Exchange Loss are ordinary `Account` rows
   selected per Run and validated (Company-owned, `Active`, `IsPostingAllowed`) exactly the way every other
   Finance posting validates its target accounts. No new account master data, no new account type.
5. Make revaluation **idempotent at the database level** — the same Account in the same Fiscal Period cannot
   be revalued twice, and the same settlement cannot have realized FX recognized twice, enforced by a real
   unique index, not merely an application-layer pre-check. (This is the explicit lesson the Depreciation and
   Financial Closing sprints' own QA/security passes both learned and applied.)
6. Make every posted revaluation **immutable and reversible** — a posted `RevaluationResult` is never edited,
   and a posted Run is undone only by an explicit Reversal that creates a real reversing Voucher.
7. Reject postings into **closed periods**, reusing Financial Closing's existing `FiscalPeriodResolution`
   guard rather than a second, parallel period check.

---

## Stakeholders

| Stakeholder | Interest |
|---|---|
| Chief Financial Officer | Defensible functional-currency financial statements; visibility of FX exposure |
| Financial Controller | Owns the period-end revaluation step; approves Runs; owns the exchange difference accounts |
| General Accountant | Prepares and previews Runs; investigates individual account results |
| Treasury / Cash Manager | Monitors currency exposure across Cash and Bank accounts |
| Internal / External Auditor | Requires an immutable, fully-attributed revaluation history and a real reversal trail |
| Tax Accountant | Realized vs unrealized split drives deductibility in most jurisdictions |
| System Administrator | Configures the Finance permissions and the Workflow definition backing Run approval |

---

## Actors

| Actor | Responsibility |
|---|---|
| General Accountant | Previews a Revaluation Run, creates the Draft, submits it for approval |
| Financial Controller | Approves or rejects a Run through the Workflow module; initiates a Reversal |
| Workflow module | The only path to `Posted` / `Rejected` — announces `ApprovalOutcomeAnnounced`, which this module reacts to |
| Currency module | Sole source of every exchange rate (`GetRateAsOf`), read-only, over its own public REST API |
| Voucher / Journal / Ledger (Finance) | The exclusive accounting posting pipeline; unchanged by this sprint |
| Audit module | Records every Create / Submit / Reverse via the existing `IAuditableCommand` pipeline |
| System (background) | None. This sprint introduces no scheduled job; a Run is always human-initiated |

---

## Preconditions

- A Fiscal Year exists and the target Fiscal Period's `Status` is `Open` (`FiscalPeriodResolution`).
- The Chart of Accounts contains at least one Account carrying a non-null `CurrencyId` (a
  foreign-currency-denominated account, per `ChartOfAccounts.md` Business Rule 8), or — for the realized path —
  at least one Cash/Bank Account carrying a non-null `CurrencyId`.
- An Exchange Gain Account and an Exchange Loss Account exist in the Chart of Accounts, both `Active` and
  `IsPostingAllowed`. They are selected per Run, not configured globally.
- The Currency module holds at least one `CurrencyExchangeRate` effective on or before the revaluation date
  for every currency in scope.
- A Workflow definition of document type `RevaluationRunApproval` is configured (identical shape to
  `DepreciationRunApproval`).

---

## What Already Exists — Verified, Not Rebuilt

Verified by direct inspection of the repository before any code was written:

| Capability | Where it already lives | How this sprint uses it |
|---|---|---|
| Currency + exchange-rate history + `GetRateAsOf` | `ERP.Modules.Currency.Domain.Currencies.Currency`, exposed as `GET /api/v1/master/currencies/{id}/exchange-rate` | Read-only, over HTTP, via a new Finance-local `IExchangeRateService` port |
| Currency existence/active validation | Finance's own existing `ICurrencyValidationService` / `HttpCurrencyValidationService` | Reused unchanged for scope-currency validation |
| Chart of Accounts, `AccountGroup`, `IsPostingAllowed`, `Status` | `ERP.Modules.Finance.Domain.Accounts.Account` | Exchange Gain/Loss account validation; posting direction by `AccountGroup` |
| Foreign-currency account designation | `Account.CurrencyId` (nullable; unset = functional currency) | The definition of "in scope for unrealized revaluation" |
| Period balances | `LedgerBalance` (`GetByFiscalPeriodAsync`) | The source of every foreign-currency balance snapshot — read-only, never mutated |
| Voucher creation + posting | `CreateVoucherCommand`, `VoucherPostingService.PostAsync` | The **only** way this module ever creates an accounting posting |
| Voucher reversal | `ReverseVoucherCommand` | The **only** way this module ever undoes an accounting posting |
| Closed-period guard | `FiscalPeriodResolution.RequireOpenAsync` | Reused verbatim at Create, at Post, and at Reverse |
| Workflow approval | Finance-local `IWorkflowService` + shared `ApprovalOutcomeAnnounced` | Run approval, identical to `DepreciationRun` |
| Company isolation | `CompanyOwnedAggregateRoot.EnsureBelongsToCompany` + `ICurrentUserContext.RequireCompanyId` | Applied on every command and query |
| Audit | `IAuditableCommand` + the shared `AuditBehavior` pipeline | Create / Submit / Reverse |
| Cash / Bank foreign-currency accounts | `CashAccount.CurrencyId`, `BankAccount.CurrencyId`, `LinkedGlAccountId` | The realized-FX settlement source |
| Company-scoped document numbering | `AssetNumberGenerator` / `DepreciationRunNumberGenerator` pattern | A new `RevaluationRunNumberGenerator`, same Serializable-transaction shape |

---

## The Functional-Currency Model This Platform Actually Has — read this before the Domain Model

This platform has **no dual-amount ledger**. `JournalEntryLine` / `VoucherLine` carry a single
`DebitAmount`/`CreditAmount` plus a nullable `CurrencyId`; there is no separate "transaction amount" and
"functional amount" pair, and `LedgerBalance` stores one `ClosingBalance` per (Account, FiscalPeriod).
`Organization.Company` carries no functional/base-currency field either — `ChartOfAccounts.md` Business Rule 8
records this and defines the convention this sprint inherits: **an Account whose `CurrencyId` is unset is
denominated in the functional currency; an Account whose `CurrencyId` is set is denominated in that foreign
currency, and its stored balance is the foreign-currency amount.**

Two consequences follow, and both are load-bearing:

1. **The foreign-currency balance is `LedgerBalance.ClosingBalance` of a `CurrencyId`-bearing Account** —
   read as-is, no derivation, no reconstruction from history.
2. **The "previously-carried" rate must be sourced explicitly**, because no per-posting historical rate is
   stored anywhere. This sprint resolves it deterministically and records it on every result row
   (`PreviousRate`), in this fixed order:
   - the `RevaluationRate` of the most recent **Posted, not-Reversed** `RevaluationResult` for the same
     (Company, Account, Currency) — i.e. the rate this account was last carried at; otherwise
   - the Currency's rate as of the **target Fiscal Period's `StartDate`** — the opening-rate baseline for an
     account never revalued before.

   Both branches use the Currency module's own `GetRateAsOf` semantics (most recent rate effective on or
   before the date). The resolved `PreviousRate` is **stored on the result row**, so every posting is
   permanently self-explanatory and reproducible without re-querying the rate table.

This is honest rather than ideal: a full multi-currency ledger would carry a transaction-currency amount and a
functional amount on every ledger line, and derive the carrying value without a baseline convention. Building
that would mean restructuring `JournalEntryLine`, `VoucherLine`, `LedgerBalance` and every already-shipped
posting call site in Phase 7 — far out of proportion for this sprint. It is recorded under **Known
Limitations** below, not silently glossed.

---

## Domain Model — Aggregates

### `RevaluationRun` (Company-owned, header + owned `RevaluationResult[]`)

One execution of exchange difference processing. Mirrors `DepreciationRun`'s approvable-document shape
exactly.

| Field | Type | Notes |
|---|---|---|
| `Id` | Guid | |
| `TenantId` / `CompanyId` | Guid | `CompanyOwnedAggregateRoot` |
| `RunNumber` | string(50) | `FXR-{Year}-{Sequence:D6}`, unique per Company |
| `DifferenceType` | enum | `Unrealized` \| `Realized` — immutable after Create |
| `FiscalPeriodId` | Guid | The period the posting lands in |
| `RevaluationDate` | DateOnly | The rate date for unrealized revaluation; also the Voucher posting date |
| `ScopeType` | enum | `AllForeignCurrencyAccounts` \| `Currency` \| `ExplicitAccounts` \| `ExplicitSettlements` |
| `ScopeCurrencyId` | Guid? | Required when `ScopeType == Currency` |
| `ScopeAccountIdsCsv` | string(4000)? | Comma-joined `AccountId` list, only when `ScopeType == ExplicitAccounts` |
| `ExchangeGainAccountId` | Guid | Validated Active + IsPostingAllowed + same Company |
| `ExchangeLossAccountId` | Guid | Same validation; may equal the Gain account (a single "Exchange Difference" account is legitimate) |
| `Status` | enum | `Draft` → `PendingApproval` → `Posted` \| `Rejected`; `Posted` → `Reversed` |
| `WorkflowInstanceId` | Guid? | Set at Submit |
| `VoucherId` | Guid? | Set at Post — a reference only, never a second posting engine |
| `ReversalVoucherId` | Guid? | Set at Reverse |
| `ReversalReason` | string(1000)? | Required at Reverse |
| `RejectionReason` | string(1000)? | Set by the Workflow outcome handler on rejection |
| `Results` | owned collection | `RevaluationResult[]` |
| audit columns | | `CreatedAt/By`, `UpdatedAt/By`, `DeletedAt/By`, `RowVersion` |

`ScopeAccountIdsCsv` follows the **exact same documented deviation** `DepreciationRun.ScopeAssetIdsCsv`
established: this codebase has no existing list-of-ids column convention, and the Depreciation sprint's own
spec explicitly sanctioned a comma-joined string for this case. `ScopeAccountIds` is an `[NotMapped]`
projection.

### `RevaluationResult` (owned entity of `RevaluationRun`, append-only, immutable once Posted)

One row per Account (unrealized) or per settlement (realized) the Run touched — including the ones it
deliberately skipped, so the history is a complete record of what was considered, not only what posted.

| Field | Type | Notes |
|---|---|---|
| `Id` | Guid | `ValueGeneratedNever()` — the owned-collection key bug three prior sprints hit |
| `AccountId` | Guid | The revalued GL Account (for realized: the settlement account's `LinkedGlAccountId`) |
| `CurrencyId` | Guid | The foreign currency |
| `FiscalPeriodId` | Guid | Denormalized from the Run header — the idempotency scope |
| `AccountGroup` | enum | Snapshotted from the Account at preview time; drives posting direction |
| `ForeignCurrencyAmount` | decimal(18,4) | The signed foreign-currency balance / settled amount |
| `PreviousRate` | decimal(18,8) | Resolved per the rule above; stored so the posting is self-explanatory |
| `RevaluationRate` | decimal(18,8) | `GetRateAsOf(CurrencyId, rateDate)` |
| `CarryingFunctionalAmount` | decimal(18,4) | `Round(ForeignCurrencyAmount × PreviousRate)` |
| `RevaluedFunctionalAmount` | decimal(18,4) | `Round(ForeignCurrencyAmount × RevaluationRate)` |
| `ExchangeDifferenceAmount` | decimal(18,4) | `Revalued − Carrying`, signed |
| `DifferenceOutcome` | enum | `Gain` \| `Loss` \| `None` — derived from the amount **and** the `AccountGroup` |
| `Outcome` | enum | `Eligible` \| `Posted` \| `Skipped` \| `Failed` |
| `SkipReason` / `FailureReason` | string(500)? | Mutually exclusive with each other |
| `SettlementSourceType` | enum? | `CashTransaction` \| `BankTransaction` — realized only |
| `SettlementReferenceId` | Guid? | Realized only |
| `VoucherId` | Guid? | Set when the Run posts |
| `PostedIdempotencyKey` | string(200)? | **NULL unless Posted.** See "Idempotency" below |

Once `Outcome == Posted`, no method on `RevaluationResult` mutates any field other than clearing
`PostedIdempotencyKey` during an explicit Reversal. There is no update endpoint, no update command, and no
repository path that reaches a posted result.

### `ForeignCurrencyBalanceSnapshot` (value object)

A pure, non-persisted record — `(AccountId, AccountCode, AccountName, AccountGroup, CurrencyId,
ForeignCurrencyAmount, PreviousRate, RevaluationRate, CarryingFunctionalAmount, RevaluedFunctionalAmount,
ExchangeDifferenceAmount, DifferenceOutcome)` — produced by the preview service and by the read-only Foreign
Currency Balance query. It is the shape both the Preview and the "what is my exposure right now" view are
built from, so the two can never disagree.

---

## Calculation Engine

`ExchangeDifferenceCalculationService` — `public static`, hosted in the **Domain** layer.

> **Documented deviation, identical to `DepreciationCalculationService`'s own:** the natural home for a pure
> calculation service is the Application layer, but `ERP.Modules.Finance.Domain` has no ProjectReference to
> `ERP.Modules.Finance.Application` (Application → Domain, never the reverse). The service has zero
> repository/EF/MediatR dependency, and the Domain aggregate needs it, so it lives in Domain and is called
> identically from Application. Only the hosting assembly differs from the "services live in Application"
> convention; no behaviour, signature, or testability guarantee changes.

| Function | Definition |
|---|---|
| `Round(amount, decimals = 2)` | `Math.Round(..., MidpointRounding.AwayFromZero)` — the same rounding rule Depreciation uses |
| `ConvertToFunctional(foreignAmount, rate)` | `Round(foreignAmount × rate)`; a non-positive rate is rejected |
| `ExchangeDifference(foreignAmount, previousRate, revaluationRate)` | `ConvertToFunctional(fa, revaluationRate) − ConvertToFunctional(fa, previousRate)` — used identically for unrealized (closing rate vs carrying rate) and realized (settlement rate vs booking rate) |
| `ClassifyOutcome(accountGroup, difference)` | See the sign table below |
| `BuildPostingDirection(accountGroup, difference)` | Returns `(accountDebit, accountCredit, contraDebit, contraCredit, useGainAccount)` — a pure, four-decimal, always-balanced pair |

### Sign convention — the one piece of real accounting judgement here

`ExchangeDifferenceAmount` is `Revalued − Carrying` computed on the account's own **signed** balance. Whether
that is a gain or a loss depends on which side of the accounting equation the account sits:

| `AccountGroup` | Natural side | `difference > 0` means | Posting |
|---|---|---|---|
| `Asset`, `Expense` | Debit | the asset is worth **more** in functional terms → **Gain** | Dr Account / Cr Exchange Gain |
| `Asset`, `Expense` | Debit | `difference < 0` → **Loss** | Dr Exchange Loss / Cr Account |
| `Liability`, `Equity`, `Revenue` | Credit | the obligation is **larger** in functional terms → **Loss** | Dr Exchange Loss / Cr Account |
| `Liability`, `Equity`, `Revenue` | Credit | `difference < 0` → **Gain** | Dr Account / Cr Exchange Gain |

`difference == 0` (including a rounded-to-zero difference) yields `DifferenceOutcome.None`, the result is
marked `Skipped` with reason `EXCHANGE_DIFFERENCE_ZERO`, and it contributes no Voucher line at all — a
zero-amount line would violate `Voucher`'s own "exactly one of Debit/Credit positive" rule.

A negative `ForeignCurrencyAmount` (a credit balance on an asset-natural account, or vice versa) is handled by
the same formula without a special case: the signed multiplication carries the sign through, and
`BuildPostingDirection` always emits `abs(difference)` on the correct two sides, so the Voucher balances by
construction.

---

## Lifecycle

### 1. Preview a Run (read-only, persists nothing)

`GET`-shaped, `POST`-bodied `POST /api/v1/finance/revaluation-runs/preview`.

1. Resolve the caller's Company; require the target Fiscal Period `Open`.
2. Build the candidate set:
   - `AllForeignCurrencyAccounts` — every Company Account with `CurrencyId != null`, `Status == Active`,
     `IsPostingAllowed == true`.
   - `Currency` — the same, filtered to `ScopeCurrencyId`.
   - `ExplicitAccounts` — exactly the listed Accounts, each still validated the same way.
   - `ExplicitSettlements` (realized only) — the listed Cash/Bank transactions.
3. For each candidate, resolve `ForeignCurrencyAmount`:
   - unrealized: `LedgerBalance.ClosingBalance` for (Account, FiscalPeriod). No row, or a zero balance →
     `Skipped`, reason `NO_FOREIGN_CURRENCY_BALANCE`.
   - realized: the settlement transaction's `Amount`, signed by `IsIncrease`.
4. Resolve `PreviousRate` and `RevaluationRate` from the Currency module. A missing rate →
   `Skipped`, reason `EXCHANGE_RATE_NOT_AVAILABLE` (never a silent zero, never a fabricated 1.0).
5. Compute via `ExchangeDifferenceCalculationService`. Zero difference → `Skipped`.
6. Already revalued for this (Account, FiscalPeriod) by a Posted, not-Reversed Run → `Skipped`, reason
   `ACCOUNT_ALREADY_REVALUED_FOR_PERIOD`. (Realized: `SETTLEMENT_ALREADY_RECOGNIZED`.)
7. Return every line, `Eligible` and `Skipped` alike, with per-line reasons. Nothing is written.

### 2. Create a Run (`Draft`)

`POST /api/v1/finance/revaluation-runs`. Re-runs the identical preview service immediately before persisting,
so the snapshot is as fresh as possible, then persists the header plus one `RevaluationResult` per preview
line. Validates the Exchange Gain/Loss Accounts here (fail fast, before an approver's time is spent).
`Draft` results carry `PostedIdempotencyKey == NULL`, so two competing Drafts never collide — only *posting*
is exclusive.

### 3. Submit a Run (`Draft` → `PendingApproval`)

`POST /api/v1/finance/revaluation-runs/{id}/submit`. Starts a Workflow instance
(`documentType = "RevaluationRunApproval"`, `targetModule = "Finance.RevaluationRun"`) and attaches the
instance id. There is **no Finance-side approve/reject permission** — Workflow's own generic endpoints are the
only path, exactly as for Voucher, Fixed Asset, Budget, Depreciation and Financial Closing.

### 4. Post (Workflow-driven only)

`RevaluationRunWorkflowOutcomeHandler` reacts to `ApprovalOutcomeAnnounced` for
`TargetModule == "Finance.RevaluationRun"`. On `IsApproved && IsFinal`:

1. Re-validate, per result, **before any Voucher is created** (the Critical double-posting lesson from the
   Depreciation sprint): the Account still exists / is Active / is posting-allowed; the *result's own*
   `FiscalPeriodId` is still `Open`; and no Posted, not-Reversed result already exists for that
   (Account, Period). A failing result is marked `Failed` and excluded — it never aborts the whole Run.
2. Re-validate the Exchange Gain/Loss Accounts (they may have been deactivated since Create).
3. If nothing survives, `Reject` the Run with a summarizing reason and create **no** Voucher.
4. Otherwise build **one consolidated Voucher** for the whole Run: one line per distinct revalued Account
   (net of that account's own difference), plus one aggregated Exchange Gain line and/or one aggregated
   Exchange Loss line. Amounts are summed per Account, never one line pair per result.
5. Post it through `CreateVoucherCommand` (`VoucherType.Journal`) then `VoucherPostingService.PostAsync` —
   the same two calls `DepreciationPostingService` makes.
6. Mark each surviving result `Posted`, stamping `VoucherId` and `PostedIdempotencyKey`; mark the Run
   `Posted` with the same `VoucherId`.

On `!IsApproved`: `Reject(reason)`. No result is touched, no Voucher exists, and the same period may be
previewed and re-run from a fresh Run.

### 5. Reverse (`Posted` → `Reversed`)

`POST /api/v1/finance/revaluation-runs/{id}/reverse`. Requires `Finance.RevaluationRun.Reverse`, a
`ReversalReason`, and a `ReversalPostingDate`.

1. Require the Run `Posted` and its `VoucherId` present.
2. Require the Run's Fiscal Period still `Open` — a reversal is a new posting, and a closed period rejects it.
3. Send the pre-existing `ReverseVoucherCommand(VoucherId, ReversalPostingDate)` — a **new reversing
   Voucher**, never a delete, never an edit of the original.
4. Mark the Run `Reversed`, store `ReversalVoucherId` and `ReversalReason`, and **clear every result's
   `PostedIdempotencyKey`** so the period legitimately becomes revaluable again.

The original results keep `Outcome == Posted` and every computed amount: the history row is preserved
verbatim. Reversal is recorded alongside it, never in place of it.

---

## Idempotency — a real database guarantee

The requirement is: *the same account/currency/period must not be revalued twice unintentionally, enforced by
a database-level unique constraint, not just an application check.*

`RevaluationResult.PostedIdempotencyKey` is a nullable string, **set only at the moment a result becomes
`Posted`**, and cleared only by an explicit Reversal:

- unrealized: `"U|{AccountId}|{FiscalPeriodId}"`
- realized: `"R|{SettlementSourceType}|{SettlementReferenceId}"`

backed by

```
CREATE UNIQUE INDEX UX_RevaluationResult_Company_PostedIdempotencyKey
    ON finance.RevaluationResult (CompanyId, PostedIdempotencyKey)
    WHERE PostedIdempotencyKey IS NOT NULL;
```

This single-column design is deliberate, and it is the reason it works on **both** providers this repository
runs against:

- **SQL Server** honours `HasFilter`, so only Posted rows participate; NULL-keyed Draft/Skipped/Failed rows are
  excluded from the index entirely.
- **SQLite** (the integration-test provider) silently drops `HasFilter` — the well-known behaviour the
  Depreciation and Financial Closing configurations both document. But SQLite treats NULLs as *distinct* in a
  unique index, so every non-Posted row is still non-conflicting, and the index degrades to exactly the same
  effective guarantee rather than to a false positive.

A composite `(AccountId, FiscalPeriodId)` unique index would **not** have this property: under SQLite's
dropped filter, two Draft previews of the same period would collide, and under SQL Server the NULL-equality
rule would collide every unrealized row's NULL settlement columns. The single computed key avoids both.

The application-layer pre-check in the preview service and in the Workflow outcome handler remains — it turns
the common case into a clean `Skipped` line instead of a raw database exception. The index is the backstop for
the concurrent case the pre-check cannot cover.

`RevaluationResult` also carries `CompanyId` as a real column for exactly this index (the owned collection
would otherwise only reach Company through its owner), which additionally makes the tenancy of every posted
FX row directly assertable.

---

## Business Rules

1. A Revaluation Run belongs to exactly one Company and one Fiscal Period, and is only ever visible or
   mutable to a caller in that Company (`EnsureBelongsToCompany` on every load).
2. `DifferenceType`, `FiscalPeriodId`, `RevaluationDate`, `ScopeType` and the scope fields are **immutable
   after Create**. A different scope means a different Run.
3. A Run may only be Submitted from `Draft`; Posted or Rejected only from `PendingApproval`; Reversed only
   from `Posted`. Every other transition throws `REVALUATION_RUN_INVALID_TRANSITION`.
4. **Postings only into Open periods.** `FiscalPeriodResolution.RequireOpenAsync` is called at Create (header
   period), at Post (each *result's own* period — the per-line lesson from Depreciation's security review),
   and at Reverse. A `Closed` or `Locked` period yields `FISCAL_PERIOD_NOT_OPEN`.
5. **Exchange Difference never posts directly.** No file under `ExchangeDifference/` may reference
   `LedgerBalance`, `CreateJournalEntryCommand` or `PostJournalEntryCommand`. Every posting goes through
   `CreateVoucherCommand` + `VoucherPostingService`; every reversal through `ReverseVoucherCommand`.
6. **Exchange rates come only from the Currency module.** No rate is ever stored as master data by Finance;
   the rate *used* is snapshotted onto the result row as evidence, which is a record, not a second master.
7. A missing exchange rate never defaults. The result is `Skipped` with `EXCHANGE_RATE_NOT_AVAILABLE`.
8. A rate must be strictly positive. `EXCHANGE_RATE_INVALID` otherwise (the Currency module already enforces
   this at write time; re-checked here because the value crosses a module boundary).
9. Exchange Gain and Exchange Loss Accounts must both exist, belong to the caller's Company, be `Active` and
   `IsPostingAllowed`. They may be the same Account. `EXCHANGE_DIFFERENCE_ACCOUNT_NOT_CONFIGURED` otherwise.
10. A zero (or rounded-to-zero) difference never posts a line.
11. **At most one Posted, not-Reversed result per (Company, Account, Fiscal Period)** for unrealized, and per
    (Company, settlement reference) for realized — enforced by `UX_RevaluationResult_Company_PostedIdempotencyKey`.
12. **Posted results are immutable.** No command, handler or repository path edits a result once
    `Outcome == Posted`, other than an explicit Reversal clearing its idempotency key.
13. A Run posts **one consolidated Voucher**, never one per result. The Voucher's own `Create` rules (≥2
    lines, exactly one side positive per line, total debit == total credit) are the correctness backstop for
    the whole calculation — an unbalanced revaluation cannot be posted.
14. Reversal creates a **new** reversing Voucher. Nothing is deleted; `DeletedAt` is never set on a posted
    Run.
15. A Run with zero eligible results is rejected at Post rather than posting an empty or one-sided Voucher.
16. Realized recognition requires the settlement transaction to be `Posted` in its own module (Cash/Bank), to
    belong to the caller's Company, and to sit on a Cash/Bank Account with a non-null `CurrencyId`.
17. Approval is Workflow's, not Finance's. This module defines no approve/reject permission and no approve/
    reject endpoint.
18. Every Create / Submit / Reverse is an `IAuditableCommand`, so the existing `AuditBehavior` pipeline
    records actor, entity and action without new audit code.

---

## Validation Rules

| Rule | Error code |
|---|---|
| `FiscalPeriodId` required | `REVALUATION_RUN_FISCAL_PERIOD_REQUIRED` |
| `RunNumber` required, ≤ 50 chars, unique per Company | `REVALUATION_RUN_NUMBER_REQUIRED` |
| `ScopeCurrencyId` required when `ScopeType == Currency` | FluentValidation, 400 |
| `ScopeAccountIds` non-empty when `ScopeType == ExplicitAccounts` | FluentValidation, 400 |
| Settlements non-empty when `ScopeType == ExplicitSettlements` | FluentValidation, 400 |
| `ExplicitSettlements` requires `DifferenceType == Realized`, and vice versa | `REVALUATION_RUN_SCOPE_TYPE_MISMATCH` |
| Exchange Gain/Loss Account ids required and non-empty | `REVALUATION_RUN_EXCHANGE_ACCOUNT_REQUIRED` |
| Exchange Gain/Loss Account must be Active + posting-allowed + same Company | `EXCHANGE_DIFFERENCE_ACCOUNT_NOT_CONFIGURED` |
| Target Fiscal Period Open | `FISCAL_PERIOD_NOT_OPEN` |
| Rate > 0 | `EXCHANGE_RATE_INVALID` |
| `ReversalReason` required, ≤ 1000 chars | `REVALUATION_RUN_REVERSAL_REASON_REQUIRED` |
| Reverse only a Posted Run with a Voucher | `REVALUATION_RUN_INVALID_TRANSITION` / `REVALUATION_RUN_VOUCHER_REQUIRED` |
| Cross-company access | `COMPANY_MISMATCH` (shared `EnsureBelongsToCompany`) |

---

## API

Base: `/api/v1/finance`. All endpoints are versioned, Swagger-annotated via `ProducesResponseType`,
company-isolated through `ICurrentUserContext`, and gated by an explicit `[Authorize(Policy = ...)]`.

| Method | Route | Policy | Purpose |
|---|---|---|---|
| POST | `/revaluation-runs/preview` | `Finance.RevaluationRun.Preview` | Compute a Run without persisting anything |
| POST | `/revaluation-runs` | `Finance.RevaluationRun.Create` | Persist a Draft Run + its results |
| GET | `/revaluation-runs` | `Finance.RevaluationRun.Read` | Paged Revaluation History (filter: status, period, difference type) |
| GET | `/revaluation-runs/{id}` | `Finance.RevaluationRun.Read` | One Run with every result |
| POST | `/revaluation-runs/{id}/submit` | `Finance.RevaluationRun.Submit` | Start the approval Workflow |
| POST | `/revaluation-runs/{id}/reverse` | `Finance.RevaluationRun.Reverse` | Create the reversing Voucher, mark Reversed |
| GET | `/revaluation-status` | `Finance.RevaluationRun.Read` | Per-period status: which accounts are revalued / outstanding |
| GET | `/foreign-currency-balances` | `Finance.ForeignCurrencyBalance.Read` | Current FC balances + exposure at a given rate date |
| GET | `/exchange-gain-loss` | `Finance.ExchangeGainLoss.Read` | Realized/unrealized gain & loss totals for a period |

Approve/Reject are deliberately absent — Workflow's own generic endpoints are the only path (Business Rule
17). There is no update or delete endpoint anywhere in this feature (Business Rules 12/14).

---

## Permission Matrix

Seven new constants on `FinancePermissions`, all `Finance.*`-prefixed, all configurable through the existing
Permission module (nothing hardcoded to a role):

| Permission | Grants |
|---|---|
| `Finance.RevaluationRun.Preview` | Compute a revaluation without persisting |
| `Finance.RevaluationRun.Create` | Persist a Draft Run |
| `Finance.RevaluationRun.Read` | Read Runs, history and revaluation status |
| `Finance.RevaluationRun.Submit` | Send a Run for approval |
| `Finance.RevaluationRun.Reverse` | Reverse a Posted Run |
| `Finance.ForeignCurrencyBalance.Read` | Read foreign-currency balances / currency exposure |
| `Finance.ExchangeGainLoss.Read` | Read exchange gain/loss totals |

| Role (illustrative) | Preview | Create | Read | Submit | Reverse | FC Balance | Gain/Loss |
|---|---|---|---|---|---|---|---|
| General Accountant | ✅ | ✅ | ✅ | ✅ | — | ✅ | ✅ |
| Financial Controller | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Treasury / Cash Manager | ✅ | — | ✅ | — | — | ✅ | ✅ |
| Auditor (read-only) | — | — | ✅ | — | — | ✅ | ✅ |

Reverse is separated from Submit deliberately — the Financial Closing sprint's own security review found that
folding a stronger action into a weaker action's permission is an authorization gap, and that lesson is
applied here at design time rather than after the fact.

---

## Workflow Design

| Concern | Decision |
|---|---|
| Document type | `RevaluationRunApproval` |
| Target module | `Finance.RevaluationRun` |
| Started by | `SubmitRevaluationRunCommand` via the Finance-local `IWorkflowService` |
| Outcome consumed by | `RevaluationRunWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` |
| Approve semantics | Only `IsApproved && IsFinal` posts. A non-final approval step is a no-op |
| Reject semantics | `Reject(reason)`; nothing posted, nothing skipped, the period stays revaluable |
| Configurability | Sequential/parallel/escalation/delegation are entirely Workflow's configuration — this module hardcodes no approver, no step count, no route |

---

## UI Design

Seven views under `frontend/src/modules/finance/exchange-difference/`, mirroring the Depreciation module's own
file layout (`api.ts`, `types.ts`, `views/*.vue`) and its route naming:

| View | Route | Purpose |
|---|---|---|
| Exchange Difference Dashboard | `finance/exchange-difference` | Entry point: gain/loss summary, exposure by currency, links to every other view |
| Foreign Currency Balance View | `finance/foreign-currency-balances` | Current FC balances, carrying vs revalued, per-account exposure |
| Revaluation Preview | `finance/revaluation-runs/preview` | Scope selection, live preview table, "Create Draft" action |
| Revaluation Run List (History) | `finance/revaluation-runs` | Paged, filterable by status / period / difference type |
| Revaluation Run Detail | `finance/revaluation-runs/:id` | Header, every result row with its rates, Submit action, Voucher links |
| Exchange Gain/Loss View | `finance/exchange-gain-loss` | Realized vs unrealized totals for a period, by currency |
| Revaluation Reversal | `finance/revaluation-runs/:id/reverse` | Reason + posting date, explicit confirmation |

All views are permission-aware (actions hidden when the permission is absent), responsive, localization-ready
through the existing i18n plumbing, and contain **no business logic** — every number displayed is computed by
the backend.

---

## Integration Points

| Module | Direction | Nature |
|---|---|---|
| Currency (MasterData) | Read-only, HTTP | `IExchangeRateService` → `GET /api/v1/master/currencies/{id}/exchange-rate`; plus the existing `ICurrencyValidationService` for scope-currency validation. **No shared library, no direct repository reference** (`module-boundary-standard.md`) |
| Chart of Accounts (Finance) | Read-only, in-module | Scope discovery (`CurrencyId != null`), `AccountGroup` for posting direction, Exchange Gain/Loss account validation |
| General Ledger (Finance) | Read-only, in-module | `LedgerBalance` is the source of every FC balance. **Never mutated** |
| Journal (Finance) | Indirect | Reached only through Voucher; the Run's Voucher becomes a `JournalType.General` entry |
| Voucher (Finance) | Write, in-module | `CreateVoucherCommand` + `VoucherPostingService.PostAsync` + `ReverseVoucherCommand` — the sole posting/reversal path |
| Accounts Payable / Receivable | Read-only, transitive | AP/AR invoices carry no currency in this platform; their FX exposure is revalued through the *GL payable/receivable Accounts* that carry a `CurrencyId`. See Known Limitations |
| Cash / Bank (Finance) | Read-only, in-module | Foreign-currency Cash/Bank Accounts are revalued through their `LinkedGlAccountId`; posted Cash/Bank transactions are the realized-FX settlement source |
| Financial Closing (Finance) | Guard | `FiscalPeriodResolution` rejects postings into closed periods; a period should be revalued *before* it is closed |
| Fiscal Year / Period (Finance) | Read-only, in-module | Period `StartDate` is the opening-rate baseline; period `Status` is the closed-period guard |
| Workflow (Core) | Bidirectional | Approval instance out, `ApprovalOutcomeAnnounced` in |
| Audit (Core) | Automatic | `IAuditableCommand` on Create/Submit/Reverse |
| Permission (Core) | Automatic | Seven new configurable policies |
| Reporting (Core) | Future | The read models are already query-shaped; no `IReportDataProvider` is registered this sprint (see Out of Scope) |

---

## Reporting Requirements

Satisfied in-sprint by three query endpoints, each a read-only projection with no stored duplicate:

1. **Revaluation History** — `GET /revaluation-runs`, paged and filterable, every Run with its Voucher and
   reversal linkage. This *is* the audit trail; nothing is deleted, so history is complete by construction.
2. **Foreign Currency Balance / Currency Exposure** — `GET /foreign-currency-balances`, per Account: FC
   amount, previous rate, rate at the requested date, carrying vs revalued functional amount, and the
   resulting unrealized exposure. Grouped totals per currency give the exposure summary.
3. **Exchange Gain/Loss** — `GET /exchange-gain-loss`, per Fiscal Period: total realized gain, realized loss,
   unrealized gain, unrealized loss, net, and a per-currency breakdown, computed from Posted, not-Reversed
   `RevaluationResult` rows only.

Registering these as `IReportDataProvider` plugins for the Reporting/Dashboard/Import-Export engines is
deliberately deferred — see Out of Scope.

---

## Acceptance Criteria

1. `ExchangeDifferenceCalculationService` is unit-testable with zero infrastructure, and proves: conversion,
   away-from-zero rounding at 2 dp, positive/negative/zero differences, gain vs loss classification for all
   five `AccountGroup` values, and a posting direction that always balances.
2. Previewing a Run persists nothing and returns one line per candidate, `Eligible` and `Skipped` alike, each
   with an explicit reason.
3. Creating a Run persists a `Draft` with one immutable result row per preview line and a unique
   `FXR-{Year}-{n}` number.
4. Submitting a Draft starts a Workflow instance and moves the Run to `PendingApproval`; no accounting
   posting has occurred.
5. A final Approval creates exactly **one** Voucher for the Run, posts it through
   `VoucherPostingService.PostAsync`, and marks the Run and every eligible result `Posted` — verified by
   asserting the resulting `JournalEntry`/`LedgerBalance` movement came from that one Voucher.
6. A Rejection posts nothing, creates no Voucher, and leaves the period revaluable.
7. Revaluing the same Account and Fiscal Period twice is impossible: the second attempt is `Skipped` by the
   application pre-check, and — with the pre-check bypassed — is rejected by
   `UX_RevaluationResult_Company_PostedIdempotencyKey` at `SaveChangesAsync`.
8. A Run targeting a `Closed` Fiscal Period is rejected with `FISCAL_PERIOD_NOT_OPEN` at Create, and a result
   whose own period closed between Create and Post is marked `Failed` without aborting the Run.
9. Reversing a Posted Run creates a **new** reversing Voucher (the original Voucher still exists and is still
   `Posted`/`Reversed` per Voucher's own rules), marks the Run `Reversed`, and makes the period revaluable
   again.
10. No file under `ExchangeDifference/` (Domain, Application, Infrastructure or Api) references
    `LedgerBalance`, `CreateJournalEntryCommand` or `PostJournalEntryCommand` — asserted by a test, not only
    by review.
11. Every controller action carries an explicit `[Authorize(Policy = ...)]`; all seven permission constants
    exist and are unique.
12. A caller in Company B cannot read, submit or reverse a Company A Run.
13. Create, Submit and Reverse are all `IAuditableCommand`.
14. `dotnet build ERP.slnx` succeeds with 0 errors; `dotnet test ERP.slnx` passes with zero regressions;
    frontend `npm run type-check` and `npm run build` both succeed with 0 errors.

---

## Risk Assessment

| # | Risk | Severity | Mitigation |
|---|---|---|---|
| 1 | Double-posting the same account/period under concurrency | **Critical** | DB-level filtered unique index (`PostedIdempotencyKey`) *plus* an application pre-check *plus* a pre-Voucher re-check in the outcome handler — the exact three-layer shape the Depreciation sprint arrived at after its own Critical bug |
| 2 | Creating a real Voucher before the idempotency guard fires | **Critical** | Every eligibility re-check happens **before** `PostAsync` is called; failing results are excluded from the consolidated line set, so no Voucher is ever created on their behalf |
| 3 | Posting into a closed period | High | `FiscalPeriodResolution` at Create, per-result at Post, and at Reverse |
| 4 | A wrong or missing exchange rate silently defaulting to 1.0 | High | A missing rate is `Skipped` with an explicit reason; a non-positive rate throws. Never defaulted |
| 5 | Unbalanced FX posting | High | `Voucher.Create` enforces balance; `BuildPostingDirection` emits mirrored amounts by construction; a balance test asserts it directly |
| 6 | Posted history mutated | High | No update command/endpoint/repository path; reversal is additive |
| 7 | Cross-company data leakage | High | `RequireCompanyId` + `EnsureBelongsToCompany` on every load; `CompanyId` is a real column on the result rows too |
| 8 | Reversal used to hide an error rather than correct it | Medium | Reversal is separately permissioned, requires a reason, is audited, and leaves the original Run and Voucher intact |
| 9 | Wrong gain/loss sign for credit-natural accounts | Medium | `AccountGroup` is snapshotted per result and drives the direction; unit tests cover all five groups in both directions |
| 10 | Fully concurrent Runs across separate database transactions | Medium | **Accepted, documented** — see Known Limitations. The unique index guarantees no inconsistent *final* state; closing the window fully would require restructuring the shared Voucher-posting transaction boundary every Phase 7 posting sprint depends on identically |
| 11 | Currency module unreachable at preview/post time | Medium | The HTTP port returns `null` on transport failure and logs; the affected result is `Skipped` with `EXCHANGE_RATE_NOT_AVAILABLE` rather than posting a wrong number |
| 12 | Large scope (thousands of FC accounts) making preview slow | Low | Scope is Company- and period-scoped with indexed reads; rates are memoized per (currency, date) within a Run so N accounts in one currency cost one rate lookup |

---

## Edge Cases

| Case | Behaviour |
|---|---|
| Account has no `LedgerBalance` row for the period | `Skipped` — `NO_FOREIGN_CURRENCY_BALANCE` |
| Balance is exactly zero | `Skipped` — `NO_FOREIGN_CURRENCY_BALANCE` |
| Rate unchanged since the previous revaluation | Difference is 0 → `Skipped` — `EXCHANGE_DIFFERENCE_ZERO` |
| Difference rounds to 0.00 | Same as above; no line is emitted |
| Negative FC balance (credit balance on an asset account) | Handled by the signed formula; direction flips naturally |
| Gain and Loss configured to the same Account | Allowed; both aggregate lines target it and net correctly |
| Account deactivated between Create and Post | That result is `Failed`; the rest of the Run posts |
| Exchange Gain/Loss Account deactivated between Create and Post | The whole Run is rejected — there is nowhere valid to post the contra side |
| Period closed between Create and Post | That result is `Failed`; a Run whose every result fails is rejected, not posted |
| Every result skipped or failed | Run is `Rejected` with a summarizing reason; no Voucher |
| Reverse attempted twice | Second attempt throws `REVALUATION_RUN_INVALID_TRANSITION` (already `Reversed`) |
| Reverse into a now-closed period | `FISCAL_PERIOD_NOT_OPEN` |
| Re-revaluing a period after a Reversal | Allowed — the reversal cleared the idempotency keys |
| Realized: settlement transaction not `Posted` | `Skipped` — `SETTLEMENT_NOT_POSTED` |
| Realized: settlement account has no `CurrencyId` | `Skipped` — `SETTLEMENT_NOT_FOREIGN_CURRENCY` |
| Realized: same settlement submitted twice | `Skipped` — `SETTLEMENT_ALREADY_RECOGNIZED`; index backstop if bypassed |
| Two Draft Runs for the same period | Both allowed. Only *posting* is exclusive |

---

## Known Limitations (accepted, documented, not fixed this sprint)

1. **No dual-amount ledger.** `JournalEntryLine` / `VoucherLine` / `LedgerBalance` store a single amount. The
   carrying functional value is therefore derived from a resolved `PreviousRate` baseline (last posted
   revaluation rate, else the period's opening rate) rather than from per-transaction historical rates. This
   is exact and reproducible for every period after an account's first revaluation, and approximate only for
   the very first revaluation of an account that was posted to at several different rates. Fixing it properly
   means adding transaction-currency + functional-amount columns to the ledger and updating every
   already-shipped Phase 7 posting call site — a platform-wide change, out of proportion for this sprint.
2. **No Company-level functional currency.** `Organization.Company` still has no base-currency field;
   "unset `Account.CurrencyId` = functional currency" remains the documented convention inherited from
   `ChartOfAccounts.md` Business Rule 8. This sprint does not invent one.
3. **AP/AR invoices carry no currency.** `SupplierInvoice` / `CustomerInvoice` have no `CurrencyId` and no
   rate, so there is no automatic invoice-level realized-FX event to subscribe to. Realized recognition is
   therefore an explicit, permissioned, audited command over Cash/Bank settlement transactions rather than an
   event handler. This was determined by reading `AccountsPayable.md`, `AccountsReceivable.md`,
   `CashManagement.md` and `BankManagement.md` — it is a finding about the platform, not a shortcut. AP/AR
   foreign-currency exposure *is* covered, through the `CurrencyId`-bearing GL payable/receivable Accounts.
4. **Fully concurrent Runs across separate transactions.** Two Runs approved simultaneously in separate
   database transactions could each pass their pre-check and each create a Voucher before the unique index
   rejects the second `SaveChangesAsync`. The final persisted state is never inconsistent (the second Run's
   results do not persist as Posted), but the losing transaction's Voucher may already exist and require
   manual reversal. This is the *identical*, already-documented platform-wide limitation every Phase 7
   posting-through-Voucher sprint shares (see `DepreciationManagement.md`'s own Risk section); it is not
   introduced here and is not fixable within one feature's scope.
5. **`FinanceUnitOfWork` does not translate a unique-index violation into a clean 409.** The losing caller
   receives the raw provider exception surfaced by the shared exception middleware. This is the same
   module-wide gap `FinancialClosing.md` already records; not introduced here.
6. **No scheduled/automatic period-end revaluation.** Every Run is human-initiated. A Hangfire recurring job
   would be a natural follow-up but is not built.
7. **Rates are memoized per Run, not cached across Runs.** Each Run performs one HTTP rate lookup per
   (currency, date) pair. No distributed cache is introduced.

---

## Out of Scope (this sprint)

- Tax posting, Financial Dashboard, Financial Reports — the three remaining Phase 7 lines. Explicitly not
  started.
- Exchange-rate master data, rate feeds, rate import, triangulation through a base currency, or bid/ask/mid
  rate types — all Currency-module concerns, none built here.
- Translation of an entire subsidiary's financial statements (CTA / cumulative translation adjustment) — that
  is consolidation, a different capability from transaction revaluation.
- Hedge accounting, forward contracts, FX derivatives.
- `IReportDataProvider` registration for the Reporting / Dashboard / Import-Export engines.
- Any change to `JournalEntryLine` / `VoucherLine` / `LedgerBalance` structure.
- Any change to already-shipped AP / AR / Cash / Bank / Fixed Asset / Depreciation / Closing behaviour. This
  sprint is strictly additive.

---

## Future Considerations

1. Add transaction-currency and functional-amount columns to the ledger, then derive carrying value exactly
   and retire the `PreviousRate` baseline convention (Limitation 1).
2. Add a functional currency to `Company`, and validate `Account.CurrencyId != Company.FunctionalCurrencyId`
   as the definition of "foreign" (Limitation 2).
3. Add `CurrencyId` + booking rate to `SupplierInvoice` / `CustomerInvoice`, then recognize realized FX
   automatically from the existing AP payment / AR collection events (Limitation 3).
4. A Hangfire recurring "period-end revaluation" job, gated by the Closing Readiness Checklist so it runs
   before the period closes (Limitation 6).
5. Add a `RevaluationPending` item to Financial Closing's Closing Readiness Checklist so a period cannot be
   closed with un-revalued foreign-currency accounts.
6. Register the three read models as `IReportDataProvider` plugins so Reporting, Dashboard and Export get FX
   coverage for free.
7. Translate unique-index violations into a 409 in `FinanceUnitOfWork` — a module-wide improvement benefiting
   Closing, Depreciation and Exchange Difference alike (Limitation 5).

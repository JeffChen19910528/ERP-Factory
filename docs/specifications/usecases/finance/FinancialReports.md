# Financial Reports

Phase 7's final Finance sprint, following Financial Dashboard. **Financial Reports is a read/export
capability only** - it never creates a Journal Entry, never mutates `LedgerBalance`, never duplicates
General Ledger's own posting logic, and never invents a second reporting mechanism alongside the
pre-existing Core Reporting Engine (`ERP.Modules.Reporting`, Phase 3.2). Where Financial Dashboard built
KPI-shaped rollups for on-screen widgets, Financial Reports builds the formal, exportable, printable
statutory/management financial statements Financial Dashboard's own spec explicitly did not: Trial Balance,
Balance Sheet, Income Statement, Cash Flow Statement, General Ledger Detail (Account Statement), and Journal
Register - each registered as an `IReportDataProvider` so it inherits CSV/Excel/PDF export and Hangfire-backed
scheduled execution for free, exactly like Financial Dashboard's own 11 providers did.

## Business Goal

Give Finance and Management the standard set of financial statements a commercial ERP is expected to
produce, generated on demand or on a schedule, exportable in the formats the business already uses
(CSV/Excel/PDF), without introducing a second source of truth for any already-posted number:

- Every figure a Financial Report renders is either an already-authoritative existing Finance query result,
  reused unchanged, or a pure aggregation/classification over already-posted `LedgerBalance`/`JournalEntry`
  data reached through an existing repository - the identical constraint Financial Dashboard's own spec
  applied to itself.
- Reports must be exportable (CSV/Excel/PDF) and schedulable, by reusing the Reporting Engine's own
  `IReportDataProvider` plugin seam - never a parallel export/scheduling mechanism built inside Finance.
- Reports must respect Company isolation and Fiscal Period scoping identically to every other Finance query.
- This sprint closes Phase 7 Finance in full - Financial Reports is documented everywhere (`PROGRESS.md`,
  `BACKLOG.md`, `docs/product/MODULES.md`, `src/Modules/Finance/README.md`) as the last not-started Phase 7
  feature.

## Actors

- **Finance Manager / Controller** - runs reports on demand, exports them, schedules recurring runs (e.g.
  month-end Balance Sheet/Income Statement).
- **Auditor** - reads reports (Trial Balance, General Ledger Detail, Journal Register) for audit evidence;
  never mutates anything - Financial Reports has no command surface of its own beyond what the Reporting
  Engine already provides (`ReportDefinition`/`ReportExecution`/`ReportSchedule` administration).
- **Management** - reads Balance Sheet/Income Statement/Cash Flow Statement for period-end review.
- **System** - the Reporting Engine's existing `ReportExecutionRunner` (Hangfire-backed async/scheduled
  execution, unchanged) and the new Finance-owned `IReportDataProvider` implementations this sprint adds.

## Preconditions

- Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, Bank,
  Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax Posting, and Financial
  Dashboard are already complete (confirmed live - `LedgerBalance`/`JournalEntry` are the authoritative,
  already-posted data sources every report below reads).
- Reporting Engine (`ERP.Modules.Reporting`, Phase 3.2) is already complete and reused unchanged:
  `IReportDataProvider`/`IReportDataProviderRegistry`, CSV/Excel(ClosedXML)/PDF(PdfSharpCore) export,
  Hangfire-backed `ReportExecutionRunner`.

## What Already Exists - Verified, Not Rebuilt

- **Reporting Engine** (`src/Modules/Core/Reporting`): the entire provider-registration/export/scheduling
  pipeline. Reused verbatim - not modified.
- **`GetTrialBalanceQuery(FiscalPeriodId)`** (General Ledger sprint) - one row per Account with a
  `LedgerBalance` row for the given Period, plus the Debit==Credit footer assertion. Already authoritative;
  this sprint wraps it, does not re-implement it.
- **`GetIncomeStatementSummaryQuery(FiscalPeriodId)`** (Financial Dashboard sprint) - Revenue/Expense lines
  and Net Income for a Period, computed the identical way Trial Balance is. Already authoritative.
- **`GetJournalRegisterQuery`** (Journal sprint) - Journal Entries by `JournalType`/date range for a Period.
  Already authoritative.
- **`LedgerBalance`** (`OpeningBalance`/`PeriodDebitTotal`/`PeriodCreditTotal`/`ClosingBalance`, one row per
  Account per Fiscal Period, `ClosingBalance` carried forward as the next period's `OpeningBalance` per
  `ILedgerBalanceRepository.GetLatestExistingAsync`) - the single source every report below reads; never
  recalculated.
- **`JournalEntry`/`JournalEntryLine`** (General Ledger) - the posted-transaction detail General Ledger
  Detail Report reads line-by-line; never re-derived.

## Report Catalog

**Architecture refinement over the initial catalog** (caught during Architecture Design, before
implementation): `ReportDefinition` (Reporting Engine) references a bare `ProviderKey` and is entirely
independent of `DashboardWidget` - the same registered `IReportDataProvider` can back both a Dashboard widget
and a standalone Report simultaneously, since `IReportDataProviderRegistry` is one shared registry for both
frameworks (already established by "Dashboard Framework reuses Reporting Engine's own
`IReportDataProviderRegistry` directly", Phase 3.2). Financial Dashboard already registered
`IncomeStatementSummaryReportDataProvider` (`ProviderKey = "Finance.IncomeStatementSummary"`). Financial
Reports therefore needs **zero new code** for Income Statement - only a new `ReportDefinition` row
referencing that existing key. Duplicating a second, near-identical provider class purely to get a
differently-named key would be exactly the kind of needless duplication CLAUDE.md's coding rules reject.

Five are registered as new `IReportDataProvider` implementations in a new
`src/Modules/Finance/ERP.Modules.Finance.Application/Reports/Providers/` folder, mirroring Financial
Dashboard's own `Dashboard/Providers/` folder exactly, registered from Finance's existing `AddFinanceModule`
DI extension (`services.AddFinanceReportProviders()`, mirroring `AddFinanceDashboardProviders()`). Journal
Register is the one of these five whose underlying query is unchanged (`GetJournalRegisterQuery`) - it still
needs a new provider class, since no provider wrapping it exists yet from any prior sprint.

| ProviderKey | Underlying query | New provider class? | New query? | Parameters |
|---|---|---|---|---|
| `Finance.TrialBalance` | `GetTrialBalanceQuery` (unchanged) | Yes | No | `FiscalPeriodId` |
| `Finance.IncomeStatementSummary` | `GetIncomeStatementSummaryQuery` (unchanged) | **No - reused verbatim from Financial Dashboard** | No | `FiscalPeriodId` |
| `Finance.BalanceSheet` | `GetBalanceSheetQuery` (new) | Yes | Yes | `FiscalPeriodId` |
| `Finance.CashFlowStatement` | `GetCashFlowStatementQuery` (new) | Yes | Yes | `FiscalPeriodId` |
| `Finance.GeneralLedgerDetail` | `GetGeneralLedgerDetailQuery` (new) | Yes | Yes | `AccountId`, `FiscalPeriodId` |
| `Finance.JournalRegister` | `GetJournalRegisterQuery` (unchanged) | Yes | No | `FiscalPeriodId`, optional `JournalType` |

Three genuinely new authoritative queries, five new provider classes (not six), and the Income Statement
report needs only a new `ReportDefinition` admin row, not a line of new provider code.

### `GetBalanceSheetQuery(FiscalPeriodId)` - new

Computed read, modeled directly on `GetTrialBalanceQuery`'s own join/aggregate pattern: for every Account in
the Company whose `AccountGroup ∈ {Asset, Liability, Equity}`, resolve its `ClosingBalance` **as of** the
given Period - not only Accounts with a `LedgerBalance` row for that exact Period, since a Balance Sheet is a
point-in-time snapshot and an Account with no activity in the current Period must still show its
carried-forward balance. Resolution: the most recent existing `LedgerBalance` row for that Account among the
target Period and every prior Period in the same or an earlier Fiscal Year (`ILedgerBalanceRepository
.GetLatestExistingAsync`, already exists, reused unchanged - the identical lookup `LedgerBalance` itself uses
internally to seed a new period's own `OpeningBalance`). Groups rows under Asset/Liability/Equity headings,
asserts `TotalAssets == TotalLiabilities + TotalEquity` as a footer, mirroring Trial Balance's own
Debit==Credit footer assertion.

### `GetCashFlowStatementQuery(FiscalPeriodId)` - new, Indirect Method only

Computed read, **Indirect Method** (start from Net Income, adjust for non-cash items and working-capital
movements) - the only method computable from this platform's existing double-entry data without inventing a
per-transaction cash-flow-category tag on every posting command across every Finance sub-feature (which would
be a materially larger, cross-cutting change out of proportion to this sprint, the same reasoning Financial
Dashboard applied to multi-currency). Classification is a **fixed, documented mapping from the existing
`AccountCategory` enum** (Chart of Accounts, immutable per Account) to one of three sections - not an
invented, independently-configurable rule engine, the identical "fixed enum table, never a rule engine"
precedent Financial Closing's own Closing Checklist established:

| `AccountCategory` | Cash Flow Section | Treatment |
|---|---|---|
| `CurrentAsset` (excluding `Cash`/`Bank` `AccountType`), `CurrentLiability` | Operating | Period-over-period change in `ClosingBalance`, sign per normal Asset/Liability movement convention |
| `FixedAsset`, `OtherAsset` | Investing | Period-over-period change in `ClosingBalance` |
| `LongTermLiability`, `OwnerEquity` | Financing | Period-over-period change in `ClosingBalance` |
| `RetainedEarnings` | *(excluded)* | Already represented by the Net Income starting line; including it too would double-count |
| `Cash`/`Bank` `AccountType` (both filed under `CurrentAsset`) | *(excluded)* | This is the balance being reconciled *to*, never a movement line within the statement itself |
| Revenue/Expense categories | *(excluded)* | Represented once, in aggregate, as the Net Income starting line (from `GetIncomeStatementSummaryQuery`), never re-added as individual movements |

Starting line is `NetIncome` (from `GetIncomeStatementSummaryQuery` for the same Period, reused unchanged).
"Period-over-period change" compares this Period's `ClosingBalance` against the immediately preceding Fiscal
Period's own `ClosingBalance` (via `GetLatestExistingAsync`, the same as-of resolution `GetBalanceSheetQuery`
uses). Ending line reconciles to the sum of every `Cash`/`Bank`-`AccountType` Account's own `ClosingBalance`
change for the Period, asserted as a footer (`CASH_FLOW_RECONCILIATION_MISMATCH` if it does not match the
computed net change - a correctness self-check, not a user-facing blocking rule).

### `GetGeneralLedgerDetailQuery(AccountId, FiscalPeriodId)` - new

Computed read over `JournalEntryLine`, filtered to lines referencing the given `AccountId` whose parent
`JournalEntry.FiscalPeriodId` matches, ordered by `JournalEntry.PostingDate` then `JournalEntry.EntryNumber` -
one row per line (Date, Journal Entry Number/Type, Description, Debit, Credit) plus a computed **running
balance** column (this Account's Period `OpeningBalance` plus the cumulative Debit/Credit of every prior row
in the same ordered result, per `AccountGroup`'s own normal-balance convention - the identical direction
`LedgerBalance.ClosingBalance`'s own switch expression already encodes, reused as the same expression, not a
second copy of the sign convention). This is the Account Statement / General Ledger Detail report a
commercial ERP's auditors expect - the transaction-level report neither Trial Balance (Account-level totals
only) nor Journal Register (all Accounts on one Journal Entry, not one Account across many) provides today.

## Security Model

Identical shape to Financial Dashboard's own, since providers dispatch queries directly via MediatR,
bypassing the controller-level `[Authorize]` layer every other Finance query relies on exclusively:

- **Company isolation**: every provider resolves scope from `ICurrentUserContext.RequireCompanyId()` -
  never the generic Reporting framework's own `tenantId` parameter, never a client-suppliable parameter.
  `AccountId` (General Ledger Detail's own extra parameter) is additionally validated to belong to the
  caller's Company before use (`EnsureBelongsToCompany`, the same IDOR guard every Company-scoped Finance
  load path already applies) - a cross-Company `AccountId` is rejected, not silently returning zero rows.
- **Defense-in-depth permissions**: each provider independently checks its own correct underlying Finance
  read permission (`Finance.LedgerBalance.Read` for Trial Balance/Balance Sheet/Cash Flow Statement,
  `Finance.JournalEntry.Read` for General Ledger Detail/Journal Register) before dispatching, throwing
  `UnauthorizedAccessException` on failure. **Correction over the initial plan** (caught during security
  review): unlike Financial Dashboard, which could hang its own dashboard-level `Finance.Dashboard.Read` gate
  off `DashboardDefinition.RequiredPermission` (a real field that framework has), Reporting Engine's
  `ReportDefinition` has no equivalent permission field at all - only the generic `Reporting.Execution.Run`/
  `Reporting.Definition.Read` policies gate the admin surface itself. A `Finance.Report.Read` permission was
  initially added to mirror `Finance.Dashboard.Read`, found to be entirely unwired to anything, and removed -
  each provider's own defense-in-depth check plus Reporting Engine's own generic policies are the complete,
  correct gate; no dead permission constant was left behind.
- **Read-only**: no provider or new query reaches any Command/mutation path.

## Frontend

**Architecture correction over the initial plan** (caught during implementation, before frontend code was
written): the generic Reporting Engine admin UI (`frontend/src/modules/core/reporting/report-definitions`)
has no parameter-input capability today - `ReportDefinitionDetailView.vue`'s own "Run Now" action calls
`reportExecutionsApi.run(id, {}, 'Csv')` with a hardcoded empty parameter object, so it cannot actually run
any of these six reports, every one of which requires at least a `fiscalPeriodId`. This is also not how the
one already-existing Finance report frontend works: Trial Balance already has its own dedicated view
(`frontend/src/modules/finance/ledger-balances/views/TrialBalanceView.vue`) calling a dedicated Finance API
endpoint (`GET /api/v1/finance/trial-balance`) directly - not the Reporting Engine's generic
ReportDefinition/ReportExecution flow at all. Financial Reports follows that real, verified precedent instead
of the generic admin UI:

- New direct Finance API endpoints (Application-layer queries, unchanged, wrapped by thin controller
  actions): `GET /api/v1/finance/balance-sheet`, `GET /api/v1/finance/cash-flow-statement` (added to the
  existing `LedgerBalancesController`), and `GET /api/v1/finance/journal-entries/general-ledger-detail`
  (added to the existing `JournalEntriesController`). Journal Register already has a REST endpoint
  (`GET /api/v1/finance/journal-entries/register`, Journal sprint) - reused unchanged, only a new frontend
  view is needed for it.
- `frontend/src/modules/finance/reports/` - new views (Balance Sheet, Cash Flow Statement, General Ledger
  Detail, Journal Register), mirroring `TrialBalanceView.vue`'s own exact shape (a Fiscal Period `Select`
  populated from `fiscalYearsApi`, an Account `Select` where applicable, a `DataTable` render, hardcoded
  English strings, component-level permission checks - this codebase's actual, verified Finance frontend
  convention, not assumed). Trial Balance and Income Statement Summary already have their own views/routes
  (`TrialBalanceView.vue`; Income Statement Summary is rendered via the Financial Dashboard's own KPI widget)
  - reused unchanged, not rebuilt.
- The five new/reused `IReportDataProvider` registrations (Report Catalog above) remain additive, for the
  Reporting Engine's own export/scheduling capability (CSV/Excel/PDF, Hangfire-scheduled runs via
  `ReportDefinition`/`ReportSchedule`) - a Finance Manager who wants a scheduled monthly PDF Balance Sheet
  still creates a `ReportDefinition` referencing `Finance.BalanceSheet` through the existing generic
  Reporting admin UI, entering the `fiscalPeriodId` parameter value at `ReportDefinition` Create/Update time
  (a fixed value per definition, not the dedicated view's own live picker) - this is a second, complementary
  access path, not a replacement for the dedicated on-screen views above.

## Integration Points

- General Ledger / Financial Dashboard (same-module, read-only) - `LedgerBalance`, `JournalEntry`/
  `JournalEntryLine`, `GetTrialBalanceQuery`, `GetIncomeStatementSummaryQuery`, `GetJournalRegisterQuery`, all
  reused unchanged.
- Chart of Accounts (same-module, read-only) - `Account.AccountGroup`/`AccountCategory`/`AccountType`, the
  fixed classification every new query above groups by.
- Reporting Engine (`ERP.Modules.Reporting`, Core) - `IReportDataProvider`/`IReportDataProviderRegistry`
  registration, CSV/Excel/PDF export, Hangfire-backed scheduled execution - all reused unchanged.
- Permission (Finance's own existing policy infrastructure) - no new permission; each new endpoint/provider
  reuses `Finance.LedgerBalance.Read`/`Finance.JournalEntry.Read` (see Security Model's own correction above).

## Constraints

- No new database tables - every report is a query/read-layer addition only, identical to Financial
  Dashboard's own "no new database tables" constraint.
- No new export or scheduling mechanism - Reporting Engine's own is the only one, reused unchanged.
- No per-transaction cash-flow-category tagging added to any existing posting command - Cash Flow Statement
  is Indirect Method only, computed entirely from already-posted `LedgerBalance` data (see "Known
  Limitations").
- No multi-currency/base-currency conversion invented - the same pre-existing, platform-wide gap Financial
  Dashboard's own spec already documented and left unresolved; every report sums native amounts.
- No comparative/multi-period columns in this sprint (e.g. "this Period vs. same Period last Year") - every
  report is single-Period only, matching Trial Balance's/Income Statement Summary's own existing shape;
  comparative reporting is a documented future enhancement, not silently included.

## Risk

- **Cash Flow Statement's Indirect Method reconciliation could mismatch** if a future Finance feature posts
  a Cash/Bank-affecting Journal Entry through a path this sprint's fixed `AccountCategory` mapping does not
  anticipate (e.g. a reclassification between two Asset categories with no real cash effect). Mitigated by
  the `CASH_FLOW_RECONCILIATION_MISMATCH` footer assertion surfacing the discrepancy explicitly rather than
  silently presenting an unreconciled statement as correct - the identical "assert, never silently trust"
  posture Trial Balance's own Debit==Credit footer already established.
- **`GetGeneralLedgerDetailQuery`'s running-balance computation duplicates `LedgerBalance`'s own
  normal-balance sign convention** (the `AccountGroup` switch expression) rather than calling a single shared
  helper, since `LedgerBalance.ApplyPosting`'s own switch is a `private`/domain-internal method. Mitigated by
  a direct unit test asserting the report's own computed running balance for an Account's last row equals
  that Account's actual `LedgerBalance.ClosingBalance` for the same Period - any future drift between the two
  copies fails a test immediately rather than silently diverging.
- **Balance-Sheet/Cash-Flow "as of Period" resolution via `GetLatestExistingAsync` assumes Fiscal Periods are
  suppliable in recency order** - this is an existing, already-tested contract (`LedgerBalance`'s own
  `OpeningBalance` carry-forward already depends on it identically), not a new assumption this sprint
  introduces.

## Acceptance Criteria

1. **Given** a Fiscal Period with posted Journal Entries, **when** `Finance.TrialBalance` is executed via the
   Reporting Engine, **then** the returned `ReportDataResult` matches `GetTrialBalanceQuery`'s own existing
   data exactly (rows and Debit==Credit footer), exported correctly to CSV/Excel/PDF.
2. **Given** an Asset Account with a `ClosingBalance` carried from an earlier Period and no postings in the
   current Period, **when** `Finance.BalanceSheet` is executed for the current Period, **then** that
   Account's carried-forward balance still appears (not silently omitted for lack of a same-Period
   `LedgerBalance` row).
3. **Given** a Balance Sheet result, **then** `TotalAssets == TotalLiabilities + TotalEquity`.
4. **Given** a Period with a known Net Income and known Current Asset/Liability/Fixed Asset/Long Term
   Liability/Owner Equity movements, **when** `Finance.CashFlowStatement` is executed, **then** the computed
   ending cash position reconciles exactly to the sum of every Cash/Bank Account's own `ClosingBalance`
   change for the Period.
5. **Given** an Account with three Journal Entry Lines across a Period, **when**
   `Finance.GeneralLedgerDetail` is executed for that Account/Period, **then** the three rows appear in
   posting-date order with a running balance whose final value equals that Account's own
   `LedgerBalance.ClosingBalance` for the Period.
6. **Given** two different Companies, **when** either requests `Finance.GeneralLedgerDetail` with an
   `AccountId` belonging to the other Company, **then** the request is rejected (IDOR regression test,
   mirroring every other Finance provider's own Company-guard test).
7. **Given** a user lacking the specific provider's own underlying read permission
   (`Finance.LedgerBalance.Read`/`Finance.JournalEntry.Read`), **when** any Financial Reports provider is
   invoked, **then** it throws `UnauthorizedAccessException` before any data is returned.
8. **Given** a full solution test run, **then** zero references to `CreateJournalEntryCommand`/
   `PostJournalEntryCommand`/any `LedgerBalance` mutation exist anywhere under the new `Reports/` folder.

## Edge Cases

- **A Fiscal Period with zero posted transactions**: every report returns a structurally valid, empty-rows
  result (zero Accounts/lines, footer totals of 0) - never an error, since "nothing posted yet" is a valid,
  common state (e.g. a brand-new Fiscal Period).
- **An Account with `AccountCategory = RetainedEarnings` and nonzero activity in the Period**: excluded from
  Cash Flow Statement's own movement lines by design (see Report Catalog table) - verified by a dedicated
  test, not merely an implicit omission.
- **`GetGeneralLedgerDetailQuery` called for an Account with no Journal Entry Lines in the given Period**:
  returns a single synthetic row carrying only the Account's own `OpeningBalance` as the running balance,
  never an empty/absent result, so the report always shows *some* balance context even with zero activity.
- **A Balance Sheet requested for the very first Fiscal Period an Account ever existed in**: `OpeningBalance`
  resolves to 0 (`GetLatestExistingAsync` returns null), identical to `LedgerBalance`'s own first-period
  convention.

## Known Limitations (accepted, not fixed this sprint)

- **A malformed/missing required parameter (e.g. an invalid `fiscalPeriodId`) surfaces as a generic 500 via
  `ArgumentException`, not a 400.** Found by this sprint's own security review: the shared
  `ExceptionHandlingMiddleware` has no explicit `ArgumentException` mapping, so it falls through to the
  catch-all `InternalServerError` branch - the identical, already-documented, pre-existing gap Financial
  Dashboard's own security review already found and accepted ("ArgumentException on a malformed widget
  parameter surfaces as a generic 500 rather than 400, no data exposure"). No stack trace or sensitive data is
  exposed (the response is the generic "An unexpected error occurred" envelope); only the HTTP status code is
  imprecise. A platform-wide middleware fix is out of proportion to this sprint alone.
- **Cash Flow Statement is Indirect Method only.** A Direct Method statement (grouping actual cash
  receipts/payments by operating category) would require a per-transaction cash-flow classification tag on
  every Cash/Bank-affecting posting command across every Finance sub-feature - a materially larger,
  cross-cutting change out of proportion to this sprint, deferred as a distinct future enhancement if ever
  needed, not conflated with this one.
- **No comparative/multi-period columns** (prior Period, prior Year same Period, budget-vs-actual overlay on
  a statement) - every report is single-Period only this sprint; Budget vs Actual itself already exists as
  its own Financial Dashboard provider and is not duplicated here.
- **No multi-currency/base-currency conversion** - the same pre-existing, platform-wide gap Financial
  Dashboard's own spec already documented; every report sums native amounts only.
- **Frontend test coverage** - this repository has no frontend unit/component test infrastructure anywhere
  (pre-existing, repo-wide gap, not introduced or resolved by this feature).

## Out of Scope (this sprint)

A Direct Method Cash Flow Statement; comparative/multi-period or multi-currency reporting; any new
Command/mutation surface (Financial Reports has none - it is Reporting Engine administration only, already
provided); Notes to Financial Statements / disclosure text (a document-authoring concern, not a computed
report); consolidated (multi-Company) financial statements (this platform's existing Company-isolation model
has no cross-Company aggregation concept anywhere yet, out of proportion to introduce here). **This closes
Phase 7 - Finance in full**; no further not-started Phase 7 Finance features remain after this sprint.

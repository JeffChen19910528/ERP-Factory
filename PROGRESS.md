# ERP Development Progress

Version: 2.0

Status: Active

This document is the single source of truth for ERP implementation progress.

Every AI Agent must read this document before implementation.

Every completed feature must update this document.

Do not infer progress from source code alone.

---

# Roadmap Revision Note

This roadmap was redesigned by the Chief Architect review dated 2026-07-12 (see CHANGELOG.md).

Reason: business phases were being layered onto an unhardened, unobserved, undeployed platform,
and per-module Dashboard/Reports/Import-Export work was being deferred repeatedly instead of built
once as shared engines. This revision keeps every completed module unchanged, inserts two Platform
Foundation waves at the points they actually unblock work, and renumbers remaining phases as
sub-phases (3.1 - 3.4) plus a reordered Phase 4-11 sequence. Original Phase 4 (Purchase) through
Phase 10 (Analytics & AI) numbering from v1.0 has been superseded by the sequence below — do not
follow the old numbering.

## Revision — 2026-07-14

Phase 3.3 (Sales Dashboard, Reports & Analytics) is **explicitly deferred, not cancelled**, per direct
instruction: dashboards and analytics should follow the core business modules they report on, not precede
them — building Sales' own dashboard before Purchase/Inventory/Finance exist produces a dashboard with
nothing comparable to show yet. Phase 4 (Purchase) starts next, scoped to its transactional core only
(Purchase Request, RFQ, Supplier Quotation, Purchase Order, Goods Receipt, Purchase Return) — Vendor
Evaluation, Supplier Contract, Purchase Dashboard, and Purchase Reports are deferred out of this phase for
the same reason, not dropped from the roadmap.

Ahead of Phase 4, a new **Phase 3.5 - Attachment Foundation** was inserted and completed standalone: Phase
4's RFQ/Purchase Order document-attachment prerequisite (originally bundled into Phase 3.4's "Attachment /
Document Storage" line item) is pulled out and built first as its own minimal, reusable Core capability —
metadata, storage abstraction, versioning, permission/audit integration — rather than either a
Purchase-specific attachment feature or the full document-management scope Phase 3.4's line item could have
implied. See Phase 3.5 below and `src/Modules/Core/Attachment/README.md`.

Phase 4's Goods Receipt still depends on a real Inventory stock-posting mechanism (today's
`StockItem.Receive` remains an explicitly-documented placeholder). Decision: pull forward a **minimal**
Inventory Stock Ledger slice (not the full Phase 5 build-out) at the point Goods Receipt implementation
begins, rather than building Goods Receipt against the placeholder or deferring it out of this phase
entirely. This does not change Phase 5's own scope, listed unchanged below.

## Revision — 2026-07-16

Following the same "pull forward a minimal Foundation ahead of its consumer" pattern Phase 3.5 (Attachment)
established, a new **Phase 4.5 - Inventory Stock Ledger Foundation** was inserted and completed standalone,
closing the Goods Receipt prerequisite recorded in the "Revision — 2026-07-14" note above. See Phase 4.5
below and `src/Modules/Inventory/README.md`'s "Inventory Transaction / Stock Ledger" section. Phase 4 -
Purchase's own Goods Receipt feature can now proceed, calling this Foundation's
`POST /api/v1/inventory/transactions/receipts` through Inventory's public REST API (never a shared library
or direct repository reference, per `module-boundary-standard.md`) - it is not itself built by this pass.

---

# Overall Progress

Current Phase

Phase 7 - Finance is now ✅ **Completed in full** - all fourteen sprints (Phase 6 - Warehouse Management is
also ✅ Completed in full - all eight sprints; Phase 3.3 - Sales Dashboard, Reports & Analytics remains
deferred, not blocking — see "Revision — 2026-07-14" above).
**Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, Bank,
Budget Management, Fixed Asset Management, Depreciation Management, Financial Closing, and Exchange
Difference Management are now complete**
- the first thirteen Phase 7 sprints, in this platform's first-ever Finance
module (`ERP.Modules.Finance`, new `finance` schema). General Ledger was Phase 7's first real-money feature,
built only after a Security Hardening sprint (Account Lockout) closed the gap that had explicitly paused it.
Cash closes the "AP Payment creates Cash Payment, AR Collection creates Cash Receipt" Integration Point both
the AP and AR sprints' own specs had flagged as deliberately deferred. Bank is Cash's structural sibling - a
distinct `BankAccount`/`BankTransaction` aggregate pair (masked Account Number, Deposit/Withdrawal/
Transfer/Fee/Interest types) plus two capabilities Cash never needed: idempotent CSV Bank Statement Import
(hash-based dedupe) and statement-driven Bank Reconciliation (auto-match, manual match, reconciliation
adjustment) - still never touching General Ledger directly, posting exclusively through the same Voucher
pipeline. **Budget Management** (completed 2026-08-27) closes Phase 7's planning-and-control side -
`BudgetDefinition`/`BudgetVersion`/`BudgetLine` (Company-owned, Fiscal-Year-scoped), Workflow-backed Submit/
Approve/Reject, Freeze/Revision (supersede-and-replay, full history retained), and Budget vs Actual/
Utilization/Variance computed read-only against the pre-existing `LedgerBalance` projection - Budget never
creates a Journal Entry or touches a ledger balance, the exact "owns the document, never the balance"
boundary Voucher established. **Fixed Asset Management** (completed 2026-08-28) closes Phase 7's capital-asset
side - `AssetCategory`/`FixedAsset` (Company-owned, three append-only history collections), lifecycle
Draft→Acquired→InService→Disposed/Retired, Capitalization and Disposal/Retirement both posting exclusively
through the pre-existing Voucher/JournalEntry pipeline via new Workflow outcome handlers - Fixed Asset never
creates a Journal Entry or touches a ledger balance directly either, the same boundary every prior Phase 7
sprint has now applied ten times running. **Depreciation Management** (completed 2026-08-28) closes Phase 7's
cost-consumption side - `DepreciationSchedule`/`DepreciationRun` (computed-never-stored Accumulated
Depreciation/Net Book Value), Straight-Line/Declining Balance/Double Declining Balance/Units of Production
calculation, posting exclusively through the same Voucher/JournalEntry pipeline, plus an additive
Fixed-Asset-Disposal-netting enhancement closing a gap Fixed Asset Management's own spec had flagged. A
Critical double-posting bug found by this sprint's own QA pass, and three further issues found by a dedicated
security review, were all fixed before merge; one concurrency limitation (a fully concurrent pair of Runs
across separate transactions) remains documented, not fixed, as a platform-wide concern shared by every
Phase 7 posting-through-Voucher sprint alike. **Financial Closing** (completed 2026-08-28), the most
cross-cutting Finance sprint to date, closes Phase 7's period/year control side - `PeriodClosing`/
`YearEndClosing` orchestrate the pre-existing `FiscalYear.CloseFiscalPeriod`/`ReopenFiscalPeriod`/
`PrepareClosing` transitions (never a second accounting engine) behind a fixed Closing Readiness Checklist
and Workflow-backed approval; `FiscalYearStatus` finally reaches the terminal `Closed` value General
Ledger's own spec had explicitly deferred; and Cash Management's own documented "future sprint enforcing
CashPeriodClosing against new Transaction Create" gap is closed (extended to Bank too). A Critical
concurrency bug (no database-level backstop for "at most one PendingApproval attempt per Period/Year") and a
Medium authorization gap (Reopen sharing Close's own permission) were both found and fixed before merge; one
pre-existing, unrelated migration/model drift from the Depreciation sprint was also discovered and fixed
along the way. **Exchange Difference Management** (completed 2026-08-29) closes Phase 7's last remaining
*transactional* capability - `RevaluationRun`/`RevaluationResult` (Company-owned, append-only, immutable once
Posted) compute Unrealized (foreign-currency balances restated at a closing rate) and Realized (Cash/Bank
settlement) exchange gain/loss via a pure `ExchangeDifferenceCalculationService`, sourcing every rate
read-only from the existing Currency module and posting exclusively through the same Voucher/JournalEntry
pipeline every prior Phase 7 sprint has now applied thirteen times running - one consolidated Voucher per
Run, built only after every result's eligibility (account still Active/posting-allowed, its own Fiscal Period
still Open, no already-claimed idempotency key) is re-verified, so no Voucher is ever created on behalf of a
result that ends up excluded. Idempotency (at most one Posted result per Company/Account/Period, or per
settlement) is enforced by a real filtered unique index, not only an application check - the identical lesson
Depreciation's and Financial Closing's own security reviews already established. A dedicated security review
found no Critical/High/Medium issues (one Low informational note, not fixed, left as a backlog item). See
Phase 7's own section below and CHANGELOG.md's own entries. **Tax posting** (completed 2026-09-02) closes
Phase 7's remaining transactional capability - `TaxAccountMapping`/`TaxPosting`/`TaxSettlement` post Input/
Output Tax exclusively through the same Voucher/JournalEntry pipeline, reusing the existing Tax module's rate
lookup and Financial Closing's own Fiscal Period rather than duplicating either; AP/AR invoice approval now
automatically triggers Tax Posting per taxed Line via a new domain-event handler. See Phase 7's own section
below and CHANGELOG.md's own entries. **Financial Dashboard** (completed 2026-09-03) closes Phase 7's
analytics-overview capability without introducing a second dashboard framework, reporting engine, or
accounting engine - it registers eleven new `IReportDataProvider` implementations (Cash/Bank Balance, AR/AP
Aging, Income Statement Summary, Budget vs Actual, Fixed Asset Summary, Exchange Gain/Loss, Tax Position,
Closing Status, Recent Activity) against the pre-existing Core Dashboard Framework and Reporting Engine
(Phase 3.2), each one a thin read-only wrapper around an already-authoritative Finance query (AR/AP Aging,
Exchange Gain/Loss, Tax Settlement Status reused verbatim; Cash/Bank/Fixed Asset/Budget/Tax/current-period
company-wide rollups and one new Income Statement query added as pure aggregation over already-posted
`LedgerBalance` rows, modeled directly on the existing Trial Balance query - never re-deriving posting
logic). Every provider resolves Company scope from `ICurrentUserContext.RequireCompanyId()` (never the
generic Dashboard framework's own `tenantId` parameter, never a client-suppliable widget parameter) and
independently re-checks its own underlying Finance read permission before dispatching (defense-in-depth
beneath the dashboard's own `Finance.Dashboard.Read` gate), since providers call query handlers directly via
MediatR, bypassing the controller-level `[Authorize]` checks Finance queries otherwise rely on exclusively.
No new database tables (query/read-layer additions only). **Financial Reports** (completed 2026-09-03) closes
Phase 7 in full - Trial Balance/Income Statement Summary/Journal Register are exposed as exportable/
schedulable Reporting Engine reports reusing their own already-authoritative queries unchanged (Income
Statement needs zero new provider code - `ReportDefinition` and `DashboardWidget` share one
`IReportDataProvider` registry, so it reuses Financial Dashboard's own provider verbatim); three genuinely new
queries close the gap Financial Dashboard's KPI rollups deliberately left open - `GetBalanceSheetQuery`
(Asset/Liability/Equity as-of-Period snapshot via a new shared `FiscalPeriodAsOfResolver`),
`GetCashFlowStatementQuery` (Indirect Method only, a fixed `AccountCategory`-to-section mapping, reconciled
against actual Cash/Bank movement), and `GetGeneralLedgerDetailQuery` (one Account's own transaction-level
detail with a running balance, the report neither Trial Balance nor Journal Register provides). A security
review found and fixed one issue before merge - an initially-added `Finance.Report.Read` permission meant to
mirror `Finance.Dashboard.Read` was found entirely unwired (unlike `DashboardDefinition`, `ReportDefinition`
has no `RequiredPermission` field to hang it off) and removed as dead/misleading permission surface; IDOR on
the new `AccountId` parameter and Company-scoping on every new query were verified clean. The generic
Reporting Engine admin UI was found to have no parameter-input capability, so - following Trial Balance's own
already-verified precedent instead - three new direct Finance API endpoints plus three new dedicated Vue
views were built (`BalanceSheetView.vue`/`CashFlowStatementView.vue`/`GeneralLedgerDetailView.vue`), mirroring
`TrialBalanceView.vue`'s own exact shape; the new/reused Reporting Engine providers remain a second,
complementary export/scheduling access path. See `docs/specifications/usecases/finance/FinancialReports.md`,
`src/Modules/Finance/README.md`'s own "Financial Reports" section, and CHANGELOG.md's own "Phase 7 — Finance:
Financial Reports" entry for the full write-up. Finance module test suite 714 unit + 540 integration, all
passing, zero regressions; full solution-wide `dotnet test ERP.slnx` 0 failures; `dotnet build ERP.slnx` 0
errors; frontend `npm run type-check`/`npm run build` both 0 errors. **This closes Phase 7 - Finance in full -
no further not-started Phase 7 Finance features remain.**

Frontend ships as
`frontend/src/modules/finance/dashboard/FinancialDashboardView.vue`, a thin consumer of the existing
`DashboardRenderer.vue` with a one-time "Set Up Finance Dashboard" action (Create+11xAddWidget+Activate via
the framework's own existing admin commands - no new seeding infrastructure was introduced, matching the
repo-wide absence of any seeder pattern) and a period-reconfiguration action for the four period-scoped
widgets (`GetDashboardDataQuery` takes no per-request parameters, so period changes persist via
`UpdateDashboardWidgetCommand`, not a request-time override). True per-widget drill-down into Finance list
screens is presentation-only (a static ProviderKey-to-route map), since the framework's own
`DrillDownTargetType` only supports Report/Dashboard targets, not arbitrary screens - documented, not a
defect. Finance module test suite 688 unit + 538 integration, all passing, zero regressions; full
solution-wide `dotnet test ERP.slnx` (23 assemblies) 0 failures; `dotnet build ERP.slnx` 0 errors; frontend
`npm run type-check`/`npm run build` both 0 errors. A dedicated security review found no Critical/High
issues (two Low/Informational notes: rollup queries lean on downstream repositories' own Company filters
rather than an explicit up-front guard on a client-supplied FiscalPeriodId, currently safe but slightly
implicit; `ArgumentException` on a malformed widget parameter surfaces as a generic 500 rather than 400, no
data exposure). **Financial Reports remains the only not-started Phase 7 feature.** **Four
Security Hardening sprints (Phase 3.4, run in parallel with Phase 7 since it is a cross-cutting platform gap,
not a Finance feature) closed Rate Limiting/CORS/Security Headers, Argon2id password hashing, Account
Lockout/brute-force throttling, and Token Revocation via Logout (all 2026-07-26/27)** - the fourth (Token
Revocation) closed a gap found by a repo-wide security audit after General Ledger had already shipped,
continued hardening rather than a re-opened gate. MFA and OIDC external IdP federation remain separate,
larger, not-started sprints, but are **not** blockers for any Phase 7 Finance feature, per the same explicit
decision that already unblocked General Ledger.

Overall Completion

Approximately 60%

Architecture Status

✅ Stable

Build Status

✅ Passing

Test Status

✅ Passing - confirmed by a full `dotnet test ERP.slnx` run after the **Financial Reports** sprint
(2026-09-03), Phase 7's final sprint: every test assembly in the solution reported 0 failures, including
`ERP.Modules.Finance.UnitTests` (714 passing) and `ERP.Modules.Finance.IntegrationTests` (540 passing, both up
from Financial Dashboard's own 688/538 with this sprint's new query/provider tests). The prior "2955 tests across 51
assemblies" headline figure predates both the Tax Posting and Financial Dashboard sprints' own test additions
and was not re-tallied solution-wide as a single number this pass — see CHANGELOG.md's "Phase 7 — Finance:
Exchange Difference Management" entry and
"Phase 7 — Finance: Financial Closing" entry and
"Phase 7 — Finance: Depreciation Management" entry and
"Phase 7 — Finance: Fixed Asset Management" entry and
"Phase 7 — Finance: Budget Management" entry and "Phase 7 —
Finance: Bank" entry and "Phase 7 — Finance: Cash"
entry and "Phase 7 — Finance: Accounts Receivable" entry and "Phase 7 — Finance: Accounts Payable" entry and
"Phase 7 — Finance: Voucher" entry and "Phase 7 — Finance: Journal" entry and "Phase 3.4 — Security
Hardening: Token Revocation via Logout / Logout-All-Sessions" entry and "Phase 7 — Finance: General Ledger"
and "Phase 3.4 — Security Hardening: Account Lockout / Brute-Force Throttling" entry)

Last Updated

2026-09-03 (Phase 7 Finance: **Financial Reports** sprint complete - see the Financial Reports paragraph
above, `docs/specifications/usecases/finance/FinancialReports.md`, `src/Modules/Finance/README.md`'s own
"Financial Reports" section, and CHANGELOG.md's own "Phase 7 — Finance: Financial Reports" entry for the full
write-up. **This closes Phase 7 - Finance in full** - no further not-started Phase 7 Finance features remain.)

2026-09-03 (Phase 7 Finance: **Financial Dashboard** sprint complete - see the Financial Dashboard paragraph
above and CHANGELOG.md's own "Phase 7 — Finance: Financial Dashboard" entry for the full write-up. Financial
Reports is now the only remaining, not-started Phase 7 Finance feature.)

2026-08-29 (Phase 7 Finance: **Exchange Difference Management** sprint complete - `RevaluationRun`/
`RevaluationResult` (Company-owned, header + owned append-only, immutable-once-Posted result collection)
compute and post Foreign Currency Revaluation (Unrealized) and settlement-driven (Realized) exchange
gain/loss. `ExchangeDifferenceCalculationService` (hosted in Domain, the identical documented deviation
`DepreciationCalculationService` already established, since Domain has no ProjectReference to Application) is
a pure, deterministic function set - conversion, away-from-zero rounding, gain/loss classification by
`AccountGroup`, and an always-balanced posting-direction pair - proven correct by 41 unit tests with zero
infrastructure. `RevaluationPreviewService` is the single shared eligibility-and-calculation scan behind the
read-only Preview, the Draft-persisting Create, and the read-only Foreign Currency Balance query, so all
three can never disagree. Every exchange rate is sourced read-only, over HTTP, from the pre-existing Currency
module (`HttpExchangeRateService`, mirroring the existing `HttpCurrencyValidationService` module-boundary
pattern) - this sprint defines no rate master data of its own. Approval is Workflow-driven exactly like
Depreciation/Fixed Asset/Budget: `RevaluationRunWorkflowOutcomeHandler` re-validates every result's
eligibility (Account still Active/posting-allowed, that result's own Fiscal Period still Open, no
already-claimed idempotency key, Exchange Gain/Loss Accounts still valid) *before* any Voucher is created -
the exact ordering the Depreciation sprint's own Critical double-posting bug taught this platform to enforce
- then posts **one consolidated Voucher per Run** (net per Account, plus aggregated Gain/Loss lines) through
the pre-existing `CreateVoucherCommand`/`VoucherPostingService.PostAsync` pipeline, and reverses exclusively
through the pre-existing `ReverseVoucherCommand`; Exchange Difference never creates a Journal Entry and never
mutates `LedgerBalance` directly, independently re-verified by grep across all four layers. Idempotency (at
most one Posted, not-Reversed result per Company/Account/Fiscal Period, or per settlement reference) is
enforced by a real filtered unique index, `UX_RevaluationResult_Company_PostedIdempotencyKey`, not only an
application-layer pre-check. 7 new permissions (`Finance.RevaluationRun.Preview/Create/Read/Submit/Reverse`,
`Finance.ForeignCurrencyBalance.Read`, `Finance.ExchangeGainLoss.Read`) - Reverse is deliberately a separate,
stricter permission from Submit, the same lesson Financial Closing's own security review already applied.
**A dedicated security review found no Critical, High, or Medium findings** - one Low informational note (the
read-only Preview query has no FluentValidation validator of its own; not exploitable, since every downstream
read stays strictly Company-scoped regardless, so left as a backlog item rather than fixed same-sprint).
Frontend: 7 new views under `frontend/src/modules/finance/exchange-difference/` (Dashboard, Foreign Currency
Balance, Revaluation Preview, Revaluation Run History/Detail, Exchange Gain/Loss, Reversal), permission-aware,
mirroring the existing Depreciation/Financial Closing module conventions exactly (including that this
codebase's actual Finance frontend convention is hardcoded English strings and component-level permission
checks rather than router-meta guards or i18n keys - verified against the real Depreciation code before
building, not assumed). See `docs/specifications/usecases/finance/ExchangeDifferenceManagement.md` (including
its own "Known Limitations" section - most notably: no dual-amount ledger, so the "previously carried" rate
is resolved from the last Posted revaluation else the Fiscal Period's opening rate rather than a true
per-transaction historical rate; AP/AR invoices carry no currency in this platform, so Realized recognition
is an explicit command over Cash/Bank settlements rather than an automatic AP/AR event), CHANGELOG.md's own
"Phase 7 — Finance: Exchange Difference Management" entry, and `src/Modules/Finance/README.md`'s own
"Exchange Difference" section for the full write-up. Solution confirmed live via a full `dotnet test
ERP.slnx` run: 2887 → 2955 tests (68 new: 61 unit + 7 integration), zero regressions across all 51 test
assemblies including every pre-existing Finance test; `dotnet build ERP.slnx` 0 errors; frontend `npm run
type-check`/`npm run build` both 0 errors. **This closes Phase 7's Exchange Difference feature** - Tax
posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints, not started in
this pass.

2026-08-28 (Phase 7 Finance: **Financial Closing** sprint complete - `PeriodClosing`/`YearEndClosing`
(Company-owned, one row per Close/Reopen attempt, owned append-only Checklist snapshot) orchestrate the
pre-existing `FiscalYear.CloseFiscalPeriod`/`LockFiscalPeriod`/`ReopenFiscalPeriod`/`PrepareClosing`
transitions - Financial Closing is a control/orchestration capability only, never a second accounting
engine, never touching `LedgerBalance`/`CreateJournalEntryCommand`/`CreateVoucherCommand` anywhere. A fixed,
documented Closing Readiness Checklist (not an invented rule engine) checks every already-shipped Finance
sub-feature's own repository for blocking conditions before Submit; `FiscalYearStatus` finally reaches the
terminal `Closed` value General Ledger's own spec had explicitly deferred (`CompleteYearEndClosing`/
`ReopenYear`, the latter verified to never touch any of its own FiscalPeriods' Status - Business Rule 7).
**Closes Cash Management's own documented gap**: 12 already-shipped Cash/Bank command handlers gain an
additive guard rejecting a new dated transaction against an already-Period-Closed Account. This is the most
cross-cutting Finance sprint to date. **A Critical concurrency bug was found by this sprint's own QA pass and
fixed before merge**: `PERIOD_CLOSING_ALREADY_PENDING`/`YEAR_END_CLOSING_ALREADY_PENDING` - the sprint's own
explicitly-named "critical concurrency requirement" - had no database-level backstop, fixed with a real
filtered unique index (the same pattern Depreciation's own security review already applied). **A dedicated
security review then found and fixed a Medium authorization gap**: Reopen originally shared Close's own
permission/Workflow documentType with no distinct authorization strength, fixed by splitting Submit into
distinctly-permissioned `submit-close`/`submit-reopen` endpoints with a server-side
`CLOSING_TYPE_ENDPOINT_MISMATCH` guard. **A third, unrelated pre-existing migration/model drift from the
Depreciation sprint was also discovered and fixed** while preparing this sprint's own migration (a
corrective migration, `FixDepreciationSchedulePeriodUniqueIndex`). One limitation remains documented, not
fixed: the new unique indexes are a single-database guarantee (the "no inconsistent final state" requirement
is fully satisfied), but `FinanceUnitOfWork` still does not translate the resulting raw exception into a
clean 409 for the losing caller - a pre-existing, module-wide gap, not introduced here. See this file's own
Phase 7 section below, `docs/specifications/usecases/finance/FinancialClosing.md`, and CHANGELOG.md's own
"Phase 7 — Finance: Financial Closing" entry for the full write-up. Solution confirmed live via a full
`dotnet test ERP.slnx` run: 2750 → 2887 tests, zero regressions including every pre-existing Cash/Bank/Fixed
Asset/Depreciation test; `dotnet build ERP.slnx` 0 errors; frontend `npm run type-check`/`npm run build`
both 0 errors.

2026-08-28 (Phase 7 Finance: **Depreciation Management** sprint complete - `DepreciationSchedule`/
`DepreciationRun` (Company-owned, computed-never-stored AccumulatedDepreciation/NetBookValue), Straight-Line/
Declining Balance/Double Declining Balance/Units of Production calculation via a pure, deterministic
`DepreciationCalculationService` (hosted in the Domain layer, a documented deviation since Domain cannot
reference Application in this codebase), Workflow-backed Depreciation Run posting (one consolidated
multi-Asset Voucher per Run) exclusively through the pre-existing `CreateVoucherCommand`/
`VoucherPostingService` pipeline - Depreciation never creates a Journal Entry or mutates a ledger balance
directly. Closes the documented gap Fixed Asset Management's own Risk section flagged: `FixedAssetPostingService
.PostDisposalAsync` now nets Accumulated Depreciation out of Disposal book value via a new, Company-scoped
`IAccumulatedDepreciationQuery` port, fully backward compatible with every already-shipped Fixed Asset
Disposal test. **A Critical double-posting bug** (a real Voucher could be created before the
already-Posted-Period idempotency guard fired) **was found by this sprint's own QA pass and fixed before
merge**; **a dedicated security review then found and fixed three further issues** (a misleading EF index
comment with no real database-level uniqueness enforcement behind it, replaced with a real filtered unique
index; closed-period rejection checked only the Run's header FiscalPeriod instead of each targeted Period's
own; missing Company scoping on the new Accumulated Depreciation query) - **one concurrency limitation
remains documented, not fixed**: a fully concurrent pair of Runs across separate database transactions could
still each post before the new unique index rejects the second update, closing this fully would require
restructuring the shared Voucher-posting transaction boundary every other Phase 7 posting sprint depends on
identically, out of proportion for this sprint alone. See this file's own Phase 7 section below,
`docs/specifications/usecases/finance/DepreciationManagement.md` (including its own "Known Limitations"
section), and CHANGELOG.md's own "Phase 7 — Finance: Depreciation Management" entry for the full write-up.
Solution confirmed live via a full `dotnet test ERP.slnx` run: 2581 → 2750 tests, zero regressions including
every pre-existing Fixed Asset test; `dotnet build ERP.slnx` 0 errors; frontend `npm run type-check`/
`npm run build` both 0 errors.

2026-08-28 (Phase 7 Finance: **Fixed Asset Management** sprint complete - `AssetCategory`/`FixedAsset`
(Company-owned, three append-only history collections - AssetTransferHistory/AssetValuationHistory/
AssetStatusHistory), lifecycle Draft→Acquired→InService→Disposed/Retired, Workflow-backed Capitalization and
Disposal/Retirement (`FixedAssetCapitalizationWorkflowOutcomeHandler`/
`FixedAssetDisposalWorkflowOutcomeHandler`, no Finance-side approve/reject permission, mirroring
`SupplierInvoiceWorkflowOutcomeHandler`), both posting exclusively through the pre-existing
`CreateVoucherCommand`/`VoucherPostingService` pipeline - Fixed Asset never creates a Journal Entry or
mutates a ledger balance directly. See this file's own Phase 7 section below,
`docs/specifications/usecases/finance/FixedAssetManagement.md`, and CHANGELOG.md's own "Phase 7 — Finance:
Fixed Asset Management" entry for the full write-up. A dedicated security review found and fixed two
Low-severity findings same-sprint (no Critical/High); QA found and Infrastructure fixed one EF Core
owned-collection tracking bug (`ValueGeneratedNever()` on the three history collections' Guid keys) before
merge. Solution confirmed live via a full `dotnet test ERP.slnx` run: 2432 → 2581 tests, zero regressions;
`dotnet build ERP.slnx` 0 errors; frontend `npm run type-check`/`npm run build` both 0 errors.

2026-08-27 (Phase 7 Finance: **Budget Management** sprint complete - `BudgetDefinition`/`BudgetVersion`/
`BudgetLine` (Company-owned, Fiscal-Year-scoped planning/control data), Workflow-backed Submit/Approve/Reject
(`BudgetDefinitionWorkflowOutcomeHandler`, no Finance-side approve/reject permission, mirroring Voucher),
Freeze/Revision (supersede-and-replay off a Frozen Version, full history retained, no hard delete), and
Budget vs Actual/Utilization/Variance computed read-only against the pre-existing `LedgerBalance` projection -
Budget never creates a Journal Entry or mutates a ledger balance. See this file's own Phase 7 section below,
`docs/specifications/usecases/finance/BudgetManagement.md`, and CHANGELOG.md's own "Phase 7 — Finance: Budget
Management" entry for the full write-up. Solution confirmed live via a full `dotnet test ERP.slnx` run: 2362
→ 2432 tests, zero regressions; `dotnet build ERP.slnx` 0 errors; frontend `npm run type-check`/`npm run
build` both 0 errors.)

2026-08-23 (Phase 7 Finance: **Bank** sprint complete - Cash Management's structural sibling, covering Bank
Account/Bank Transaction/Bank Statement Import/Bank Reconciliation/Bank Period Closing; see this file's own
Phase 7 section below, `docs/specifications/usecases/finance/BankManagement.md`, and CHANGELOG.md's own
"Phase 7 — Finance: Bank" entry for the full write-up. Solution confirmed live via a full
`dotnet test ERP.slnx` run: 2237 → 2362 tests, zero regressions; `dotnet build ERP.slnx` 0 errors; frontend
`npm run type-check`/`npm run build` both 0 errors.)

2026-08-02 (Phase 7 Finance: **Accounts Receivable** sprint complete - the structural mirror image of
Accounts Payable, on the opposite ledger side: Customer Invoice matched against Sales' own purpose-built
`InvoiceRequest` (not a three-way match, since `InvoiceRequest` already combines
`SalesOrderId`+`ShipmentId`+`CustomerId` at its own `Approved` gate), Collection Status/Aging, Credit/Debit
Notes, and Customer Statement, all posting through Voucher's own already-complete pipeline, never General
Ledger directly; see this file's own Phase 7 section above and
`docs/specifications/usecases/finance/AccountsReceivable.md`/`src/Modules/Finance/README.md` for the full
write-up. Architecture: AR owns customer receivables, AR creates accounting vouchers through Finance's own
existing `CreateVoucherCommand`/`VoucherPostingService`, AR never updates General Ledger directly - verified
zero reference to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the
new `AccountsReceivable/` folders. Workflow integration reused entirely unchanged from the Voucher sprint;
Attachment integration is frontend-only. New `Finance.CustomerInvoice.*`/`Finance.CustomerNote.*`/
`Finance.AccountsReceivable.Read` permissions (9 total). Additive migration `AddAccountsReceivable`. Two
additive fixes to the pre-existing Voucher/AP pipeline tests' own DI containers (registering the new AR
services so MediatR can construct every `ApprovalOutcomeAnnounced` handler). Finance module confirmed live
via a full `dotnet test ERP.slnx` run: 126 unit + 168 integration tests, zero regressions anywhere in the
solution (2152 total); frontend `npm run type-check`/`npm run build` both 0 errors. Prior entries:
2026-08-02 (Phase 7 Finance: **Accounts Payable** sprint complete - Supplier Invoice with header-total-level
Three-Way Matching (Purchase Order/Goods Receipt, read-only via HTTP), Payment Status/Aging, Credit/Debit
Notes, and Vendor Statement, all posting through Voucher's own already-complete pipeline, never General
Ledger directly; see this file's own Phase 7 section above and
`docs/specifications/usecases/finance/AccountsPayable.md`/`src/Modules/Finance/README.md` for the full
write-up. Architecture: AP owns supplier liabilities, AP creates accounting vouchers through Finance's own
existing `CreateVoucherCommand`/`VoucherPostingService`, AP never updates General Ledger directly - verified
zero reference to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the
new `AccountsPayable/` folders. Workflow integration reused entirely unchanged from the Voucher sprint (no
new Workflow-integration code); Attachment integration is frontend-only, zero backend dependency. New
`Finance.SupplierInvoice.*`/`Finance.SupplierNote.*`/`Finance.AccountsPayable.Read` permissions (9 total -
no AP-side approve/reject permission). Additive migration `AddAccountsPayable`. Finance module confirmed
live via a full `dotnet test ERP.slnx` run: 102 unit + 130 integration tests, zero regressions anywhere in
the solution (2090 total); frontend `npm run type-check`/`npm run build` both 0 errors. Prior entries:
2026-08-02 (Phase 7 Finance: **Voucher** sprint complete - an approvable source document
(Payment/Receipt/Contra/Journal) that posts through General Ledger's own already-complete Journal Entry
pipeline once its Workflow approval is Approved (final); see this file's own Phase 7 section above and
`docs/specifications/usecases/finance/Voucher.md`/`src/Modules/Finance/README.md` for the full write-up.
Architecture: Voucher owns the accounting document and its approval, Journal owns the accounting entry,
Ledger owns the balance - Voucher never updates a balance directly, only ever storing a `JournalEntryId`
reference once Posted. First Finance sprint integrating with Workflow (a new Finance-local
`IWorkflowService`/`HttpWorkflowService`, plus `VoucherWorkflowOutcomeHandler` reacting to the pre-existing
shared `ApprovalOutcomeAnnounced` notification - the exact pattern Purchase Order already established) and
Attachment (frontend-only, `AttachmentPanel.vue` with `entity-type="Finance.Voucher"`, zero backend
dependency). New `Finance.Voucher.Create/Read/Submit/Reverse` permissions (4 total - Approve/Reject reuse
Workflow's own pre-existing policies, no Finance-side approve/reject permission). Additive migration
`AddVoucher`. Finance module confirmed live via a full `dotnet test ERP.slnx` run: 78 unit + 92 integration
tests, zero regressions anywhere in the solution (2028 total); frontend `npm run type-check`/`npm run build`
both 0 errors. Prior entries: 2026-08-01 (Phase 7 Finance: **Journal** sprint complete - Journal Type
classification
(`General`/`Adjustment`/`Opening`/`Closing`/`Reversal`) added to General Ledger's own already-complete
`JournalEntry` aggregate, plus a new Journal Register report - see this file's own Phase 7 section above and
`docs/specifications/usecases/finance/Journal.md`/`src/Modules/Finance/README.md` for the full write-up.
Reversal remains system-reserved, assigned only by the pre-existing `CreateReversal`; manual Create defaults
to General so every pre-existing automatic-posting call site needed zero change. Journal Register
(`GetJournalRegisterQuery`) reuses the pre-existing `Finance.JournalEntry.Read` permission - no new
permission surface. One additive migration (`AddJournalType`). Finance module confirmed live via a full
`dotnet test ERP.slnx` run: 60 unit + 78 integration tests, zero regressions anywhere in the solution;
frontend `npm run type-check`/`npm run build` both 0 errors. Prior entries: 2026-07-27 Security Hardening
sprint complete - Token Revocation via Logout / Logout-All-Sessions; see
CHANGELOG.md's own entry and this file's Phase 3.4 section above for the full write-up. **Found by a
repo-wide security audit after General Ledger had already shipped** - continued platform hardening, not a
re-opened gate blocking already-shipped real-money work (that decision was made and closed in full by the
Account Lockout sprint before General Ledger proceeded). Closes `security-standard.md`'s own "Forced
Logout: Supported"/"Token Revocation: Required" requirement, which had no endpoint anywhere in this
platform before this sprint. New `User.RevokeAllSessions()` (idempotent - revokes every currently-active
session, raises one event per session actually revoked, silent no-op for zero/already-inactive sessions),
`LogoutCommand` (revokes one session by its own refresh token via the same hashing/lookup
`RefreshTokenCommandHandler` already used; an unknown or already-revoked token is a successful no-op, never
an error - avoids leaking whether a token was ever valid), and `LogoutAllSessionsCommand` (the
account-compromise "log out everywhere" response). Both new `AuthController` endpoints
(`POST /logout`/`POST /logout-all`) are `[Authorize]`-gated, a deliberately different attribute from this
same controller's existing `Login`/`Refresh` (`[AllowAnonymous]`), since both require an already-
authenticated caller acting only on their own session(s) - no new Permission-module policy needed. Both
commands are `IAuditableCommand`, closing the "Logout... shall be logged" requirement for this one new
action via the existing `AuditBehavior` pipeline (still does not fix `AuditBehavior`'s own pre-existing gap
of never capturing failed-login/lockout events - flagged, not silently expanded into this sprint's scope).
**Explicitly out of scope, documented**: access-token revocation/a denylist - JWTs remain fully stateless,
validated by signature/expiry only; a revoked refresh token stops future token refreshes, never an
already-issued access token's own remaining ≤15-minute lifetime - would need a stateful, e.g.
Redis-backed, revocation check on every request, a meaningful architecture change not attempted here. 4 new
Identity unit tests (`RevokeAllSessions` coverage) + 3 new integration tests (`LogoutIntegrationTests` - a
real revoke-then-fail-to-refresh round trip against a real SQLite `IdentityDbContext`, unknown-token no-op,
cross-user isolation on Logout All). Confirmed live via a full `dotnet test ERP.slnx` run: Identity Unit
43/43, Integration 20/20, solution total 1982 tests across 51 test assemblies (1975 → 1982), zero
regressions anywhere. A dedicated security review confirmed the unknown-token no-op never leaks validity
information, that `LoginCommandHandler`/`RefreshTokenCommandHandler`/Account Lockout/Argon2id/Rate
Limiting/CORS/Security Headers were untouched, and that no new permission surface was introduced beyond
what a self-service, own-session-only action needs. **Phase 3.4 Security Hardening now has four sub-items
closed** (Rate Limiting/CORS/Security Headers, Argon2id, Account Lockout, Token Revocation via Logout) -
MFA and OIDC external IdP federation remain the two still-open, separate, larger, not-started items, not
required before any Phase 7 Finance feature per the standing decision. Prior entries: 2026-07-27 General
Ledger (Phase 7's first real-money feature) and Account Lockout, 2026-07-26 Argon2id password hashing,
2026-07-26 Rate Limiting/CORS/Security Headers, 2026-07-24/25 Chart of Accounts and its Account Category
amendment, 2026-07-24 Cross Dock - see CHANGELOG.md's own entries and Phase 6's/Phase 7's own sections
above for the full write-ups.)

---

# Phase 1 - Core Platform

Status

✅ Completed

Modules

- [x] Identity
- [x] Permission
- [x] Organization
- [x] Workflow
- [x] Audit
- [x] Notification

Remarks

Production Ready

---

# Phase 2 - Master Data

Status

✅ Completed

Modules

- [x] Customer
- [x] Supplier
- [x] Product
- [x] Warehouse
- [x] Currency
- [x] Tax
- [x] Price List

Remarks

Production Ready

---

# Phase 3 - Sales (in progress, split into sub-phases below)

Status

🚧 In Progress

Completed Features

- [x] Quotation
- [x] Sales Order
- [x] Sales Order Approval
- [x] Inventory Reservation
- [x] Shipment
- [x] Sales Return (completed 2026-07-11, see CHANGELOG.md)

Remarks

Remaining Sales scope is tracked under Phase 3.1 and Phase 3.3 below, not as a flat list, since
completion now depends on Platform Foundation Wave 1 (Phase 3.2).

---

# Phase 3.1 - Sales Completion

Status

✅ Completed

Objective

Finish the Sales business features that are unblocked today, now that Rule Engine Foundation exists.

Prerequisites

Rule Engine Foundation (✅ completed 2026-07-12)

Modules / Features

- [x] Invoice Request (completed 2026-07-12, see CHANGELOG.md — closes Sales' own source-document side; Finance's AR itself still does not exist, Phase 7)
- [x] Customer Pricing (completed 2026-07-12, see CHANGELOG.md — `CustomerPrice` aggregate plus a Rule-Engine-backed runtime pricing decision, per the user's non-negotiable "no hardcoded pricing rules" requirement; enhanced same day with a per-Currency `CurrencyId` and a quantity-break `MinQuantity` tier, both mirrored onto the Rule Engine condition set - see CHANGELOG.md's "Quantity Break, Currency, Tax verification" entry)
- [x] Promotion (completed 2026-07-12, see CHANGELOG.md — `Promotion` aggregate (Percentage/FixedAmount/BuyXGetY, Customer/Product eligibility, campaign period) plus a Rule-Engine-backed runtime decision, mirroring Customer Pricing's own design exactly; Priority and Rule versioning are deliberately reused from Rule Engine's own `RuleDefinition.Priority`/`Version`/`CreateNewVersion` rather than rebuilt in Sales)
- [x] Commission (completed 2026-07-12, see CHANGELOG.md and docs/specifications/usecases/sales/Commission.md — a Business Analysis pass authored the missing spec first; two aggregates, `CommissionPlan` (administrative, tiered rate breakpoints mirrored onto Rule Engine Category "Sales.Commission" as one RuleAction per tier) and `CommissionCalculation` (computed one-per-Sales-Order fact, created automatically by `SalesOrderClosedCommissionHandler` reacting to `SalesOrderClosed`); Approve/Reject/Settle/Void are direct permission-gated commands, not Workflow-module integration)

Estimated Complexity

Medium

Blocking Dependencies

None remaining. All four Phase 3.1 features (Invoice Request, Customer Pricing, Promotion, Commission)
are complete. Note: "Campaign" is intentionally absent from this list — module-boundary-standard.md
assigns Campaign to CRM, not Sales; it is tracked under Phase 10 (CRM) instead.

Module Review

✅ Completed (2026-07-12, see CHANGELOG.md's "Sales Module Review (Phase 3 completion)" entry) — a full
architectural review of all 9 Sales aggregates and their frontend against the platform's DDD/CQRS/API/
Permission/Workflow/Event/Test-coverage checklist. Found and fixed a real double-discount bug in
`SalesOrderLineResolver` (Promotion Percentage/FixedAmount was folding its discount into both `UnitPrice`
and `DiscountPercentage`), two lingering bare permission-prefix hold-outs (`Quotation.*` ->
`Sales.Quotation.*`, `Shipment.*` on `ShipmentRequestsController` -> `Sales.ShipmentRequest.*`), and a
minor controller route inconsistency (two `GetDashboard` actions used absolute routes instead of
relative). Added a missing combined-discount-sources test. Solution test count: 622 -> 623 passing, 0
failures. **With this review complete, Phase 3 - Sales is now fully done.**

---

# Phase 3.2 - Platform Foundation Wave 1: Reporting, Dashboard & Import/Export

Status

✅ Completed (Reporting Engine complete 2026-07-12, see CHANGELOG.md's "Platform — Reporting Engine
complete" entry; Dashboard Framework complete 2026-07-12, see CHANGELOG.md's "Platform — Dashboard
Framework complete" entry; Import/Export Framework complete 2026-07-12, see CHANGELOG.md's "Platform —
Import/Export Framework complete" entry. All three Phase 3.2 capabilities are now done. A full
cross-module architecture review of all three capabilities plus the pre-existing frontend production-build
bug was also completed 2026-07-12 — see CHANGELOG.md's "Phase 3.2 Architecture Review" entry. This was the
last step of Phase 3.2; Phase 3.3 is now the current phase.)

Objective

Build shared Reporting, Dashboard, and Import/Export engines once, generically, instead of deferring
a one-off version in every module (this gap has repeated in every phase's changelog since Phase 1).

Prerequisites

None new — consumes existing module read-models/query handlers.

Modules / Capabilities

- [x] Reporting Engine (completed 2026-07-12, see CHANGELOG.md — `ERP.Modules.Reporting`, a new Core
  module: `ReportDefinition`/`ReportExecution`/`ReportSchedule` aggregates, an `IReportDataProvider`
  plugin-registry so any module can register its own data source without Reporting referencing it,
  CSV/Excel(ClosedXML)/PDF(PdfSharpCore) export, Hangfire-backed async/scheduled execution, and one
  demonstration provider — `AuditLogReportDataProvider` — proving the engine end-to-end against the
  Audit Log, a platform capability, not a business module)
- [x] Dashboard Framework (completed 2026-07-12, see CHANGELOG.md — `ERP.Modules.Dashboard`, a new Core
  module: `DashboardDefinition`/`DashboardWidget` (KpiCard/Chart/Table), reusing Reporting Engine's
  `IReportDataProviderRegistry`/`ReportParameterSchemaValidator` directly rather than duplicating a second
  provider abstraction — a module registering one `IReportDataProvider` gets both a report and a dashboard
  widget for free. Two demonstration widgets prove the pipeline end-to-end against platform/Core data:
  `Core.AuditLog` (Reporting's own provider, reused unchanged) and a new `Core.ReportExecutionHistory`
  provider sourcing Reporting Engine's own execution history)
- [x] Import/Export Framework (completed 2026-07-12, see CHANGELOG.md — `ERP.Modules.ImportExport`, a new
  Core module: `ImportBatch`/`ExportBatch` aggregates, an `IImportableEntityProvider`/
  `IImportableEntityProviderRegistry` plugin-registry for the new Import half (validate/preview/commit/
  rollback pipeline, per-row commit so one row's failure never corrupts others, within-file and
  against-existing duplicate detection, CSV/Excel parsing, File-Upload-Security-compliant storage), Export
  reusing Reporting Engine's own `IReportDataProviderRegistry`/exporters directly (no second provider
  abstraction), and one demonstration provider per side — `Core.AuditLog` (Reporting's own provider, reused
  unchanged) for Export, `RolePermissionAssignmentImportProvider` (`Core.RolePermissionAssignment`, bulk
  Role-to-Permission grant assignment) for Import, proving the harder create/rollback pipeline end-to-end
  against a platform/Core concept, not a business module. Rollback is fully implemented for creates; update-
  rollback is an explicitly documented gap for future providers whose commit can update existing data.)

Estimated Complexity

Large

Blocking Dependencies

None to start. This phase blocks: Phase 3.3 (Sales Dashboard/Reports/Analytics) and every later
business phase's own dashboard/report/import-export requirement (Purchase, Finance, etc.).

---

# Phase 3.3 - Sales Dashboard, Reports & Analytics

Status

⬜ Not Started — **deferred** (2026-07-14, see "Revision — 2026-07-14" above). Not blocked technically
(Phase 3.2's engines are ready); deferred by explicit product-sequencing decision so dashboards/analytics
are built once core business modules (Purchase, Inventory, Finance) exist to report on, not before.

Objective

Close Phase 3 completely, using Phase 3.2's shared engines rather than a Sales-specific rebuild.

Prerequisites

Phase 3.2 (Reporting Engine, Dashboard Framework)

Modules / Features

- [ ] Sales Dashboard
- [ ] Sales Reports
- [ ] Sales Analytics

Estimated Complexity

Small

Blocking Dependencies

Phase 3.2 must ship first. No longer next in sequence — resumes after the core business modules
(Purchase, and any others sequenced ahead of it) reach a point with enough cross-module data to report on.

---

# Phase 3.5 - Attachment Foundation

Status

✅ Completed (2026-07-14, see CHANGELOG.md's "Attachment Foundation" entry)

Objective

Deliver the minimum shared, reusable file-attachment capability Phase 4's RFQ/Purchase Order and future
ERP modules need, pulled out of Phase 3.4's "Attachment / Document Storage" line item and built standalone
ahead of Phase 4 rather than as a Purchase-specific feature or the full document-management scope that line
item could have implied.

Prerequisites

None. Runs independently of Phase 3.4's remaining items (Security Hardening) and Phase 3.3.

Modules / Capabilities

- [x] Attachment Foundation (`ERP.Modules.Attachment`, new Core module — `AttachmentFile`/
      `AttachmentVersion` aggregate, a plain `EntityType` string + `EntityId` association so consuming
      modules never require a code change in this module, `IAttachmentFileStorage` local-disk
      implementation with File Upload Security controls, SHA-256 Hash Verification recomputed on every
      download — the one File Storage control neither ImportExport nor Reporting's own local storage
      implements — `IAttachmentVirusScanner` documented no-op hook, `Attachment.File.Upload/Download/Read/
      Delete` permission policies, full `IAuditableCommand` integration on Upload/AddVersion/Delete, soft
      delete only. Proven against all five entities Phase 4/Phase 3 will consume it from —
      `Purchase.Rfq`, `Purchase.PurchaseOrder`, `Sales.SalesOrder`, `MasterData.Customer`,
      `MasterData.Supplier` — via parameterized end-to-end tests, before any of those aggregates exist as
      real Purchase code. Frontend: `AttachmentPanel.vue`, a reusable embeddable widget any future detail
      view mounts unchanged. See `src/Modules/Core/Attachment/README.md` for full detail.)

Estimated Complexity

Small

Blocking Dependencies

None. Unblocks: Phase 4's RFQ/Purchase Order document-attachment prerequisite (now satisfied).

---

# Phase 3.4 - Platform Foundation Wave 2: Production Readiness

Status

🟨 In Progress (Event Bus, Scheduler, Observability, and the container/CI half of DevOps Baseline complete
per the 2026-07-12 "Platform Hardening" pass; Attachment/Document Storage's own checkbox corrected 2026-07-26
- delivered 2026-07-14 as Phase 3.5; Security Hardening's Rate Limiting/CORS/Security Headers AND Argon2id
password hashing, and Account Lockout sub-items complete 2026-07-26/27 (MFA/OIDC remain, not required before
General Ledger per explicit decision) — see CHANGELOG.md for all)

Objective

Close the gaps that make the platform undeployable and unauditable in production before further
business modules are layered on top (identified by the 2026-07-12 architecture review). Retrofitting
these gets more expensive with every additional dependent module.

Prerequisites

None functionally; sequenced after Phase 3.3 so Sales is feature-complete before hardening it once.

Modules / Capabilities

- [x] Event Bus (RabbitMQ via MassTransit, new `ERP.BuildingBlocks.Messaging` — `IIntegrationEvent`/
      `IIntegrationEventPublisher` abstraction, health-checked. Additive only: no existing in-process MediatR
      cross-module notification was migrated onto it yet)
- [x] Scheduler / Job Queue (Hangfire, SQL-Server-backed storage, dashboard at `/hangfire` gated by a new
      `Scheduler.Dashboard.View` permission; one demonstration heartbeat recurring job registered. The
      Workflow/Notification/Inventory escalation-retry-expiry commands this was meant to unblock are not yet
      wired to any recurring job — that remains a follow-up, not part of this pass)
- [x] Attachment / Document Storage (this line item's own capability was delivered standalone as Phase 3.5 -
      Attachment Foundation, completed 2026-07-14, pulled out of this exact line item once it became a
      concrete Phase 4/Purchase prerequisite — see `src/Modules/Core/Attachment/README.md`. Checkbox
      corrected 2026-07-26; the checkbox itself was stale, the capability has existed since 2026-07-14.)
- [ ] Security Hardening - **three of five sub-items complete** (2026-07-26/27): Rate Limiting, CORS
      allow-listing, Security Headers, Argon2id password hashing, and (as of a 2026-07-27 sprint, deliberately
      run *before* General Ledger per an explicit decision - see this file's own "Last Updated" section
      below) **Account Lockout / brute-force throttling** are now done - see CHANGELOG.md's "Phase 3.4 —
      Security Hardening: Account Lockout / Brute-Force Throttling" entry for the full write-up. `User` now
      tracks `FailedLoginAttempts`/`LockedUntil` (structurally independent of `Status` and the existing admin
      `Lock`/`Unlock`), auto-locking for a configurable duration after a configurable number of consecutive
      failed attempts, checked before password verification, self-expiring, never requiring admin action.
      Passwords are hashed with Argon2id
      (`src/Modules/Core/Identity/ERP.Modules.Identity.Infrastructure/Security/Argon2idPasswordHasher.cs`),
      configuration-driven parameters, with existing PBKDF2-format hashes transparently upgraded on next
      login (no forced reset) - the PBKDF2 deviation this line previously flagged is closed. **MFA and OIDC
      external IdP federation remain not started** - no MFA/TOTP code exists anywhere, only a single
      JWT-bearer auth scheme is configured (no OIDC/external IdP). Per the explicit decision that triggered
      the Account Lockout sprint, these two remaining items are **not** required before General Ledger/
      Journal/Voucher/AP/AR - Phase 7's real-money features may proceed while MFA/OIDC remain tracked as
      separate, larger, future sprints. This checkbox stays unchecked as a group until both remaining
      sub-items are done; each is tracked individually in this line's own write-up going forward.
      **A fourth sub-item, discovered by a repo-wide security audit (2026-07-27) rather than the original
      checklist, was closed the same day**: **Token Revocation via Logout / Logout-All-Sessions** (see
      CHANGELOG.md's "Phase 3.4 — Security Hardening: Token Revocation via Logout / Logout-All-Sessions"
      entry) - `security-standard.md`'s own "Forced Logout: Supported"/"Token Revocation: Required" had no
      endpoint anywhere in this platform before this sprint. New `LogoutCommand` (revokes one session by its
      own refresh token, a successful no-op for an unknown/already-revoked token, never an error) and
      `LogoutAllSessionsCommand` (revokes every active session for the caller - the account-compromise "log
      out everywhere" response), both `[Authorize]`-gated (not anonymous like Login/Refresh), no new
      permission needed. Access-token revocation/a denylist remains a separate, larger, explicitly
      out-of-scope gap (JWTs stay stateless, validated by signature/expiry only) - a revoked refresh token
      stops future refreshes, not an already-issued access token's own remaining ≤15-minute lifetime.
      **Also fixed along the way** (2026-07-26/27): the Argon2id sprint's own login integration test surfaced
      a pre-existing latent EF Core tracking bug (`UserSession`'s owned-collection Guid key used the default
      `ValueGeneratedOnAdd` convention, causing every login's new session to be mis-tracked as `Modified`
      instead of `Added` and throw `DbUpdateConcurrencyException` against a real relational provider - never
      caught before since no prior test exercised login against a real `DbContext`). Fixed with
      `ValueGeneratedNever()` plus a schema-neutral migration; the identical bug was then found (by direct
      verification, not just flagged) and fixed the same way in `UserRole`/`UserCompany`, the two other
      owned collections on `User` sharing the exact same client-generated-Guid-key pattern - closing the same
      live risk for role/company assignment to an already-tracked user, not just login's own session path.
- [x] Observability (OpenTelemetry tracing/metrics for ASP.NET Core, HttpClient, EF Core; OTLP export with
      console-exporter fallback; Prometheus `/metrics` scrape endpoint; Serilog enriched with machine name,
      environment, and OpenTelemetry trace/span correlation)
- [x] DevOps Baseline — containerization and CI/CD sub-parts complete: multi-stage `Dockerfile` (non-root),
      `docker-compose.yml` (SQL Server/RabbitMQ/Redis/Prometheus/Jaeger), `.github/workflows/ci.yml`
      (restore/build/test + Docker build gate), and a repo-root `ERP.slnx` covering all 101 existing
      `src/`+`tests/` projects. The "first real database-server migration run" risk is now closed: `dotnet ef
      database update` was run against a real containerized SQL Server 2022 (Identity module) in this sandbox
      and confirmed the `identity` schema/tables were created — see CHANGELOG.md for the exact verification
      steps and its one caveat (existing design-time `IDesignTimeDbContextFactory` implementations hardcode
      `Trusted_Connection=True`, incompatible with the container's SQL-auth-only setup, worked around via
      `dotnet ef database update --connection` without editing any module file). A lint/security-scan CI gate
      was not added in this pass.

Estimated Complexity

Extra Large (largest phase in this roadmap — six independent infrastructure workstreams)

Blocking Dependencies

None block starting. This phase blocks: any production pilot of work built so far, and de-risks every
subsequent phase's cross-module event integration (Purchase <-> Inventory, Sales <-> Finance).

---

# Phase 4.5 - Inventory Stock Ledger Foundation

Status

✅ Completed (2026-07-16, see CHANGELOG.md's "Inventory Stock Ledger Foundation" entry)

Objective

Close Phase 4's Goods Receipt prerequisite recorded in the "Revision — 2026-07-14" note above: replace
`StockItem.Receive`'s own documented placeholder role for Receipt specifically with a production-ready,
auditable posting path, without building the full Phase 5 Inventory module or Purchase's own Goods Receipt
document. Follows the exact "minimal Foundation ahead of its consumer" precedent Phase 3.5 (Attachment) set.

Prerequisites

None. Runs independently of Phase 4's own Purchase Order (already completed) and does not require any
change to Purchase's existing aggregates.

Modules / Capabilities

- [x] Inventory Stock Ledger Foundation (`Inventory.Transactions`, a new sibling area inside the existing
      `ERP.Modules.Inventory.*` projects — `InventoryTransaction` aggregate, Company-owned, sibling to
      `StockItem`/`InventoryReservation`: one immutable, append-only ledger entry per posted movement,
      consolidating "Inventory Stock Ledger"/"Stock Movement"/"Inventory Transaction" into one concept
      rather than three near-duplicate aggregates (see `docs/specifications/usecases/inventory/
      StockLedgerFoundation.md`'s own explicit reasoning). `IInventoryPostingService.PostReceiptAsync` is
      the one fully-implemented, idempotent-by-`(ReferenceType, ReferenceId, ProductId, WarehouseId)`
      posting path — reuses `StockItem.Receive`/`AdjustOnHand` unchanged (no new `StockItem` domain method),
      posting both the ledger entry and the `StockItem` balance change in one `SaveChangesAsync`.
      `PostIssueAsync`/`PostAdjustmentAsync` are interface-only/placeholder this pass per explicit
      instruction, throwing a documented `NotSupportedException`. Stock Balance Calculation
      (`GetStockBalanceQuery`/`IStockBalanceReadStore`) aggregates on-hand/reserved/available quantity
      across every lot-scoped `StockItem` row for a Product/Warehouse — additive to, not a replacement for,
      the existing per-lot `GetProductStockQuery`. Reservation integration required no new code — Reserved
      Quantity continues to be maintained entirely by the existing `InventoryReservation` aggregate; the
      balance query simply reads it alongside On-Hand. New `Inventory.Transaction.Create`/`Read` permissions
      (owning-module-named, not consumer-named, since this is a foundation for multiple future consumers,
      unlike the pre-existing consumer-named `Sales.Inventory.*`). 17 new tests (4 unit — `InventoryTransaction`
      factory guard clauses; 13 integration — repository round-trip/`GetByReferenceAsync`, the true
      end-to-end posting pipeline including idempotency and the new-lot-vs-existing-lot decision, Stock
      Balance aggregation, `PostIssueAsync`/`PostAdjustmentAsync` throwing `NotSupportedException`, and the
      permission-policy reflection tests) — solution total ~1000 → ~1020, zero regressions.)

Estimated Complexity

Medium

Blocking Dependencies

None to start. Unblocks: Phase 4's own Goods Receipt feature, which can now call
`POST /api/v1/inventory/transactions/receipts` through Inventory's public REST API.

---

# Phase 4 - Purchase

Status

🚧 In Progress — **scope revised 2026-07-14** (see "Revision — 2026-07-14" above): this phase now covers
the transactional core only. Vendor Evaluation, Supplier Contract, Purchase Dashboard, and Purchase Reports
are explicitly deferred out of this phase (not dropped from the roadmap — they follow the same
core-modules-before-dashboards/analytics reasoning as Phase 3.3) and are not tracked below; see Backlog.md.

Objective

Complete the transactional procurement core that Sales/Inventory already assume exists: Purchase Request →
RFQ → Supplier Quotation → Purchase Order → Goods Receipt → Purchase Return.

Prerequisites

Phase 3.5 - Attachment Foundation (✅ Completed 2026-07-14 — satisfies RFQ/Purchase Order document
attachment). Event Bus for Purchase-to-Inventory choreography (✅ already completed in Phase 3.4).

Features

- [x] Purchase Request (completed 2026-07-14, see CHANGELOG.md — `ERP.Modules.Purchase`, new top-level
      Purchase module: `PurchaseRequest` aggregate mirroring Sales' own `Quotation` shape exactly (Create/
      AddLine/Submit/Approve/Reject/Cancel, one domain event per transition), Priority/RequiredDate/
      CostCenter/BudgetReference/Department header fields, owned `PurchaseRequestLine` collection
      (Product/Quantity/Warehouse, no pricing yet). Integrates with Organization (new
      `IDepartmentValidationService`, closing a gap Sales itself left open), Product, Warehouse (both
      mirroring Sales' own validation-port pattern), the Workflow module (simple single-source-of-truth
      pattern — `Quotation`/`SalesReturn`'s own approach, not `SalesOrderApproval`'s richer one — since
      nothing in this feature's requirements needs parallel/delegation/escalation), Notification (notifies
      the requester on Approve/Reject), and Attachment Foundation (`EntityType = "Purchase.PurchaseRequest"`,
      proven via new `[Theory]` cases added to Attachment's own test suite). 27 new tests (15 unit + 12
      integration, including a full Create→Submit→Workflow-outcome→Notification end-to-end test) plus 2
      new Attachment theory cases — solution total 833 → 862, zero regressions. See
      `src/Modules/Purchase/README.md`.
- [x] RFQ (completed 2026-07-15, see CHANGELOG.md — `Rfq` aggregate (Company-owned, sibling to
      `PurchaseRequest`): Create from one or more Approved Purchase Requests (lines derived and summed by
      `(ProductId, WarehouseId)` via `RfqLineDerivation`, never hand-typed), multi-Supplier invitation
      (Draft-only), RFQ Numbering generated in-module (`IRfqNumberGenerator` — no Document Number module
      exists despite PRODUCT.md/ROADMAP.md/MODULES.md listing one under Phase 1; PROGRESS.md's own
      completed-module checklist never included it, so none was invented per MODULES.md's own rule),
      Expiration Date with a lazy (no background sweep) Expired transition applied by every command handler
      before its own guard check, Status (Draft/Sent/Closed/Expired/Cancelled), Cancellation (Draft/Sent),
      Revision (Application-layer orchestration — supersede-and-replay, new `RFQ-###-R{n}` code, a required
      fresh `NewExpirationDate`), and RFQ History (one domain event per transition plus the `PreviousRfqId`
      chain). Full Business Analysis + Architecture Notes authored first in
      `docs/specifications/usecases/purchase/RFQ.md` — the first Purchase feature to follow the
      CLAUDE.md-mandated BA → Architecture → Implementation workflow before coding, unlike Purchase Request.
      Integrates with Purchase Request (same-module read), Supplier (new `ISupplierValidationService`),
      Attachment Foundation (`EntityType = "Purchase.Rfq"`, already proven ahead of this feature),
      Notification (notifies invited Suppliers on Send), and Audit. Does not use Workflow — RFQ transitions
      are direct, permission-gated Purchase Officer actions, not a multi-party approval chain. A security
      review of the new handlers found and fixed a cross-company IDOR gap (`RfqCompanyGuard
      .EnsureBelongsToCompany`, locked in by two regression tests) before this feature was considered done;
      the same gap remains on Purchase Request's own handlers, out of this pass's scope. 78 new tests (44
      unit + 34 integration) — solution total 862 → 913, zero regressions. See `src/Modules/Purchase/README.md`.
- [x] Supplier Quotation (completed 2026-07-15, see CHANGELOG.md — `SupplierQuotation` aggregate
      (Company-owned, sibling to `Rfq`): the system's own record of a Supplier's response to an RFQ -
      Unit Price/Discount/Tax/Currency/Delivery Lead Time/Valid Until/Incoterms/Payment Terms/Remarks, one
      or more lines whose products must all appear on the referenced Rfq's own lines. Status lifecycle
      (Draft/Submitted/Accepted/Rejected/Expired/Cancelled) mirrors Purchase Request/Quotation, not RFQ -
      Submit starts a real Workflow approval instance and `SupplierQuotationWorkflowOutcomeHandler` is the
      only place Accept/Reject are applied, since accepting a Supplier's offer is a commitment-adjacent
      decision worth review (unlike RFQ's own unilateral actions). Revision reuses RFQ's exact
      supersede-and-replay mechanism via a newly-shared `RevisionCodeGenerator` (extracted from RFQ's own
      original copy to avoid duplicating the identical suffix algorithm). Comparison
      (`CompareSupplierQuotationsQuery`) computes price/delivery/lead-time facts across every non-Cancelled
      quotation for one RFQ and scores them via the pluggable `ISupplierQuotationScoringPolicy` port under
      caller-supplied weights - satisfying "never hardcode supplier selection" and "selection policy must
      support future Rule Engine integration": the shipped `DefaultSupplierQuotationScoringPolicy` is a pure
      min-max-normalize-then-weight algorithm, and Recommended Supplier is a computed suggestion only, never
      an automatic decision. Integrates with Rfq (same-module read, validates Supplier invitation membership
      and line-product membership), Currency/Tax (two new Purchase-owned validation ports mirroring Sales'
      own), Supplier (reuses RFQ's existing `ISupplierValidationService` unchanged), Attachment Foundation
      (`EntityType = "Purchase.SupplierQuotation"`, proven via 3 new Attachment `[Theory]` cases),
      Notification, Workflow, and Audit. Applied RFQ's own security-review lesson proactively this time -
      `SupplierQuotationCompanyGuard.EnsureBelongsToCompany` was written into every load-by-id handler from
      the start, plus a defense-in-depth Company filter inside the comparison query; an independent security
      review pass found no findings. 82 new tests (25 unit + 54 integration + 3 Attachment theory cases) —
      solution total 913 → 960, zero regressions. See `src/Modules/Purchase/README.md`.
- [x] Purchase Order (completed 2026-07-15, see CHANGELOG.md — `PurchaseOrder` aggregate (Company-owned,
      sibling to `SupplierQuotation`): two creation paths sharing one aggregate factory -
      `CreatePurchaseOrderFromSupplierQuotationCommandHandler` (source quotation must be `Accepted`, every
      line traced back to one of its own lines, Supplier/Currency/ExchangeRate/pricing copied and frozen) and
      `CreateManualPurchaseOrderCommandHandler` (no source document, every field validated directly,
      mirroring Purchase Request's/RFQ's own direct-entry pattern). `SourceSupplierQuotationId`
      (nullable)/`BuyerId`/`BuyerName`/`PreviousPurchaseOrderId`/`CurrencyId`/`ExchangeRate`/
      `ExpectedDeliveryDate`/`Incoterms`/`PaymentTerms`/`Remark`/`Status`
      (Draft/Submitted/Approved/Rejected/Cancelled - `PartiallyReceived`/`Closed` deliberately not introduced
      this pass, no command transitions into them) plus owned `PurchaseOrderLine`
      (`SourceSupplierQuotationLineId`/`ProductId`/`WarehouseId`/`Quantity`/`UnitPrice`/`DiscountPercentage`/
      `TaxProfileId`/`LineTotal`/`ReceivedQuantity` - the last reserved schema for a future Goods Receipt
      feature, never mutated by any command in this pass). Partial Order: a new
      `IPurchaseOrderSearchReadStore.GetOrderedQuantityAsync` computes each Supplier Quotation line's
      outstanding quantity at read/validation time (sum of non-Cancelled Purchase Order lines referencing
      it) - never stored on or synced back to `SupplierQuotation` itself
      (one-aggregate-one-transaction, `module-boundary-standard.md`); more than one Purchase Order may
      reference the same Supplier Quotation over time as outstanding quantity permits, and a new nested
      `GET /api/v1/purchase/supplier-quotations/{id}/outstanding-lines` endpoint exposes this to the Buyer.
      Approval is always Workflow-driven (`PurchaseOrderWorkflowOutcomeHandler`, no direct Approve/Reject
      endpoint) exactly like Purchase Request/Supplier Quotation; Cancel is available from Draft/Submitted/
      **and Approved** (a deliberate divergence, since a Buyer may still need to call off an order after
      Approval as long as nothing has been received against it). Revision mirrors Supplier Quotation's own
      mechanism exactly (shared `RevisionCodeGenerator`, no third copy), and because Cancelled orders are
      excluded from the outstanding-quantity sum, a Revision never double-counts against its source
      quotation. Reuses every existing Purchase-owned cross-module port unchanged (no new HTTP client port
      needed) and Attachment Foundation's already-reserved `Purchase.PurchaseOrder` EntityType (its first
      real consumer). Applied RFQ's/Supplier Quotation's own security-review lesson proactively again -
      `PurchaseOrderCompanyGuard.EnsureBelongsToCompany` written into every load-by-id handler from the
      start. 40 new tests (20 unit + 20 integration) - solution total 960 → ~1000, zero regressions. See
      `src/Modules/Purchase/README.md`.
- [x] Goods Receipt (completed 2026-07-16, see CHANGELOG.md — `GoodsReceipt` aggregate (Company-owned,
      sibling to `PurchaseOrder`): created exclusively from an Approved Purchase Order (no manual path, no
      Revision — a deliberate divergence from Purchase Order's own two-path/Revision shape, since neither
      was requested for this feature), `PurchaseOrderId`/`ReceiverId`/`ReceiverName`/`ReceiptDate`/
      `InspectionStatus` (Pending/Passed/Failed, recordable only while Draft)/`Remark`/`Status`
      (Draft/Submitted/Received/Cancelled — no separate Approved/Rejected pair; the Workflow module's
      positive outcome *is* physical receipt completion) plus owned `GoodsReceiptLine`
      (`SourcePurchaseOrderLineId`/`ProductId`/`WarehouseId`/`Quantity`/`LotNumber`/`BatchNumber`/
      `SerialNumbers`/`Remark` — Lot/Batch are real pass-through integration to Inventory's own posting
      call, Serial Numbers are captured-only placeholder, not yet forwarded). Partial Receipt/Multiple
      Receipts/Remaining Quantity mirror Purchase Order's own outstanding-quantity mechanism exactly — a new
      `IGoodsReceiptSearchReadStore.GetReceivedQuantityAsync` computes each Purchase Order line's remaining
      quantity at read/validation time (never written back to `PurchaseOrder`/`PurchaseOrderLine`, which
      remain exactly as documented — `ReceivedQuantity` still unused/reserved). **Inventory integration**: a
      new Purchase-owned `IInventoryPostingService`/`HttpInventoryPostingService` HTTP port (a distinct
      type from Inventory's own identically-named Application-layer interface, no shared library) calls
      Inventory's `POST /api/v1/inventory/transactions/receipts` **once per `GoodsReceiptLine`, not per
      document** (`ReferenceType = "Purchase.GoodsReceiptLine"`, `ReferenceId = line.Id` — a deliberate
      correction over a naive per-document reference, since two lines can share the same Product/Warehouse
      with different lots and Inventory's own idempotency key would otherwise treat the second as a
      duplicate). `GoodsReceiptWorkflowOutcomeHandler` posts every line only after Submit's Workflow
      approval is finally Approved, and only then transitions to Received — Purchase never touches an
      Inventory table or DbContext directly, satisfying this task's own "Purchase must never directly
      modify inventory tables" / "consume Inventory through application interfaces" rules structurally. A
      partial-posting failure leaves the receipt `Submitted` (not silently `Received`), safe to retry
      thanks to per-line idempotency on Inventory's own side. Attachment Foundation's `Purchase.GoodsReceipt`
      EntityType needed a follow-up `[Theory]` case addition (not pre-reserved, unlike `Purchase.PurchaseOrder`).
      Applied every prior Purchase document's own security-review lesson proactively —
      `GoodsReceiptCompanyGuard.EnsureBelongsToCompany` written into every load-by-id handler from the
      start. 35 new tests (13 unit + 19 integration + 3 new Attachment `[Theory]` cases) — solution
      total ~1020 → ~1055, zero regressions. See `src/Modules/Purchase/README.md`.
- [x] Purchase Return (completed 2026-07-16, see CHANGELOG.md — `PurchaseReturn` aggregate (Company-owned,
      sibling to `GoodsReceipt`): created exclusively from a **Received** Goods Receipt (no manual path, no
      Revision — the same simplicity Goods Receipt itself established one document up the chain).
      `GoodsReceiptId`/`PurchaseOrderId` (copied)/`SupplierId` (resolved two hops away, via the Goods
      Receipt's own `PurchaseOrderId`, never a third independent input)/`ReturnReason`/`ReturnDate`/`Remark`/
      `Status` plus owned `PurchaseReturnLine` (`SourceGoodsReceiptLineId`/`ProductId`/`WarehouseId`/
      `Quantity`/`LotNumber`/`BatchNumber` — all four copied from the source receipt line, never
      independently selected, since a return departs from wherever the goods actually were). Partial
      Return/Multiple Returns/Remaining Quantity mirror Goods Receipt's own outstanding-quantity mechanism
      exactly, one document further down the chain (`IPurchaseReturnSearchReadStore
      .GetReturnedQuantityAsync`, never written back to `GoodsReceipt`/`GoodsReceiptLine`). **The one
      structural difference from every prior Purchase workflow-outcome handler**: `Status`
      (`Draft/Submitted/Approved/Returned/Cancelled`) deliberately keeps `Approved` (an authorization
      decision, applied by `PurchaseReturnWorkflowOutcomeHandler` on a final Workflow outcome) and `Returned`
      (physical execution) as two independently observable states — `Returned` is reached only via a
      distinct `CompletePurchaseReturnCommand` (`Purchase.PurchaseReturn.Complete` permission), never
      automatically from the Workflow outcome. **Inventory integration**: reuses the same Purchase-owned
      `IInventoryPostingService` HTTP port Goods Receipt introduced, now exercising its second method,
      `PostIssueAsync` — which required **activating Inventory's own `PostIssueAsync`** (Phase 4.5 had
      shipped it as an interface-only `NotSupportedException` placeholder, since no consumer needed it yet):
      `InventoryTransaction.CreateIssue` (mirrors `CreateReceipt`), and a real `InventoryPostingService
      .PostIssueAsync` implementation reusing the existing `StockItem.AdjustOnHand` unchanged (negative
      delta) — no new `StockItem` domain method was introduced. `CompletePurchaseReturnCommandHandler` posts
      one Issue transaction per line (`ReferenceType = "Purchase.PurchaseReturnLine"`, `ReferenceId =
      line.Id` — the same per-line-not-per-document reasoning Goods Receipt's own Receipt posting already
      established) and only calls `MarkReturned()` once every line succeeds; a partial-posting failure
      leaves the return `Approved`, safe to retry via Inventory's own per-line idempotency. Purchase never
      touches an Inventory table or DbContext directly anywhere in this feature — confirmed via direct grep.
      Attachment Foundation's `Purchase.PurchaseReturn` EntityType needed a follow-up `[Theory]` case
      addition. Applied every prior Purchase document's own security-review lesson proactively from the
      start. 33 new Purchase tests (14 unit + 19 integration) + 3 new Attachment `[Theory]` cases + 5
      Inventory tests (2 new unit + 3 net new integration, replacing the obsolete
      `PostIssueAsync_Should_ThrowNotSupported` placeholder test with real behavior coverage) — solution
      total ~1055 → ~1096, zero regressions. **This closes Phase 4's entire transactional core**: Purchase
      Request → RFQ → Supplier Quotation → Purchase Order → Goods Receipt → Purchase Return. See
      `src/Modules/Purchase/README.md` and `src/Modules/Inventory/README.md`'s own addendum.)

Estimated Complexity

Large

Blocking Dependencies

None remaining. Purchase Request/RFQ/Supplier Quotation/Purchase Order/Goods Receipt/Purchase Return are all
complete — Phase 4's transactional core is fully closed. Vendor Evaluation, Supplier Contract, Purchase
Dashboard, and Purchase Reports remain explicitly deferred per the "Revision — 2026-07-14" note above, not
part of this phase's own remaining scope.

---

# Phase 5 - Inventory (full build-out)

Status

🟡 In Progress

Features

- [ ] Stock Ledger (checkbox stale - the Inventory Stock Ledger Foundation was already built as its own
      separately-tracked Phase 4.5 sprint, ahead of this phase, to unblock Goods Receipt; not re-checked
      here since only Cycle Count was in this sprint's scope)
- [x] Stock Adjustment (2026-07-16) - Adjustment Request (multi-line), Positive/Negative Adjustment,
      Adjustment Reason, Approval Workflow, Adjustment Posting, Reference Document (optional, unvalidated
      metadata), Attachment, Remarks. Reused `IInventoryPostingService.PostAdjustmentAsync` completely
      unchanged (activated in the Cycle Count sprint) - zero posting-service changes needed. See
      `docs/specifications/usecases/inventory/StockAdjustment.md` and `src/Modules/Inventory/README.md`'s
      own "Stock Adjustment" addendum.
- [x] Stock Transfer (2026-07-16) - Warehouse to Warehouse transfer, Bin to Bin transfer (documented as
      unvalidated, descriptive Zone metadata only - no bin-level Inventory Stock Ledger granularity exists
      to enable), Partial Transfer, Transfer Request, Transfer Approval, Transfer Posting, Transfer Status,
      Transfer Date, Transfer Reason, Attachment, Remarks. Reused
      `IInventoryPostingService.PostIssueAsync` + `PostReceiptAsync` completely unchanged (both already
      activated - Purchase Return / Phase 4.5) - zero posting-service changes needed. See
      `docs/specifications/usecases/inventory/StockTransfer.md` and `src/Modules/Inventory/README.md`'s own
      "Stock Transfer" addendum.
- [x] Cycle Count (2026-07-16) - Cycle Count Plan/Task, Count Sheet, Physical Count, Variance Calculation,
      Approval (Workflow-driven), Recount, Adjustment Proposal. Activated
      `IInventoryPostingService.PostAdjustmentAsync` (previously a Phase 4.5 placeholder) as the necessary
      prerequisite. See `docs/specifications/usecases/inventory/CycleCount.md` and
      `src/Modules/Inventory/README.md`'s own "Cycle Count" addendum.
- [x] Lot (as a first-class aggregate, not a string) (2026-07-16) - Lot Number, Lot Creation, Lot Expiration
      Date, Manufacturing Date, Supplier Lot Number, Lot Status (Active/Quarantined/Recalled/Expired/
      Closed), Lot Traceability, Lot Inquiry, Lot Reservation, Lot Availability, Lot History. No `LotId`
      foreign key was added to `StockItem`/`InventoryTransaction`, and `IInventoryPostingService` was not
      modified at all - correlation is by the natural key `(CompanyId, ProductId, LotNumber)` only, per
      "Lot shall not duplicate Stock Ledger" + "Lot lifecycle is independent from Inventory Transactions".
      See `docs/specifications/usecases/inventory/LotManagement.md` and
      `src/Modules/Inventory/README.md`'s own "Lot Management" addendum.
- [x] Batch (2026-07-16) - Batch Number, Batch Creation, Manufacturing Date, Expiration Date, Supplier Batch
      Number, Batch Status (Active/Quarantined/Recalled/Expired/Closed), Batch Traceability, Batch
      Availability, Batch Reservation, Batch Inquiry, Batch History. Mirrors Lot Management's own shape
      one-for-one, plus an optional `LotId` reference ("Batch references Lot where applicable" - a genuine
      FK between two Inventory-owned master-data aggregates, distinct from the Stock Ledger's own
      natural-key-only correlation). Discovered and fixed a real gap while writing this sprint's own
      tests: `BatchNumber` never fully propagated through `PostIssueAsync`/`PostAdjustmentAsync` (only
      `PostReceiptAsync` carried it) - added as optional, backward-compatible parameters so "Inventory
      Transactions reference Batch by business key" holds for Issue/Adjustment transactions too, not only
      Receipts. See `docs/specifications/usecases/inventory/BatchManagement.md` and
      `src/Modules/Inventory/README.md`'s own "Batch Management" addendum.
- [x] Serial Number (as a first-class aggregate, not a string list) (2026-07-17) - Serial Number, Serial
      Creation, Product Association, Lot Association (optional), Batch Association (optional), Serial
      Status (Active/Quarantined/Recalled/Expired/Closed), Serial Traceability, Serial Availability, Serial
      Reservation, Serial Inquiry, Serial History. The third and final planned promotion of a Stock Ledger
      identifier into a first-class aggregate (after Lot and Batch). Required one genuinely new piece of
      Stock Ledger surface: `InventoryTransaction` gained an optional `SerialNumbers` business key (no
      serial-level key existed anywhere in the ledger before this sprint, unlike Lot/Batch) - a small,
      additive, backward-compatible extension to `IInventoryPostingService`/`PostGoodsReceiptCommand`/
      `PostGoodsIssueCommand`, mirroring the same discipline the Batch Management sprint established.
      Serial Availability is derived from transaction history (net In/Out quantity), not read from
      `StockItem`, since no per-serial Stock Ledger row exists. See
      `docs/specifications/usecases/inventory/SerialNumberManagement.md` and
      `src/Modules/Inventory/README.md`'s own "Serial Number Management" addendum.
- [x] Inventory Costing (not on the original Phase 5 checklist - added by explicit sprint instruction)
      (2026-07-17) - Inventory Valuation, Cost Layer, Average Cost, FIFO Cost, Standard Cost, Cost
      Recalculation, Cost Adjustment, Inventory Value History, Cost Inquiry. Structurally different from
      Lot/Batch/Serial: a monetary-valuation computation layer, not another master-data identity. Three new
      aggregates (`CostingPolicy`, `CostLayer`, `CostAdjustment`); `InventoryTransaction` gained an optional
      `UnitCost` (mirroring the Batch/Serial additive-extension pattern, except never on `PostIssueRequest`
      since Issue cost is always derived, never caller-supplied). `CostRecalculationService` is a pure,
      I/O-free replay of Inventory Transaction history into FIFO layers or a moving average, run by
      `RecalculateCostCommandHandler` as a full replace (never incremental) - proven reproducible by tests
      that recalculate twice and assert identical results, both at the pure-function level and after a full
      database round-trip. Standard Cost is never replayed - it is a live on-hand-quantity x StandardCost
      valuation computed at query time. See
      `docs/specifications/usecases/inventory/InventoryCosting.md` and `src/Modules/Inventory/README.md`'s
      own "Inventory Costing" addendum.
- [ ] ABC Analysis
- [ ] Warehouse Dashboard
- [ ] Inventory Reports

Remarks

Inventory Foundation already exists (Reservation, basic StockItem, Stock Ledger, Cycle Count, Stock
Adjustment, Stock Transfer, Lot Management, Batch Management, Serial Number Management, Inventory Costing).
Expand into the full module.

Prerequisites

Phase 3.4 (Event Bus for Transfer/Adjustment choreography with Phase 6 Warehouse Management)

Estimated Complexity

Large

Blocking Dependencies

None to start. Is itself a blocking dependency of Phase 4's Receiving feature and Phase 6 (Warehouse
Management).

---

# Phase 5.8 - Inventory Finance Readiness

Status

🟢 Complete (2026-07-17)

Objective

Remediate the two Critical gaps flagged by the Chief Architect's Inventory Module Acceptance Review
(performed immediately after Phase 5 sign-off): Inventory Costing had no integration surface for a future
Finance module to build Journal Entries from, and no Costing aggregate carried a currency - a direct gap
against this platform's own "Multi Currency" requirement. This is a remediation sprint, explicitly **not**
the Finance module itself.

Features

- [x] Finance integration hooks (2026-07-17) - `InventoryTransactionPosted` gained a nullable `UnitCost`
      field; `CostingPolicyRecalculated` replaced by `InventoryValuePosted` (full valuation payload);
      `CostAdjustmentCreated` replaced by `InventoryCostAdjusted` (full payload). All three publish through
      the Inventory module's own already-existing MediatR domain-event dispatch - no new publishing
      infrastructure, no Finance DbContext reference, no Journal Entry or GL Account created anywhere.
- [x] Currency support (2026-07-17) - optional, additive `CurrencyId` added to `CostingPolicy`, `CostLayer`,
      `CostAdjustment`; new Inventory-local `ICurrencyValidationService` (mirrors Purchase's/Sales' own
      port exactly); Inventory Valuation now surfaces `CurrencyId` on every response. See
      `docs/specifications/usecases/inventory/InventoryFinanceReadiness.md` and
      `src/Modules/Inventory/README.md`'s own "Inventory Finance Readiness" addendum.

Remarks

Inventory remains fully independent of Finance - this sprint only adds the contract a future Finance module
will subscribe to. Measured: Inventory Unit 169 → 179 (+10), Inventory Integration 197 → 202 (+5); full
solution suite re-run afterward with 0 failures across every module.

Prerequisites

Phase 5 (Inventory Costing must exist first - it is the sprint being remediated).

Blocking Dependencies

None. Removes two of the blocking gaps a future Phase 7 - Finance would otherwise hit when integrating with
Inventory Costing (GL posting hook, currency-aware valuation); does not itself unblock Phase 7 in full (no
GL Account/Journal Entry exists yet - that remains Phase 7's own scope).

---

# Phase 6 - Warehouse Management

Status

✅ Completed (Bin / Location Management complete 2026-07-19; Warehouse Task complete 2026-07-20; Barcode
Foundation and RF Device Foundation both complete 2026-07-20, both built as Platform capability modules -
`src/Modules/Core/Barcode` and `src/Modules/Core/RfDevice`; Put-away complete 2026-07-20, built as a
same-module companion to Warehouse Task; Picking complete 2026-07-23, built as a header/owned-lines
companion to Warehouse Task alongside Put-away; Wave Picking complete 2026-07-23, a pure grouping-and-release
layer over Picking's own Pick Lists; Cross Dock complete 2026-07-24, reusing Put-away's own
confirmation-and-exception mechanic extended to a three-way confirmation - see CHANGELOG.md's own entries for
each. **All eight Phase 6 sprints are now done - Phase 6 is fully closed.**)

Objective

Build the physical-operations module MODULES.md lists as distinct from Inventory — currently only
informally represented inside Sales' Shipment Detail screen (Picking/Packing sections).

Prerequisites

Phase 5 (needs Lot/Batch/Serial as real entities and a Bin/Location model to allocate against)

Features

- [x] Bin Location (2026-07-19) - new top-level `ERP.Modules.WarehouseManagement` module (sibling to
      Inventory/Purchase/Sales, new `warehouse_management` schema). `Bin` aggregate (Company-owned, flat):
      `WarehouseId` (validated, immutable)/`Code` (unique per Warehouse)/`ZoneCode`/`AisleCode`/`RackCode`/
      `ShelfCode` (required, independently-indexed location path - deliberately not promoted to four
      separate aggregates, since none of them need an independent lifecycle/status/capacity of their own
      this sprint)/`BinType`/`Status` (Active/Blocked/Full/Maintenance/Inactive, explicit-command
      transitions only)/`CapacityMaxQuantity`/`CapacityUnitOfMeasure`/`Remark`. **Bin never owns inventory
      quantities** - Inventory's Stock Ledger remains the sole source of truth; this sprint makes zero calls
      into Inventory (a Foundation sprint, shipped standalone ahead of its consumers, exactly like Phase 3.5
      Attachment Foundation and Phase 4.5 Inventory Stock Ledger Foundation). `IsAvailable` is a
      Status-derived computed property (Active only) - an honest interim definition until a future Inventory
      sprint adds an optional `BinId` reference. No Workflow integration - direct, permission-gated
      Warehouse Supervisor CRUD, mirroring Warehouse/Product/Customer/Supplier master data. New
      `WarehouseManagement.Bin.Create/Read/Update/ChangeStatus/Delete` permissions (owning-module-named).
      Attachment Foundation's `WarehouseManagement.Bin` EntityType proven via 3 new `[Theory]` cases.
      `docs/standards/module-boundary-standard.md` gained a new "Warehouse Management Module" section.
      Frontend: `BinListView.vue` (search, Create dialog, inline Status/Delete actions), mounted at
      `/warehouse-management/bins`. 17 new unit tests + 22 new integration tests (new module) + 3 Attachment
      `[Theory]` cases - solution total ~1411 → ~1453, zero regressions across all 44 test assemblies. See
      `docs/specifications/usecases/warehouse/BinLocationManagement.md` and
      `src/Modules/WarehouseManagement/README.md`.
- [x] Warehouse Task (2026-07-20) - `WarehouseTask` aggregate (Company-owned, flat, sibling to `Bin` inside
      the same module - direct same-module reference to `Bin`/`IBinRepository`, no HTTP hop): `TaskType`
      (immutable: PutAway/Picking/Movement/Replenishment, each with its own Bin requirement),
      `WarehouseId`/`ProductId` (validated), `Quantity`, optional `LotNumber`/`BatchNumber`/`SerialNumbers`
      (unvalidated descriptive strings, mirroring Stock Transfer's own treatment), `SourceBinId`/
      `DestinationBinId` (scalar Guid? references to `Bin`, no EF navigation - DDD by-Id-only convention),
      `Priority` (Low/Medium/High/Urgent, changeable pre-terminal), `Status`
      (Pending→Assigned→InProgress→Completed, Cancel from any non-terminal state), `AssignedToUserId`/
      `AssignedToUserName`, optional `SourceReferenceType`/`SourceReferenceId` (polymorphic traceability,
      e.g. `"Purchase.GoodsReceipt"` - Attachment Foundation's own string-discriminator convention),
      `Remark`. Never soft- or hard-deleted - terminal states retained as history. **The one architecture
      decision worth flagging**: Task Completion never calls Inventory's Posting Service - a Bin-to-Bin
      move within one Warehouse changes zero Warehouse-level On-Hand Quantity (Inventory's Stock Ledger has
      no Bin-level granularity yet, the same gap Bin/Location Management's own spec already deferred), so
      no `IInventoryPostingService`-shaped port is even injected into any handler in this feature -
      structurally satisfying "Warehouse Task never modifies inventory directly. Inventory Posting Service
      remains the only posting mechanism." Task History (domain events are otherwise ephemeral) is answered
      by a new `WarehouseTaskHistoryEventHandler` writing to a new `IWarehouseTaskHistoryWriter`/
      `WarehouseTaskHistoryEntry` table, read back via `GetWarehouseTaskHistoryQuery`. No Workflow-module
      approval routing - direct, permission-gated action, mirroring Bin's own "no Workflow" decision. New
      `WarehouseManagement.WarehouseTask.Create/Read/Assign/ChangePriority/Start/Complete/Cancel`
      permissions. Attachment Foundation's `WarehouseManagement.WarehouseTask` EntityType proven via 1 new
      `[Theory]` case. Frontend: `WarehouseTaskListView.vue` (search, Create dialog) and
      `WarehouseTaskDetailView.vue` (Assign/ChangePriority/Start/Complete/Cancel actions + History table),
      mounted at `/warehouse-management/warehouse-tasks`. 19 new unit tests + 19 new integration tests
      (`WarehouseTaskRepositoryTests`, `WarehouseTaskPermissionTests`, `WarehouseTaskCompanyGuardTests`,
      `WarehouseTaskHistoryTests`, `WarehouseTaskPipelineEndToEndTests` - the last using real seeded `Bin`
      rows via `BinRepository`) + 1 Attachment `[Theory]` case - solution total ~1453 → ~1494, zero
      regressions across all 44 test assemblies. See
      `docs/specifications/usecases/warehouse/WarehouseTask.md` and
      `src/Modules/WarehouseManagement/README.md`'s own "Warehouse Task" addendum.
- [x] Barcode Foundation (2026-07-20) - built as a **Platform capability** module
      (`src/Modules/Core/Barcode`, sibling to Attachment/Reporting/RuleEngine), not a WarehouseManagement
      feature, per this sprint's own explicit "Barcode is a Platform capability. Business modules consume
      Barcode services. Barcode never owns business data" instruction. `BarcodeTemplate` aggregate (Name/
      Symbology - `Ean13`/`Code128`/`QrCode`/`Gs1`, immutable/FormatPattern/Status/Remark, owned
      `Gs1ElementDefinition` collection pinned to a deliberately small 7-entry GS1 Application Identifier
      subset - `01` GTIN/`10` Batch-Lot/`21` Serial/`17` Expiry/`11` Production Date/`30` Variable Count/`37`
      Count of Items). `BarcodeDefinition` aggregate maps a plain-string `EntityType` (the same
      discriminator convention Attachment Foundation established) to its Default Template, one Default per
      `(CompanyId, EntityType)`. **The one architecture decision worth flagging**: Generate/Parse/Validate
      are stateless MediatR Queries, never Commands - no `GeneratedBarcode`/`ScannedBarcode` record is ever
      persisted, since a barcode value belongs to whichever business entity it represents, not to Barcode
      itself; Parse/Validate don't even touch the database (GS1 parsing uses only the static AI catalog,
      EAN13/Code128/QR need only their own symbology-native rules) - only Generate resolves a Template.
      Pure, I/O-free symbology codecs (`Ean13Codec` - Mod-10 check digit, `Gs1Codec` - element-string
      compose/parse with correct Group-Separator placement, `Code128Codec`/`QrCodec` - pass-through).
      Zero cross-module ports of any kind - confirmed structurally, no dependency on Product/Warehouse/
      WarehouseManagement/Inventory/Purchase/Sales anywhere. New `Barcode.Template.*`/`Barcode.Definition.*`/
      `Barcode.Generate`/`Barcode.Parse`/`Barcode.Validate` permissions. `docs/standards/
      module-boundary-standard.md`'s Core Modules list gained "Barcode." Frontend:
      `frontend/src/modules/core/barcode/` (`templates/`, `definitions/`, `operations/` - a Generate/Parse/
      Validate playground), mounted at `/core/barcode/*`. 28 new unit tests + 42 new integration tests
      (`BarcodeEntityTypeIntegrationTests` proves Generate-by-EntityType works for all eight integration
      EntityType strings - Product/Warehouse/Bin/Lot/Batch/Serial/Shipment/GoodsReceipt - before any of
      those modules are wired to call Barcode) - solution total ~1494 → ~1564, zero regressions across all
      46 test assemblies. See `docs/specifications/usecases/core/BarcodeFoundation.md` and
      `src/Modules/Core/Barcode/README.md`.
- [x] RF Device Foundation (2026-07-20) - built as a **Platform capability** module
      (`src/Modules/Core/RfDevice`, sibling to Attachment/Reporting/RuleEngine/Barcode), not a
      WarehouseManagement feature, per this sprint's own explicit "RF Device is a Platform capability.
      Business modules consume RF services. RF owns no business data" instruction. Three aggregates:
      `RfDevice` (Company-owned - DeviceCode/DeviceType/Status Registered→Active⇄Inactive→Retired terminal,
      no Delete, AssignedToUserId/AssignedToWarehouseId both plain unvalidated Guids), `RfDeviceSession`
      (Login always ends any prior Active session for the same Device first; Online Status is computed, not
      stored - IsOnline requires an Active session with LastHeartbeatAt within a 2-minute threshold,
      mirroring Bin's own IsAvailable precedent), `RfScanCommand` (Received→Parsed/Failed→Dispatched,
      idempotent by (DeviceId, ClientScanId) - the offline-safe key an Offline Queue flush retry relies on).
      **The one real cross-module dependency this sprint has** (unlike Barcode Foundation's zero): a new
      `IBarcodeService` HTTP port calling Barcode Foundation's own public `Parse` API to interpret a raw
      scan - confirmed via direct grep to be the *only* module reference anywhere in this module's source,
      HTTP-only, no project reference. **The one architecture decision worth flagging**: "RF only dispatches
      commands" - a successful Parse transitions `RfScanCommand` straight to `Dispatched` and raises
      `RfScanCommandDispatched` as a domain event only; this sprint has no consumer for it and makes no HTTP
      call into any other module to execute the business action a scan represents - "dispatch" means "make
      available for a future subscriber," not "execute," the structural satisfaction of "RF never updates
      Inventory directly." A parse failure (network error or invalid scan) transitions to `Failed` and never
      throws past the command boundary - a mis-scan is a normal outcome, not a server error.
      `SyncScanCommandsCommand` (the Offline Queue flush) is a partial-failure-tolerant batch, never
      all-or-nothing. New `RfDevice.Device.*`/`RfDevice.Session.*`/`RfDevice.Scan.*` permissions (13 total).
      `docs/standards/module-boundary-standard.md`'s Core Modules list gained "RF Device." Frontend
      (**device management only**, per this sprint's explicit scope): `RfDeviceListView.vue` (Register
      dialog, inline Activate/Deactivate/Retire/Assign/Unassign actions), mounted at
      `/core/rf-device/devices` - Session/Login and Scan intake are the RF handheld client's own
      integration surface, not an admin screen. 23 new unit tests + 38 new integration tests
      (`RfDeviceSessionPipelineEndToEndTests` - Login superseding a prior Active session, Heartbeat/
      online-status, Logout; `ScanCommandPipelineEndToEndTests` - Submit success/failure with a mocked
      `IBarcodeService`, idempotent resubmission, `Sync` batch partial-failure tolerance) - solution total
      ~1564 → ~1625, zero regressions across all 48 test assemblies. See
      `docs/specifications/usecases/core/RfDeviceFoundation.md` and `src/Modules/Core/RfDevice/README.md`.
- [x] Put-away (2026-07-20) - `PutAwayTask` aggregate added inside the existing `ERP.Modules.WarehouseManagement`
      module (same-module companion to `WarehouseTask`/`Bin`, no new module, no HTTP hop): `Strategy`
      (FixedBin/NearestEmptyBin/ZoneBased/Manual) always resolves a concrete `SuggestedBinId` at Create time
      via a new pure `BinSuggestionPolicy` Domain service fed by the existing `IBinSearchReadStore`;
      `IsDirected` (false only for Manual) governs whether a Bin/Item mismatch on confirmation flags an
      `Exception` (`PUT_AWAY_BIN_MISMATCH`/`PUT_AWAY_ITEM_MISMATCH`) or is silently tolerated. Two independent
      confirmations (`RecordBinConfirmation`/`RecordItemConfirmation`) both gate Pending→Confirmed;
      `ResolveException` resets for a fresh attempt; `Complete` requires `Confirmed` and also completes the
      linked `WarehouseTask` in the same handler. **The one architecture decision worth flagging**: this is
      the platform's **first real cross-module event consumer** - a new `RfScanCommandDispatched`
      notification (hosted in `ERP.BuildingBlocks.Application`, mirroring Workflow's own
      `ApprovalOutcomeAnnounced` precedent) is published by RF Device Foundation whenever a scan reaches
      `Dispatched`, carrying an additive `TargetEntityType`/`TargetEntityId` pair RF Device itself never
      interprets (`RfScanCommand` gained this optional pair via a new `AddTargetEntityId` migration); this
      module's new `PutAwayRfScanConfirmationHandler` subscribes with zero project reference to RF Device's
      Domain/Infrastructure and re-dispatches to the *same* `ConfirmPutAwayBinCommand`/
      `ConfirmPutAwayItemCommand` handlers a manual UI confirmation calls - a barcode scan and a manual
      confirmation are structurally identical, never two divergent code paths. GS1's single `BatchOrLot` AI
      (10) is reconciled against this platform's separate `LotNumber`/`BatchNumber` fields by passing the
      same scanned value for both and relying on the command's own "blank expected = auto-match" rule. Also
      fixed along the way: a pre-existing SQLite EF Core provider bug in `BinSearchReadStore`/
      `WarehouseTaskSearchReadStore`/the new `PutAwayTaskSearchReadStore` - SQLite cannot translate *any*
      ORDER BY expression or member access (including `.UtcTicks`) over a `DateTimeOffset` column; all three
      now materialize the filtered/counted query via `ToListAsync()` first, then sort/paginate client-side
      (matching `WarehouseTaskHistoryStore`'s own precedent). No Workflow integration - direct,
      permission-gated actions, mirroring Bin's and Warehouse Task's own "no Workflow" decision. New
      `WarehouseManagement.PutAway.Create/Read/ConfirmBin/ConfirmItem/ResolveException/Complete` permissions.
      Frontend: `PutAwayTaskListView.vue` (search, Create dialog) and `PutAwayTaskDetailView.vue` (Confirm
      Bin/Confirm Item/Resolve Exception/Complete actions), mounted at
      `/warehouse-management/put-away-tasks`. 18 new unit tests (`PutAwayTaskTests` +
      `BinSuggestionPolicyTests`) + 22 new integration tests (`PutAwayTaskRepositoryTests`,
      `PutAwayPermissionTests`, `PutAwayCompanyGuardTests`, `PutAwayPipelineEndToEndTests` - full lifecycle,
      Directed mismatch→Exception, Manual substitution→no Exception, ResolveException reset, cross-company
      guard; `PutAwayRfScanIntegrationTests` - a real `RfScanCommandDispatched` published through a real
      MediatR pipeline, proving the cross-module subscription works end-to-end) - solution total ~1625 →
      ~1666, zero regressions across all 48 test assemblies. See
      `docs/specifications/usecases/warehouse/PutAway.md` and `src/Modules/WarehouseManagement/README.md`'s
      own "Put-away" addendum.
- [x] Picking (2026-07-23) - `PickList`/`PickListLine` added inside the existing
      `ERP.Modules.WarehouseManagement` module: the module's **first header/owned-lines aggregate** (`Bin`/
      `WarehouseTask`/`PutAwayTask` are all flat) - one `PickList` per Shipment, one `PickListLine` per
      derived `ShipmentLine`, each Line spawning its own linked `WarehouseTask` (`TaskType = Picking`) at
      Create time, mirroring Purchase's own `GoodsReceipt`/`GoodsReceiptLine` shape rather than Put-away's
      thin-companion shape. `PickingStrategy` (Directed/Manual) resolves each Line's `SuggestedBinId` via the
      existing `BinSuggestionPolicy` (Directed) or leaves it null (Manual, per-picker choice) - reused
      unchanged from Put-away. Partial Picking and Short Pick are one mechanism: `ConfirmPickListLineCommand`
      may be called multiple times per Line, accumulating `PickedQuantity` up to `RequestedQuantity`;
      `ShortPickPickListLineCommand` freezes a Line at whatever quantity it has reached as a terminal
      `ShortPicked` outcome. Bin confirmation mismatches under Directed strategy, and any staff-reported issue
      via `ReportPickExceptionCommand`, both flag `Exception`; **unlike Put-away**, resolving a Picking
      Exception retains any `PickedQuantity` already banked from prior successful confirmations on that Line
      (only Put-away resets its confirmation pair wholesale) - a deliberate, documented divergence since
      Picking's own Confirm may be called many times per Line. Product mismatch on Confirm is a hard rejection
      (`PICK_PRODUCT_MISMATCH`), never an Exception; Lot/Batch/Serial are recorded as fact (no upstream
      `ShipmentLine` value exists to validate them against, unlike Put-away's Goods-Receipt-sourced
      expectations). **The one architecture decision worth flagging**: Picking Completion is this platform's
      **first outbound write from Warehouse Management into another module** - `CompletePickListCommand`
      requires every Line already `Picked`/`ShortPicked` (else `PICK_LIST_HAS_INCOMPLETE_LINES`), completes
      every linked `WarehouseTask` in the same handler, then calls a new `IShipmentPickingService` HTTP port
      to Sales' own pre-existing `PATCH /api/v1/sales/shipments/{id}/confirm-picking` (`Picking` → `Packing`)
      - the call happens before `SaveChangesAsync`, so an HTTP failure leaves `PickList`/`WarehouseTask`
      untouched on disk (`InProgress`), safe to retry. A companion new `IShipmentReadService` HTTP port
      derives Lines from Sales' `GET /api/v1/sales/shipments/{id}` at Create time (Lines are always derived,
      never hand-typed) and validates `Shipment.Status == Picking` before a Pick List may be created - Sales'
      own pre-existing `GeneratePickListCommand`/`Draft → Picking` transition remains untouched, called
      separately, first, exactly as today. Reuses RF Device Foundation's shared `RfScanCommandDispatched`
      notification exactly like Put-away (`PickRfScanConfirmationHandler`, zero project reference to
      `ERP.Modules.RfDevice.*`), additionally reading an optional GS1 AI 30 "Quantity" scan field (defaulting
      to 1 per scan event if absent). No Workflow integration - direct, permission-gated actions, mirroring
      every prior Phase 6 sprint's own "no Workflow" decision. New
      `WarehouseManagement.Picking.Create/Read/Confirm/ShortPick/ReportException/ResolveException/Complete/
      Cancel` permissions (8 total). `docs/standards/module-boundary-standard.md`'s "Warehouse Management
      Module" section gained "Picking" under Owns and a new "May Write (single documented transition only):
      Sales" line; its "Sales Module" section's own "Owns" list gained the previously-missing `Shipment` entry
      (a pre-existing documentation gap, corrected alongside this sprint). A dedicated security review of
      every Picking command/query handler and the RF-scan event handler found no findings - Company scoping
      (`PickListCompanyGuard.EnsureBelongsToCompany`) and permission policies are consistently enforced on
      every load-by-id path, and the RF-scan handler's re-dispatch still passes through the same
      company-scoped command handlers a manual UI call would, so a spoofed `TargetEntityId` cannot cross a
      company boundary. Frontend: `PickListListView.vue` (search, Create dialog) and `PickListDetailView.vue`
      (per-Line Confirm/Short Pick/Report Exception/Resolve Exception actions plus header-level
      Complete/Cancel), mounted at `/warehouse-management/pick-lists`; `npm run type-check`/`npm run build`
      both 0 errors. 24 new unit tests (`PickListTests`, `PickListLineTests`) + 32 new integration tests
      (`PickListRepositoryTests`, `PickingPermissionTests`, `PickingCompanyGuardTests`,
      `PickListPipelineEndToEndTests` - Directed/Manual Create, partial-then-full Confirm accumulation,
      Directed Bin-mismatch Exception, Product-mismatch rejection, Short Pick, Complete blocked on incomplete
      Lines, ResolveException retaining `PickedQuantity`, Complete invoking `IShipmentPickingService` exactly
      once; `PickRfScanIntegrationTests` - a real `RfScanCommandDispatched` published through a real MediatR
      pipeline including a GS1 AI 30 Quantity payload) - solution total ~1666 → ~1722, zero regressions
      confirmed by a full `dotnet test ERP.slnx` run across every test assembly in the solution. See
      `docs/specifications/usecases/warehouse/Picking.md` and `src/Modules/WarehouseManagement/README.md`'s
      own "Picking" addendum.
- [x] Wave Picking (2026-07-23) - `Wave`/`WaveLine` added inside the existing `ERP.Modules.WarehouseManagement`
      module: this module's **second header/owned-lines aggregate** after `PickList`, and a **pure
      grouping-and-release layer** - `WaveLine` carries only `PickListId` (immutable, same-module reference)
      and a denormalized `ShipmentId`, no Product/Quantity/Bin/Status field of its own, so everything about
      *what* is being picked stays exactly where the Picking sprint already put it. `Priority`
      (`WavePriority`: Low/Medium/High/Urgent, changeable pre-terminal) and `Status` (`WaveStatus`:
      `Draft`→`Released`→`Completed`, or `Draft`/`Released`→`Cancelled`). **Manual Wave Generation**
      (`CreateWaveCommand`, an explicit `PickListId` list) and **Automatic Wave Generation**
      (`GenerateWaveCommand`, selects `Pending` Pick Lists in one Warehouse not already an active Wave
      member, oldest-`CreatedAt`-first, capped at `MaxPickLists`) share one aggregate factory - mirrors
      Put-away's own "one factory, two ways to decide inputs" precedent. Every supplied/selected Pick List is
      checked once, at Create (`WAVE_PICK_LIST_NOT_PENDING`/`WAVE_PICK_LIST_WAREHOUSE_MISMATCH`/
      `WAVE_PICK_LIST_ALREADY_ASSIGNED`); membership is immutable afterward - no Add/Remove-Pick-List command
      exists this sprint. **The one architecture decision worth flagging**: `ReleaseWaveCommand` has **zero**
      side effect on any `PickList`/`WarehouseTask` - it only flips `Wave.Status`; **Wave Completion has no
      direct command at all** - a new `WaveCompletionEventHandler` reacts to Picking's own same-module
      `PickListCompleted` domain event and calls `Wave.Complete()` automatically once every member Pick List
      has completed; `CancelWaveCommand` likewise never cascades to member Pick Lists. Together these three
      commands are the structural proof that "Picking remains responsible for execution" - no Wave command
      ever writes to a `PickList`/`WarehouseTask` row, and no `IInventoryPostingService`-shaped port is
      injected anywhere in this feature (Wave never modifies Inventory). **Shipment Grouping / Picking
      Consolidation** (`GetWaveConsolidatedLinesQuery`) is a computed read only - groups every member Pick
      List's own Lines by `(ProductId, SuggestedBinId)`, summing `RequestedQuantity` across every
      contributing `PickListLine`, with zero new persisted state, satisfying "Wave groups Pick Lists only."
      **RF integration**: `WaveRfScanConfirmationHandler` reuses the existing shared `RfScanCommandDispatched`
      notification exactly as Put-away/Picking already do, filtering `TargetEntityType ==
      "WarehouseManagement.Wave"` and re-dispatching to the same `ReleaseWaveCommand` a manual UI action
      calls - RF Device continues to only dispatch events, and this sprint adds no direct Wave dependency on
      Barcode Foundation (a future sprint could register a `"WarehouseManagement.Wave"` label `EntityType`).
      **Wave History** mirrors Warehouse Task's own event-log mechanism exactly - `WaveHistoryEventHandler`
      writes a `WaveHistoryEntry` row per `WaveCreated`/`WavePriorityChanged`/`WaveReleased`/`WaveCompleted`/
      `WaveCancelled` event, read back via `GetWaveHistoryQuery`. No Workflow integration - direct,
      permission-gated actions, mirroring every prior Phase 6 sprint's own "no Workflow" decision. New
      `WarehouseManagement.Wave.Create/Generate/Read/ChangePriority/Release/Cancel` permissions (6 total).
      Frontend: `WaveListView.vue` (search, Manual Create dialog, Generate dialog) and `WaveDetailView.vue`
      (member Pick Lists linking into Picking's own detail view, Consolidated Pick View table, History table,
      Change Priority/Release/Cancel actions gated by Status and permission), mounted at
      `/warehouse-management/waves`. 12 new unit tests (`WaveTests`) + 28 new integration tests
      (`WaveRepositoryTests`, `WavePermissionTests`, `WaveCompanyGuardTests`, `WavePipelineEndToEndTests` -
      manual Create, Automatic Generation respecting `MaxPickLists`/FIFO ordering/eligibility filtering,
      duplicate-membership and Warehouse-mismatch rejection, Release with zero side effect, automatic
      Completion once every member Pick List completes via Picking's own real handlers, Cancel leaving
      members untouched, Consolidated Pick View grouping across two Shipments; `WaveRfScanIntegrationTests` -
      a real `RfScanCommandDispatched` published through a real MediatR pipeline) - solution total ~1722 →
      ~1762, zero regressions confirmed by a full `dotnet test ERP.slnx` run across every test assembly. A
      dedicated security review of every Wave handler and the RF-scan event subscriber found no findings. See
      `docs/specifications/usecases/warehouse/WavePicking.md` and `src/Modules/WarehouseManagement/README.md`'s
      own "Wave Picking" addendum. **Amended same-day** with three more named capabilities from a follow-up
      instruction: **Batch Picking** required zero new code (the already-shipped `GetWaveConsolidatedLinesQuery`
      *is* the platform's Batch Picking capability - documented, not rebuilt); **Zone Picking**
      (`GetWaveZonePickViewQuery`, groups consolidated rows by resolved Bin `ZoneCode`, an explicit
      `Unassigned` bucket for Manual-strategy rows) and **Route Optimization** (`GetWaveRouteQuery`, orders the
      same rows by `(ZoneCode, AisleCode, RackCode, ShelfCode)` ascending - a documented proxy for real
      travel-distance optimization, since this platform has no physical coordinate/layout model, mirroring
      Put-away's own `NearestEmptyBin` limitation) are two new read-only queries reusing a newly-extracted
      `WaveConsolidationBuilder` helper - no new domain state, aggregate, write command, or permission (both
      reuse `WarehouseManagement.Wave.Read`). API: `GET /{id}/zone-pick-view`, `GET /{id}/route`. Frontend:
      two new `WaveDetailView.vue` sections. 4 new unit tests - module unit total 112 → 116, zero regressions.
      **This closes Phase 6's Wave Picking feature in full.**
- [x] Cross Dock (2026-07-24) - `CrossDockTask` added inside the existing `ERP.Modules.WarehouseManagement`
      module: a thin companion to `WarehouseTask` reusing Put-away's own confirmation-and-exception mechanic,
      extended from two confirmed facts to **three** (Source Bin, Item, Destination Bin - a cross dock move
      has two physical endpoints, unlike Put-away's one). `WarehouseTaskType` gains an additive `CrossDock`
      value (`PutAway=0/Picking=1/Movement=2/Replenishment=3` unchanged, `CrossDock=4`) requiring both Source
      and Destination Bin - the same requirement shape `Movement`/`Replenishment` already have. **The one
      architecture decision worth flagging**: this is the first Warehouse Management feature to validate
      `BinType` itself as a business rule, not just existence/status - `SourceBinId` must resolve to a
      `Receiving` Bin, `DestinationBinId` to a `Staging`/`Shipping` Bin, both `Active`, both in the command's
      own Warehouse. A Bin mismatch on either endpoint flags an Exception (`CROSS_DOCK_SOURCE_BIN_MISMATCH`/
      `CROSS_DOCK_DESTINATION_BIN_MISMATCH`); a Product mismatch on Item confirmation is a hard rejection
      (`CROSS_DOCK_PRODUCT_MISMATCH`), never an Exception - mirrors Picking's own distinction. **RF
      integration** reuses the shared `RfScanCommandDispatched` notification exactly as Put-away/Picking/Wave
      do, with one genuinely new piece of scan-routing logic: since a Bin scan alone can't say which of two
      Bins was scanned, `CrossDockRfScanConfirmationHandler` resolves it by comparing the scanned Bin's own
      Id against the Task's recorded Source/Destination, falling back to a Source-Bin-confirmation attempt by
      convention on no match - so a wrong scan still surfaces a visible Exception, never silence. **Manual
      Identification only this sprint** - no automatic Goods-Receipt-to-Shipment-demand matching engine,
      since Purchase's `GoodsReceipt` still posts straight to Inventory and creates no `WarehouseTask`/event
      today for anything to react to (a documented gap, not silently invented). **Cross Dock never writes to
      `PickList`/`PickListLine`**, even when its own optional `DemandReferenceType`/`DemandReferenceId`
      references one - mirrors Wave's own "never cascades into a member Pick List" discipline exactly;
      reconciling a cross-docked Pick List Line remains a documented, accepted manual Supervisor follow-up
      through Picking's own existing Short Pick/Report Exception actions. Never calls Inventory's Posting
      Service (the same Bin-to-Bin-move-has-no-On-Hand-effect reasoning every prior execution feature already
      established). No Workflow integration - direct, permission-gated actions, mirroring every prior Phase 6
      sprint's own "no Workflow" decision. New `WarehouseManagement.CrossDock.Create/Read/ConfirmSourceBin/
      ConfirmItem/ConfirmDestinationBin/ResolveException/Complete/Cancel` permissions (8 total). Frontend:
      `CrossDockTaskListView.vue` (search, Create dialog) and `CrossDockTaskDetailView.vue` (three
      confirmation actions, Resolve Exception, Complete, Cancel, History table), mounted at
      `/warehouse-management/cross-dock-tasks`. New unit tests (`CrossDockTaskTests`) + new integration tests
      (`CrossDockTaskRepositoryTests`, `CrossDockPermissionTests`, `CrossDockCompanyGuardTests`,
      `CrossDockPipelineEndToEndTests` - `BinType` validation at Create, full three-way confirmation lifecycle
      asserting the linked `WarehouseTask` also reaches `Completed`, each mismatch→Exception path,
      ResolveException reset, Cancel from each non-terminal state; `CrossDockRfScanIntegrationTests` - a real
      `RfScanCommandDispatched` published through a real MediatR pipeline for GTIN- and both Value-shaped
      payloads) - confirmed live via a full `dotnet test ERP.slnx` run: WarehouseManagement Unit 110/110,
      Integration 155/155, solution total 1814 tests across all 48 test assemblies, zero regressions. A
      dedicated security review of every Cross Dock handler and the RF-scan event subscriber found no
      findings. See `docs/specifications/usecases/warehouse/CrossDock.md` and
      `src/Modules/WarehouseManagement/README.md`'s own "Cross Dock" addendum. **This closes Phase 6's Cross
      Dock feature, and Phase 6 - Warehouse Management in full** - every named Phase 6 feature from
      `MODULES.md` is now implemented in some form except Packing/Loading/Dock, which remain informally
      represented inside Sales' own Shipment Detail screen, tracked in Backlog if ever promoted to their own
      sprint.

Estimated Complexity

Medium

Blocking Dependencies

Phase 5 must complete first (shares the same physical-stock model) - satisfied. **None remaining - all eight
Phase 6 sprints are complete.** A future sprint adding real Bin-level Inventory quantity tracking (the one
gap every Phase 6 spec since Bin Location has documented and deferred) remains the natural next hardening
step, not a blocker to anything already shipped.

---

# Phase 7 - Finance (Priority: Critical)

Status

🟡 In Progress (Chart of Accounts complete 2026-07-24; General Ledger complete 2026-07-27; Journal complete
2026-08-01; Voucher complete 2026-08-02; Accounts Payable complete 2026-08-02; Accounts Receivable complete
2026-08-02; Cash complete 2026-08-02; Bank complete 2026-08-23 - see CHANGELOG.md's own entries and this
file's "Last Updated" section above for the full write-up)

Objective

Build the module PRODUCT.md marks Critical and every commercial ERP requires as table stakes.

Prerequisites

Phase 3.4 (Attachment for invoice/voucher documents; Security Hardening - Finance is the highest-
sensitivity data in the platform), Phase 4 (Purchase - AP posts from Receiving/Purchase Invoice),
Phase 3.1's Invoice Request (Sales AR posts from it). **Chart of Accounts itself proceeded despite Phase
3.4's own Security Hardening line item remaining incomplete, since it is structural master data with no
monetary transaction surface - see its own CHANGELOG.md entry's explicit flag. Security Hardening must
close before any real-money Phase 7 feature (Journal/Voucher/AP/AR) is built.**

Features

- [x] Chart of Accounts (2026-07-24, amended 2026-07-25) - `Account` aggregate (Company-owned,
      self-referencing multi-level tree via nullable `ParentAccountId`, mirroring Organization's own
      `Department` hierarchy). **Three-tier classification**: Account Group (Asset/Liability/Equity/Revenue/
      Expense, immutable) → Account Category (a finer classification, e.g. CurrentAsset/FixedAsset/
      CurrentLiability, validated consistent with its own Group - `ACCOUNT_CATEGORY_GROUP_MISMATCH`) →
      Account Type (a new, even more granular classification, e.g. Cash/Bank/AccountsReceivable under
      CurrentAsset, validated consistent with its own Category - `ACCOUNT_TYPE_CATEGORY_MISMATCH`) - all
      three stored explicitly on the aggregate, never derived-only at read time. **The 2026-07-25 amendment**
      renamed the sprint's original single `AccountType` field to `AccountCategory` (same values, same
      validation shape) once "Account Category" was named as its own distinct requirement, and introduced the
      new granular `AccountType` beneath it via migration `AddAccountCategory` (column rename + new column,
      no data loss). Account Code (unique per Company, immutable) / Parent Account / Posting Allowed
      (declared-only, not yet enforced) / Currency (optional) / Active-Inactive-Closed status lifecycle /
      Effective Date / Closing Account (terminal). No Journal Entry, no AP/AR, no posting logic - structural
      foundation only. Frontend gained a third cascading Group→Category→Type dropdown in the Create/Edit
      dialogs. 20 unit tests (was 18) + 23 integration tests (was 22) - Finance module total confirmed live
      via a full `dotnet test ERP.slnx` run, zero regressions across all 50 test assemblies. See
      `docs/specifications/usecases/finance/ChartOfAccounts.md` (including its own "Amendment" section) and
      `src/Modules/Finance/README.md`.
- [x] General Ledger (2026-07-27) - five new aggregates inside the existing `ERP.Modules.Finance` module:
      `FiscalYear` (owns `FiscalPeriod[]`, mirrors `PickList`'s own header/owned-lines shape) - **Year
      Opening** generates a configurable count of periods (default 12) spanning the year, rejecting
      date-range overlap with any other Fiscal Year in the Company; **Accounting Period Status** is each
      Period's own three-value lifecycle (`Open`⇄`Locked`→`Closed`, `Reopen` gated by a separate, more
      sensitive permission); **Year Closing Preparation** (`PrepareFiscalYearClosingCommand`) is a
      readiness gate only - validates every Period is `Closed` and no Draft Journal Entry remains, never
      actually rolls balances forward (that is Phase 7's own separately-listed, still-future "Financial
      Closing" feature - not conflated with this one). `PostingRule` (flat, Company-owned) - **Posting
      Rules** as pure configuration (`EventType`/`Direction` → Debit/Credit Account, never a hardcoded
      Account anywhere in code, at most one Active rule per event/direction per Company). `JournalEntry`
      (owns `JournalEntryLine[]`) - **Journal Posting**: `Create` requires ≥2 balanced Lines
      (`JOURNAL_ENTRY_NOT_BALANCED`) whose every Account is `IsPostingAllowed`/`Active`
      (`ACCOUNT_NOT_POSTING_ALLOWED`/`ACCOUNT_NOT_ACTIVE` - **the real enforcement Chart of Accounts'
      own spec explicitly deferred, now closed**); `Post` (re-checks the Period is still `Open`) updates
      `LedgerBalance`; `Reverse` creates a new, separate Posted entry with every Debit/Credit swapped,
      never mutating the original (never hard-delete). `LedgerBalance` (flat) - **Ledger Balance**, the one
      aggregate in this feature that maintains incrementally-updated state rather than a computed read (a
      deliberate divergence from this platform's own "computed read, never stored state" convention - a
      General Ledger balance is genuinely too expensive to replay from full history on every read);
      `ClosingBalance` computed per the posting Account's own `AccountGroup` normal-balance direction.
      **Trial Balance** (`GetTrialBalanceQuery`) is a computed read over `LedgerBalance` for one Period,
      asserting `sum(Debit) == sum(Credit)` across every row. **The one architecture decision worth
      flagging**: this is Phase 7's first real-money feature, deliberately built only after a General
      Ledger request was paused mid-turn to close the Phase 3.4 Security Hardening gate first (Account
      Lockout, 2026-07-27) - see this file's own "Last Updated" section for that decision's own record.
      **The second architecture decision worth flagging**: automatic Journal Entries are triggered entirely
      by Inventory's own pre-existing Phase 5.8 "Inventory Finance Readiness" events
      (`InventoryTransactionPosted`/`InventoryValuePosted`/`InventoryCostAdjusted`) - which were
      Inventory-Domain-local, not shared, a real gap that sprint's own spec anticipated but did not close.
      This sprint closes it the exact same way Put-away's own RF integration closed the identical gap for
      RF Device Foundation: three new, additive, field-mirrored notifications hosted in
      `ERP.BuildingBlocks.Application.Inventory`, published by Inventory's own existing command
      handlers/services **alongside** their unchanged internal domain events (Inventory's own 179 unit +
      206 integration tests all pass completely unchanged, confirming this was purely additive). Finance's
      own event handlers resolve the current Open Fiscal Period + an Active Posting Rule and, only if both
      resolve plus a real monetary amount exists (never invented - an Issue transaction's null `UnitCost`
      or a missing Posting Rule is silently skipped and logged, exception never propagated back to
      Inventory), post through the identical `CreateJournalEntryCommand`/`PostJournalEntryCommand` a manual
      UI action would use - zero duplicated posting logic between manual and automatic paths. **Purchase and
      Sales integration is realized transitively through Inventory's own events only** - neither module
      gains any new dependency on Finance, and Finance gains no dependency on either, satisfying
      "Inventory, Sales and Purchase remain independent of Finance" for all three simultaneously; confirmed
      via direct grep: zero project references from `ERP.Modules.Finance.*` to `ERP.Modules.Inventory.*`/
      `ERP.Modules.Purchase.*`/`ERP.Modules.Sales.*` anywhere. New `Finance.FiscalYear.*`/
      `Finance.FiscalPeriod.*`/`Finance.PostingRule.*`/`Finance.JournalEntry.*`/`Finance.LedgerBalance.Read`
      permissions (15 total). Frontend: `frontend/src/modules/finance/{fiscal-years,posting-rules,
      journal-entries,ledger-balances}/` - Fiscal Year list/detail (with inline Period Close/Lock/Reopen),
      a flat Posting Rule list, Journal Entry list (with a balanced-Lines editor and running Debit/Credit
      total) and detail (Post/Reverse actions), and a Trial Balance view with a client-side Debit=Credit
      footer check - all mounted under `/finance/*`, wired into the existing "Finance" nav section; `npm
      run type-check`/`npm run build` both 0 errors. 50 new Finance unit tests + 74 new Finance integration
      tests (round-trip persistence for all 4 new repositories, reflection-based permission tests, cross-
      company isolation, a full Create→Post→Reverse pipeline, and a real MediatR-driven automatic-posting
      integration test) - confirmed live via a full `dotnet test ERP.slnx` run: solution total 1975 tests
      across 51 test assemblies (1890 → 1975), zero regressions anywhere, including Inventory's own full
      suite. A dedicated security review of the Create/Post handlers, the cross-company Account/parent
      validation, and the automatic-posting resolver's fail-safe behavior found no findings. See
      `docs/specifications/usecases/finance/GeneralLedger.md` and `src/Modules/Finance/README.md`'s own
      "General Ledger" addendum. **This closes Phase 7's General Ledger feature** - Journal, Voucher, AR,
      AP, Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax
      posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints.
- [x] Journal (2026-08-01) - classification and reporting layered on top of General Ledger's own already-
      complete `JournalEntry` Create/Post/Reverse, not a rebuild of it. One new enum,
      `JournalEntryType` (`General`/`Adjustment`/`Opening`/`Closing`/`Reversal`), and one new immutable-
      after-Create property, `JournalEntry.JournalType`, orthogonal to `Status`. Manual `Create` defaults to
      `General` when omitted (every pre-existing automatic-posting call site from Finance's own
      `InventoryEventHandlers` needed zero change); `Reversal` is system-reserved
      (`JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED` if a caller supplies it directly) - only `CreateReversal`
      produces it, regardless of the original entry's own Type. **Journal Register**
      (`GetJournalRegisterQuery`/`IJournalRegisterReadStore`) is a second, total-bearing read-model over the
      same `JournalEntry`/`JournalEntryLine` tables `SearchJournalEntries` already reads - filterable by
      Fiscal Period, Posting Date range, Journal Type, Status, and/or Account (matches if any Line
      references it), returning rows plus Debit/Credit/Count totals summed across the entire filtered set,
      not one page - the one capability `SearchJournalEntries` (paged, no Account filter, no totals) does
      not provide. **No new permission** - the Register reuses the pre-existing `Finance.JournalEntry.Read`
      policy, since it is a read-only view over an aggregate already gated by it. One additive migration
      (`AddJournalType` - `JournalEntry.JournalType int NOT NULL DEFAULT 0` plus its own index; every
      pre-existing row defaults to `General`, no data loss, no other table touched). API: `GET
      .../journal-entries` gains an optional `journalType` filter, `POST .../journal-entries` gains an
      optional `journalType` field, new `GET .../journal-entries/register`. Frontend: Journal Entry list/
      create dialog gained a Journal Type filter/selector, detail view displays it, new
      `frontend/src/modules/finance/journal-entries/views/JournalRegisterView.vue` mounted at
      `/finance/journal-register` - a filterable register table with a Debit/Credit/Count totals footer,
      mirroring `TrialBalanceView`'s own footer pattern; `npm run type-check`/`npm run build` both 0 errors.
      New unit tests in `JournalEntryTests` (default-to-General, Reversal-rejection, reversal-always-
      produces-Reversal across every original Type) + new integration tests in `JournalRegisterQueryTests`
      (Type/Account filtering, footer-totals correctness, inverted-date-range empty result) and an extended
      `GeneralLedgerPermissionTests` (the new Register endpoint) - Finance module total confirmed live via a
      full `dotnet test ERP.slnx` run: 60 unit + 78 integration tests, zero regressions anywhere in the
      solution. See `docs/specifications/usecases/finance/Journal.md` and `src/Modules/Finance/README.md`'s
      own "Journal" addendum. **This closes Phase 7's Journal feature** - Voucher, Accounts Receivable,
      Accounts Payable, Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange
      Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7
      sprints.
- [x] Voucher (2026-08-02) - an approvable source document (Payment/Receipt/Contra/Journal) that posts
      through General Ledger's own already-complete Journal Entry Create/Post pipeline once its Workflow
      approval is Approved (final). **Architecture: Voucher owns the accounting document and its approval;
      Journal owns the accounting entry; Ledger owns the balance - Voucher never updates a balance
      directly** (verified: `LedgerBalance` is never referenced anywhere under the new `Vouchers/` folders;
      `Voucher.Post` only ever stores a `JournalEntryId` `Guid` reference). New `Voucher` aggregate
      (Company-owned, owns `VoucherLine[]` - identical shape to `JournalEntry`/`JournalEntryLine`) -
      `VoucherNumber` (unique per Company, caller-supplied, immutable)/`VoucherType`
      (`Payment`/`Receipt`/`Contra`/`Journal`)/`FiscalPeriodId` (must be `Open` at Create, reuses the
      existing `FiscalPeriodResolution.RequireOpenAsync`)/`Status`
      (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed`)/`SourceReferenceType`/
      `SourceReferenceId` (same polymorphic convention as `JournalEntry`'s own pair)/`WorkflowInstanceId`/
      `JournalEntryId`/`RejectionReason`. `Create` requires ≥2 balanced Lines
      (`VOUCHER_NOT_BALANCED`/`VOUCHER_LINE_MUST_BE_DEBIT_OR_CREDIT`) - the identical invariant shape
      `JournalEntry` already established. **First Finance sprint integrating with Workflow and
      Attachment**, both reused entirely unchanged via the exact patterns Purchase Order already set
      platform-wide: `Submit` starts an approval instance through a new **Finance-local**
      `IWorkflowService`/`HttpWorkflowService` (own copy per the no-shared-library convention, named
      HttpClient `"Finance.IWorkflowService"` to avoid `AddHttpClient`'s type-name collision with Purchase's/
      Sales'/Inventory's own copies); a new `VoucherWorkflowOutcomeHandler :
      INotificationHandler<ApprovalOutcomeAnnounced>` (the pre-existing, shared cross-module notification) is
      the *only* place `Voucher.Post()`/`Reject()` are ever called - on final Approval it delegates to a new
      `VoucherPostingService`, which builds `JournalEntryLineRequest[]` straight from the Voucher's own
      Lines and posts through the *exact same* `CreateJournalEntryCommand`/`PostJournalEntryCommand` a
      manual entry or an automatic Inventory posting already use (`SourceReferenceType = "Finance.Voucher"`
      for traceability). No Finance-side approve/reject permission or endpoint exists - the frontend calls
      Workflow's own generic `PATCH /api/v1/core/workflow/{id}/approve|reject` directly, gated by Workflow's
      own pre-existing `Workflow.Approve`/`Workflow.Reject` policies. **Reverse** mirrors
      `JournalEntry.Reverse` exactly: builds a new reversal Voucher (Lines swapped,
      `VoucherNumber = "REV-" + original`), reverses the original's own `JournalEntryId` through the
      pre-existing `ReverseJournalEntryCommand` (General Ledger's own mechanism, completely unchanged),
      Posts the reversal directly (skipping approval - `Voucher.Post` deliberately accepts both
      `PendingApproval` and `Draft` as predecessor states, documented rationale: a system-generated
      correction of an already-approved original needs no second approval), then marks the original
      `Reversed`. **Attachment integration is frontend-only** - `AttachmentFile` is entity-agnostic by
      design, so the Voucher detail page simply embeds the pre-existing `AttachmentPanel.vue` with
      `entity-type="Finance.Voucher"`, identical to Purchase Order's own embed; zero backend Attachment
      dependency. New `Finance.Voucher.Create/Read/Submit/Reverse` permissions (4 total - no Finance-side
      approve/reject permission, per the Purchase Order precedent). API:
      `POST/GET /api/v1/finance/vouchers`, `GET /{id}`, `POST /{id}/submit`, `POST /{id}/reverse`. Frontend:
      `frontend/src/modules/finance/vouchers/` - list view (Type/Status/Fiscal Period filters, a dynamic
      Lines editor with a running Debit/Credit total) and detail view (Submit/Approve/Reject/Reverse
      actions, an embedded `AttachmentPanel`), mounted under `/finance/vouchers*`; `npm run type-check`/
      `npm run build` both 0 errors. Migration `AddVoucher` (additive, `finance` schema, unique
      `(CompanyId, VoucherNumber)` index). 18 new Finance unit tests (`VoucherTests`) + 14 new Finance
      integration tests (`VoucherRepositoryTests`, `VoucherPermissionTests`, `VoucherCompanyGuardTests`,
      `VoucherPipelineEndToEndTests` - a real MediatR-container-driven Create→Submit→
      `ApprovalOutcomeAnnounced`(Approved,final)→Posted pipeline asserting a real Posted JournalEntry/
      LedgerBalance; a Reject path asserting zero JournalEntry created; a Reverse path asserting the
      reversal Voucher/JournalEntry/LedgerBalance triple) - Finance module total confirmed live via a full
      `dotnet test ERP.slnx` run: 78 unit + 92 integration tests, zero regressions anywhere; solution total
      2028 tests across 51 test assemblies (1996 → 2028). A dedicated security review confirmed: zero
      project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Workflow.*`/`ERP.Modules.Attachment.*`
      anywhere; company isolation (`EnsureBelongsToCompany`) applied on every caller-suppliable-id load
      path. See `docs/specifications/usecases/finance/Voucher.md` and `src/Modules/Finance/README.md`'s own
      "Voucher" addendum. **This closes Phase 7's Voucher feature** - Accounts Receivable, Accounts Payable,
      Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting,
      Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints.
- [x] Accounts Receivable (2026-08-02) - the structural mirror image of Accounts Payable, on the opposite
      ledger side: Customer Invoice matched against Sales' own purpose-built `InvoiceRequest` (not a
      three-way match - `InvoiceRequest` already combines `SalesOrderId`+`ShipmentId`+`CustomerId` at its
      own `Approved` gate, discovered carrying a class-doc comment explicitly naming it "the source
      document Finance's future Accounts Receivable will consume"), Collection Status/Aging, Credit/Debit
      Notes, Customer Statement - all posting through Voucher's own already-complete pipeline, never
      General Ledger directly. **Architecture: AR owns customer receivables; AR creates accounting vouchers
      through Finance's own existing `CreateVoucherCommand`/`VoucherPostingService`; AR never updates
      General Ledger directly; Journal Posting remains entirely inside Finance** (verified: zero reference
      to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new
      `AccountsReceivable/` folders). New `CustomerInvoice` aggregate (Company-owned, owns
      `CustomerInvoiceLine[]`) - `InvoiceNumber` (unique per Company)/`CustomerId` (validated exists/Active
      via a new Finance-local `ICustomerValidationService`, mirroring Sales' own identically-shaped
      port)/`InvoiceRequestId` (nullable)/`ReceivableAccountId` (the AR control Account each Invoice
      debits)/`Status` (`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→`Cancelled`)/
      `MatchStatus` (`NotMatched`/`Matched`/`Variance`)/`VoucherId` (the only balance-affecting reference
      ever stored)/`ReceivedAmount` (drives a computed `CollectionStatus`, never stored). Unlike
      `JournalEntry`/`VoucherLine`, a Line carries no Debit/Credit split - every Line is implicitly the
      Credit (Revenue) side, `ReceivableAccountId` always Debit - the exact structural mirror of
      `SupplierInvoiceLine` (Debit lines/Credit `PayableAccountId`), since Receivable is an Asset (normal
      Debit balance) where Payable is a Liability (normal Credit balance). New `CustomerNote` aggregate -
      one aggregate with a `NoteType` (`Credit`/`Debit`) discriminator, mirroring `SupplierNote`'s own
      shape; must reference an `Approved` `CustomerInvoice`. **Invoice Request Matching**
      (`InvoiceRequestMatchingService`, run once at Submit) compares the Invoice against its linked
      `InvoiceRequest` via a new Finance-local `ISalesDocumentValidationService` (HTTP, mirrors
      `IPurchaseDocumentValidationService`'s own pattern - zero project reference to
      `ERP.Modules.Sales.*`) - `Matched` requires the Invoice Request `Approved`, same Customer, and total
      within `0.01` tolerance of its own `RequestedAmount`; any mismatch degrades to `Variance`, never
      blocking Submit; no Invoice Request linked at all is `NotMatched`. **Workflow integration reused
      entirely unchanged from the Voucher sprint** - no new Workflow-integration code; new
      `CustomerInvoiceWorkflowOutcomeHandler`/`CustomerNoteWorkflowOutcomeHandler` (both
      `INotificationHandler<ApprovalOutcomeAnnounced>`) are the only place `Approve()`/`Reject()` are ever
      called, mirroring `SupplierInvoiceWorkflowOutcomeHandler`/`SupplierNoteWorkflowOutcomeHandler`
      exactly; on final Approval both delegate to a new `AccountsReceivablePostingService`, which calls the
      pre-existing `CreateVoucherCommand` (`VoucherType.Journal`) then the pre-existing
      `VoucherPostingService.PostAsync` directly - posting immediately from `Draft`, skipping Voucher's own
      Submit/Workflow-approval step (the Invoice's/Note's own approval already authorized it). **Credit
      Note/Debit Note post structural mirror-image Voucher shapes, themselves the mirror image of Accounts
      Payable's own Credit/Debit Note shapes** - Credit Note credits `ReceivableAccountId`/debits each Line
      (reduces the asset); Debit Note debits `ReceivableAccountId`/credits each Line (increases it,
      identically shaped to a fresh Invoice posting). **Aging** (`GetAccountsReceivableAgingQuery`) and
      **Customer Statement** (`GetCustomerStatementQuery`) are both computed reads, never stored state -
      mirror Accounts Payable's own Aging/Vendor Statement exactly, on the receivable side. **Attachment
      integration is frontend-only** - `AttachmentPanel.vue` with `entity-type="Finance.CustomerInvoice"`/
      `"Finance.CustomerNote"`, zero backend dependency. New `Finance.CustomerInvoice.Create/Read/Submit/
      RecordCollection/Cancel`, `Finance.CustomerNote.Create/Read/Submit`,
      `Finance.AccountsReceivable.Read` permissions (9 total - no AR-side approve/reject permission,
      Workflow's own policies gate that, per the Voucher/AP precedent). API:
      `POST/GET /api/v1/finance/customer-invoices`, `GET /{id}`, `POST /{id}/submit`,
      `POST /{id}/record-collection`, `POST /{id}/cancel`; `POST/GET .../customer-notes`, `GET /{id}`,
      `POST /{id}/submit`; `GET .../accounts-receivable/aging`,
      `GET .../accounts-receivable/customer-statement`. Frontend:
      `frontend/src/modules/finance/{customer-invoices,customer-notes,accounts-receivable}/` - list/detail
      views for both documents, an Aging report, a Customer Statement report, mounted under the existing
      "Finance" nav section; `npm run type-check`/`npm run build` both 0 errors. Migration
      `AddAccountsReceivable` (additive, `finance` schema, unique `(CompanyId, InvoiceNumber)`/
      `(CompanyId, NoteNumber)` indexes). 24 new Finance unit tests (`CustomerInvoiceTests`/
      `CustomerNoteTests`) + 38 new Finance integration tests (`CustomerInvoiceRepositoryTests`,
      `AccountsReceivablePermissionTests`, `AccountsReceivableCompanyGuardTests`,
      `InvoiceRequestMatchingServiceTests`, `CustomerInvoicePipelineEndToEndTests` - a real
      MediatR-container-driven Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Approved pipeline
      asserting a real Voucher/JournalEntry/LedgerBalance, a Reject path creating no Voucher,
      RecordCollection, a Cancel path, and a Credit Note pipeline;
      `AccountsReceivableAgingQueryTests`/`CustomerStatementQueryTests`). Two additive fixes to the
      pre-existing `VoucherPipelineEndToEndTests`'/`SupplierInvoicePipelineEndToEndTests`' own test DI
      containers (registering the new AR services so MediatR can construct every
      `ApprovalOutcomeAnnounced` handler when those tests publish the shared notification - each new AR
      handler still correctly no-ops on `TargetModule` mismatch; confirmed zero regressions). Finance
      module total confirmed live via a full `dotnet test ERP.slnx` run: 126 unit + 168 integration tests,
      zero regressions anywhere; solution total 2152 tests across 51 test assemblies (2090 → 2152). A
      dedicated security review confirmed zero project reference from `ERP.Modules.Finance.*` to
      `ERP.Modules.Sales.*`/`ERP.Modules.Customer.*` anywhere. See
      `docs/specifications/usecases/finance/AccountsReceivable.md` and `src/Modules/Finance/README.md`'s
      own "Accounts Receivable" addendum. **This closes Phase 7's Accounts Receivable feature** - Cash,
      Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting,
      Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints.
- [x] Accounts Payable (2026-08-02) - Supplier Invoice with header-total-level Three-Way Matching (Purchase
      Order/Goods Receipt, read-only via HTTP), Payment Status/Aging, Credit/Debit Notes, Vendor Statement -
      all posting through Voucher's own already-complete pipeline, never General Ledger directly.
      **Architecture: AP owns supplier liabilities; AP creates accounting vouchers through Finance's own
      existing `CreateVoucherCommand`/`VoucherPostingService`; AP never updates General Ledger directly;
      Journal Posting remains entirely inside Finance** (verified: zero reference to `LedgerBalance`/
      `CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `AccountsPayable/`
      folders). New `SupplierInvoice` aggregate (Company-owned, owns `SupplierInvoiceLine[]`) -
      `InvoiceNumber` (unique per Company)/`SupplierId` (validated exists/Active via a new Finance-local
      `ISupplierValidationService`, mirroring Purchase's own identically-shaped port)/`PurchaseOrderId`/
      `GoodsReceiptId` (nullable)/`PayableAccountId` (the AP control Account each Invoice credits)/`Status`
      (`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→`Cancelled`)/`MatchStatus`
      (`NotMatched`/`Matched`/`Variance`)/`VoucherId` (the only balance-affecting reference ever stored)/
      `PaidAmount` (drives a computed `PaymentStatus`, never stored). Unlike `JournalEntry`/`VoucherLine`, a
      Line carries no Debit/Credit split - every Line is implicitly Debit, `PayableAccountId` always Credit.
      New `SupplierNote` aggregate - one aggregate with a `NoteType` (`Credit`/`Debit`) discriminator,
      mirroring `Voucher`'s own "one aggregate + Type enum" shape; must reference an `Approved`
      `SupplierInvoice`. **Three-Way Matching** (`ThreeWayMatchingService`, run once at Submit) compares the
      Invoice against its linked Purchase Order/Goods Receipt via a new Finance-local
      `IPurchaseDocumentValidationService` (HTTP, mirrors `ICurrencyValidationService`'s own pattern - zero
      project reference to `ERP.Modules.Purchase.*`) - `Matched` requires the Order `Approved`, same
      Supplier, total within `0.01` tolerance, and (if linked) the Receipt `Received` for the same Order;
      any mismatch or unreachable reference degrades to `Variance`, never blocking Submit (a flag for the
      human Approver); no Order linked at all is `NotMatched` (a legitimate standalone-invoice case).
      Line-level Product/Quantity reconciliation is a documented, deliberately deferred future enhancement.
      **Workflow integration reused entirely unchanged from the Voucher sprint** - no new Workflow-
      integration code; new `SupplierInvoiceWorkflowOutcomeHandler`/`SupplierNoteWorkflowOutcomeHandler`
      (both `INotificationHandler<ApprovalOutcomeAnnounced>`) are the only place `Approve()`/`Reject()` are
      ever called, mirroring `VoucherWorkflowOutcomeHandler` exactly; on final Approval both delegate to a
      new `AccountsPayablePostingService`, which calls the pre-existing `CreateVoucherCommand`
      (`VoucherType.Journal`) then the pre-existing `VoucherPostingService.PostAsync` directly - posting
      immediately from `Draft`, skipping Voucher's own Submit/Workflow-approval step (the Invoice's/Note's
      own approval already authorized it; `Voucher.Post` already accepts both `PendingApproval` and `Draft`
      predecessors, the same allowance its own system-generated Reverse already relies on). **Credit Note/
      Debit Note post structural mirror-image Voucher shapes** - Credit Note debits `PayableAccountId`/
      credits each Line (reduces the liability); Debit Note debits each Line/credits `PayableAccountId`
      (increases it, identically shaped to a fresh Invoice posting). **Aging**
      (`GetAccountsPayableAgingQuery`) and **Vendor Statement** (`GetVendorStatementQuery`) are both
      computed reads, never stored state - Aging nets in every Approved Credit/Debit Note against its own
      Invoice before bucketing by `DueDate` (`Current`/`1-30`/`31-60`/`61-90`/`90+`); Vendor Statement lists
      every Approved Invoice/Note for one Supplier chronologically with a running balance. **Attachment
      integration is frontend-only** - `AttachmentPanel.vue` with `entity-type="Finance.SupplierInvoice"`/
      `"Finance.SupplierNote"`, zero backend dependency. New `Finance.SupplierInvoice.Create/Read/Submit/
      RecordPayment/Cancel`, `Finance.SupplierNote.Create/Read/Submit`, `Finance.AccountsPayable.Read`
      permissions (9 total - no AP-side approve/reject permission, Workflow's own policies gate that,
      per the Voucher precedent). API: `POST/GET /api/v1/finance/supplier-invoices`, `GET /{id}`,
      `POST /{id}/submit`, `POST /{id}/record-payment`, `POST /{id}/cancel`; `POST/GET .../supplier-notes`,
      `GET /{id}`, `POST /{id}/submit`; `GET .../accounts-payable/aging`,
      `GET .../accounts-payable/vendor-statement`. Frontend:
      `frontend/src/modules/finance/{supplier-invoices,supplier-notes,accounts-payable}/` - list/detail
      views for both documents, an Aging report, a Vendor Statement report, mounted under the existing
      "Finance" nav section; `npm run type-check`/`npm run build` both 0 errors. Migration
      `AddAccountsPayable` (additive, `finance` schema, unique `(CompanyId, InvoiceNumber)`/
      `(CompanyId, NoteNumber)` indexes). 24 new Finance unit tests (`SupplierInvoiceTests`/
      `SupplierNoteTests`) + 38 new Finance integration tests (`SupplierInvoiceRepositoryTests`,
      `AccountsPayablePermissionTests`, `AccountsPayableCompanyGuardTests`, `ThreeWayMatchingServiceTests`,
      `SupplierInvoicePipelineEndToEndTests` - a real MediatR-container-driven Create→Submit→
      `ApprovalOutcomeAnnounced`(Approved,final)→Approved pipeline asserting a real Voucher/JournalEntry/
      LedgerBalance, a Reject path creating no Voucher, RecordPayment, and a Credit Note pipeline; 
      `AccountsPayableAgingQueryTests`/`VendorStatementQueryTests`). One additive fix to the pre-existing
      `VoucherPipelineEndToEndTests`' own test DI container (registering the new AP services so MediatR can
      construct every `ApprovalOutcomeAnnounced` handler when that test publishes the shared notification -
      each new AP handler still correctly no-ops on `TargetModule` mismatch; confirmed zero regressions).
      Finance module total confirmed live via a full `dotnet test ERP.slnx` run: 102 unit + 130 integration
      tests, zero regressions anywhere; solution total 2090 tests across 51 test assemblies (2028 → 2090). A
      dedicated security review confirmed zero project reference from `ERP.Modules.Finance.*` to
      `ERP.Modules.Purchase.*`/`ERP.Modules.Supplier.*` anywhere. See
      `docs/specifications/usecases/finance/AccountsPayable.md` and `src/Modules/Finance/README.md`'s own
      "Accounts Payable" addendum. **This closes Phase 7's Accounts Payable feature** - Accounts Receivable,
      Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting,
      Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints.
- [x] Cash (2026-08-02) - Cash Account/Cash Transaction/Cash Reconciliation/Cash Period Closing ("Cash
      Closing"), all posting through Voucher's own already-complete Create/Post pipeline, never General
      Ledger directly. **Architecture: Cash owns Cash Accounts and Cash Transactions only; Cash creates
      accounting vouchers through Finance's own existing `CreateVoucherCommand`/`VoucherPostingService`; Cash
      never updates General Ledger directly; Journal Posting remains entirely inside Finance** (verified:
      zero reference to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under
      the new `Cash/` folders). New `CashAccount` aggregate (Company-owned, flat) -
      `AccountCode`(unique per Company)/`AccountName`/`CashAccountType`(`Cash`/`Bank`/`PettyCash`)/
      `LinkedGlAccountId` (a Chart of Accounts Account, validated `IsPostingAllowed`/`Active` via the same
      shape `VoucherLineAccountValidation` already established)/`CurrencyId`/`Custodian` (plain string, no HR
      module exists yet to reference)/`OpeningBalance`/`Status`
      (`Active`⇄`Inactive`→`Closed`). New `CashTransaction` aggregate (Company-owned, flat) -
      `TransactionNumber`(unique per Company)/`CashAccountId`/`TransactionType`
      (`Receipt`/`Payment`/`TransferOut`/`TransferIn`/`Adjustment`)/`Amount`/`CounterpartAccountId`/
      `IsIncrease` (implied for Receipt/Payment/Transfer, caller-supplied for Adjustment, the one Type with
      no inherent direction)/`Status` (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed` -
      identical shape to `VoucherStatus`)/`VoucherId` (the only balance-affecting reference ever stored,
      mirroring `Voucher.JournalEntryId`). **Manual Receipt/Payment/Adjustment go through Cash's own
      Submit/Workflow approval** - a new `CashTransactionWorkflowOutcomeHandler :
      INotificationHandler<ApprovalOutcomeAnnounced>` is the only place `Post()`/`Reject()` are called from
      that path, delegating to a new `CashPostingService` (builds a 2-line Voucher via the pre-existing
      `CreateVoucherCommand`/`VoucherPostingService.PostAsync`). **A Cash Transfer posts immediately through
      exactly one shared Voucher, skipping Submit/Workflow entirely** - a real architecture decision made
      mid-sprint after the naive "two independent approvals" design was found to produce two separate
      Vouchers, breaking the reversal assumption that a Transfer's linked pair shares one Voucher; a Transfer
      only ever moves money between this Company's own Cash Accounts, never externally, so a two-sided
      document has no single natural Workflow approver the way a one-sided Receipt/Payment does. **AP Payment
      creates Cash Payment, AR Collection creates Cash Receipt** - `RecordSupplierInvoicePaymentCommand`/
      `RecordCustomerInvoiceCollectionCommand` each gained a required `CashAccountId`/date parameter and now
      call a new `CashTransactionAutoPostingService.PostAsync`, Posting immediately - the Invoice's own
      approval already authorized the payment/collection, closing the deferred Integration Point both
      sprints' own specs originally flagged. **Reverse** mirrors `Voucher.CreateReversal` exactly (flips
      `IsIncrease`, prefixes `TransactionNumber` with `REV-`, reverses the original's own Voucher through the
      pre-existing `ReverseVoucherCommand`); a Transfer's linked pair is reversed together in one call, both
      sides Posted with the same reversal `VoucherId`. New `CashReconciliation` aggregate (owns
      `CashReconciliationLine[]`, mirrors `Voucher`/`VoucherLine`'s own shape) - `Create` builds one uncleared
      Line per Posted, not-yet-reconciled Cash Transaction as of the Statement Date; `ToggleLine`/`Complete`
      (asserts `ClearedBalance == StatementBalance` within a `0.01` tolerance, the same tolerance AP/AR's own
      matching services use, then marks every cleared Line's own Cash Transaction Reconciled). New
      `CashPeriodClosing` aggregate ("Cash Closing") - a readiness-gate-only record, one per
      `(CashAccountId, FiscalPeriodId)`, mirroring `PrepareFiscalYearClosingCommand`'s own pattern - requires
      a Completed Reconciliation covering the Period's own End Date and no remaining open Cash Transactions;
      never rolls a balance forward itself. New `Finance.CashAccount.*`(6)/`Finance.CashTransaction.*`(4)/
      `Finance.CashReconciliation.*`(4)/`Finance.CashClosing.Create`(1) permissions (15 total - no
      Finance-specific approve/reject permission, per the Voucher precedent). API:
      `POST/GET /api/v1/finance/cash-accounts`, `GET /{id}`, `GET /{id}/balance`, `PUT /{id}`,
      `POST /{id}/activate|deactivate|close`; `POST .../cash-transactions/receipts|payments|transfers|adjustments`,
      `GET .../cash-transactions`, `GET /{id}`, `GET .../register`, `POST /{id}/submit`,
      `POST /{id}/reverse`; `POST/GET .../cash-reconciliations`, `GET /{id}`,
      `POST /{id}/lines/{cashTransactionId}/toggle`, `POST /{id}/complete`; `POST .../cash-closings`.
      Frontend: `frontend/src/modules/finance/{cash-accounts,cash-transactions,cash-reconciliation}/` - a
      Cash Account list/detail (with a live Cash Balance) and a Cash Transaction list (one Create dialog per
      kind) and detail (Submit/Approve/Reject/Reverse), and a Cash Reconciliation page (start, toggle cleared
      Lines, Complete, then Close the Cash Period) - mounted under `/finance/cash-accounts*`/
      `/finance/cash-transactions*`/`/finance/cash-reconciliation*`; `npm run type-check`/`npm run build`
      both 0 errors. Migration `AddCashManagement` (additive, `finance` schema, unique
      `(CompanyId, AccountCode)`/`(CompanyId, TransactionNumber)`/
      `(CompanyId, CashAccountId, FiscalPeriodId)` indexes). 41 new Finance unit tests (`CashAccountTests`,
      `CashTransactionTests`, `CashReconciliationTests`, `CashPeriodClosingTests`) + 44 new Finance
      integration tests (`CashAccountRepositoryTests`, `CashTransactionRepositoryTests`,
      `CashPermissionTests`, `CashCompanyGuardTests`, `CashPipelineEndToEndTests` - a real
      MediatR-container-driven Receipt Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted
      pipeline asserting a real Voucher/JournalEntry/LedgerBalance, a Reject path, a Transfer pipeline
      asserting one shared Voucher and a joint Reverse, an Adjustment pipeline, and a Reconciliation→Complete
      pipeline) - Finance module total confirmed live via a full `dotnet test ERP.slnx` run: 167 unit + 212
      integration tests, zero regressions anywhere; solution total 2237 tests across 51 test assemblies (2152
      → 2237). Additive fixes to the pre-existing `VoucherPipelineEndToEndTests`'/
      `SupplierInvoicePipelineEndToEndTests`'/`CustomerInvoicePipelineEndToEndTests`' own test DI containers
      (registering the new Cash services so MediatR can construct `CashTransactionWorkflowOutcomeHandler`
      when those tests publish the shared notification - it still correctly no-ops on `TargetModule`
      mismatch), plus `RecordPayment`/`RecordCollection` assertions extended to confirm a Posted Cash
      Payment/Receipt is also created. A dedicated security review confirmed zero project reference from
      `ERP.Modules.Finance.*` to any other business module beyond what AP/AR/Voucher already established;
      company isolation (`EnsureBelongsToCompany`) applied on every caller-suppliable-id load path. See
      `docs/specifications/usecases/finance/CashManagement.md` and `src/Modules/Finance/README.md`'s own
      "Cash Management" addendum. **This closes Phase 7's Cash feature** - Bank, Budget, Fixed Asset,
      Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial
      Reports all remain for future Phase 7 sprints.
- [x] Bank (2026-08-23) - Bank Account/Bank Transaction/Bank Statement Import/Bank Reconciliation/Bank Period
      Closing ("Bank Closing"), all posting through Voucher's own already-complete Create/Post pipeline,
      never General Ledger directly. **Architecture: Bank Management owns Bank Accounts, Bank Transactions,
      Bank Statements, and Bank Reconciliations only; Bank creates accounting vouchers through Finance's own
      existing `CreateVoucherCommand`/`VoucherPostingService`; Bank never updates General Ledger directly**
      (verified: zero code reference to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand`
      anywhere under the new `Bank/` folders - only doc-comment mentions explaining the constraint). New
      `BankAccount` aggregate (Company-owned, flat) -
      `AccountCode`(unique per Company)/`AccountName`/`BankName`/`BranchName`/`AccountNumber`(masked
      `****`+last4 in every list/search DTO)/`Iban`/`SwiftCode`/`LinkedGlAccountId` (a Chart of Accounts
      Account, validated `IsPostingAllowed`/`Active`, same shape `CashAccountGlValidation` already
      established)/`CurrencyId`/`OpeningBalance`/`OpeningBalanceDate`/`Status`
      (`Active`⇄`Inactive`→`Closed`, identical lifecycle to `CashAccount`). New `BankTransaction` aggregate
      (Company-owned, flat) - `TransactionNumber`(unique per Company)/`BankAccountId`/`TransactionType`
      (`Deposit`/`Withdrawal`/`TransferOut`/`TransferIn`/`Fee`/`Interest` - two more than
      `CashTransactionType`, since bank statements routinely carry bank-initiated Fee/Interest lines)/
      `Amount`/`CounterpartAccountId`/`Status` (`Draft`→`PendingApproval`→`Posted`/`Rejected`,
      `Posted`→`Reversed` - identical shape to `CashTransactionStatus`)/`VoucherId` (the only
      balance-affecting reference ever stored)/`BankStatementLineId` (set only once matched). Unlike Cash's
      own `Adjustment`, every Bank Transaction Type carries an inherent direction, so `IsIncrease` is never
      caller-supplied - always resolved from Type. **Manual Deposit/Withdrawal/Fee/Interest go through
      Bank's own Submit/Workflow approval** via a new `BankTransactionWorkflowOutcomeHandler :
      INotificationHandler<ApprovalOutcomeAnnounced>`, delegating to a new `BankPostingService` (a sibling
      of `CashPostingService`, not shared code - builds a 2-line Voucher via the pre-existing
      `CreateVoucherCommand`/`VoucherPostingService.PostAsync`). **A Bank Transfer posts immediately through
      exactly one shared Voucher, skipping Submit/Workflow entirely**, identical rationale to Cash Transfer.
      **Reverse** mirrors `CashTransaction.CreateReversal` exactly. New `BankStatement` aggregate (owns
      `BankStatementLine[]`, immutable/append-only once Imported) - **Bank Statement Import is idempotent by
      construction**: `ImportSourceHash = SHA256(BankAccountId, PeriodStartDate, PeriodEndDate, file bytes)`
      under a unique `(CompanyId, BankAccountId, ImportSourceHash)` index makes a byte-identical re-upload a
      no-op returning the existing Statement; each Line's own
      `LineHash = SHA256(BankAccountId, LineDate, Amount, ExternalReference, Description)` is deduplicated
      per Bank Account across every prior Statement under a `(CompanyId, BankAccountId, LineHash)` unique
      index, so an overlapping-date-range re-statement never double-imports a real-world Line. New
      `BankReconciliation` aggregate (owns `BankReconciliationLine[]`) - `Create` **auto-matches** the
      Statement's own unmatched Lines against this Bank Account's Posted, not-yet-reconciled Bank
      Transactions (amount+date-within-tolerance+reference, or a unique amount+date candidate; an ambiguous
      multi-candidate match is left `Unmatched` rather than guessed); `MatchLine` (manual match, Draft only);
      `CreateReconciliationAdjustment` (a Statement Line with no plausible match, e.g. a bank fee never
      separately recorded - creates a real **Posted** Bank Transaction through the same `BankPostingService`
      used everywhere else, preserving full auditability, never a balance edit with no accounting trail);
      `Complete` asserts `ClearedBalance == StatementBalance` within the same `0.01` tolerance Cash/AP/AR
      already use, then `BankTransaction.MarkReconciled` for every matched Line. New `BankPeriodClosing`
      ("Bank Closing") - a readiness-gate-only record, one per `(BankAccountId, FiscalPeriodId)`, mirrors
      `CashPeriodClosing`'s own pattern exactly. New `Finance.BankAccount.*`(6)/`Finance.BankTransaction.*`(4)/
      `Finance.BankStatement.*`(2)/`Finance.BankReconciliation.*`(5)/`Finance.BankClosing.Create`(1)
      permissions (18 total) added into the existing `FinancePermissions.cs` - no separate permission-seed
      catalog file exists, the reflection-checked `[Authorize(Policy=...)]` attributes are the source of
      truth, verified by a new `BankPermissionTests` (reflection-based, mirrors `CashPermissionTests`
      exactly). API: `POST/GET /api/v1/finance/bank-accounts`, `GET /{id}`, `GET /{id}/balance`, `PUT /{id}`,
      `POST /{id}/activate|deactivate|close`; `POST .../bank-transactions/deposits|withdrawals|transfers|fees|interest`,
      `GET .../bank-transactions`, `GET /{id}`, `GET .../register`, `POST /{id}/submit`, `POST /{id}/reverse`;
      `POST .../bank-statements/import` (multipart CSV), `GET .../bank-statements`, `GET /{id}`;
      `POST/GET .../bank-reconciliations`, `GET /{id}`, `POST /{id}/lines/{bankStatementLineId}/match`,
      `POST /{id}/lines/{bankStatementLineId}/adjust`, `POST /{id}/complete`; `POST .../bank-closings`.
      Frontend: `frontend/src/modules/finance/{bank-accounts,bank-transactions,bank-statements,
      bank-reconciliation}/` - a Bank Account list (masked Account Number)/detail (with a live Bank
      Balance), a Bank Transaction list (one Create dialog per kind: Deposit/Withdrawal/Transfer/Fee/
      Interest) and detail (Submit/Approve/Reject/Reverse, with `AttachmentPanel` for
      `Finance.BankTransaction`), a Bank Statement list (CSV Import) and detail (with `AttachmentPanel` for
      `Finance.BankStatement`), and a Bank Reconciliation page (auto-match on Create, Manual Match, Create
      Adjustment, Complete, then Close the Bank Period) - mounted under `/finance/bank-accounts*`/
      `/finance/bank-transactions*`/`/finance/bank-statements*`/`/finance/bank-reconciliation*`;
      `npm run type-check`/`npm run build` both 0 errors. Migration `AddBankManagement` (additive, `finance`
      schema, 7 new tables, unique `(CompanyId, AccountCode)`/`(CompanyId, TransactionNumber)`/
      `(CompanyId, BankAccountId, ImportSourceHash)`/`(CompanyId, BankAccountId, LineHash)`/
      `(CompanyId, BankAccountId, FiscalPeriodId)` indexes). New Finance unit tests (`BankAccountTests`,
      `BankTransactionTests`, `BankStatementTests`, `BankReconciliationTests`, `BankPeriodClosingTests`) +
      new Finance integration tests (`BankAccountRepositoryTests`, `BankTransactionRepositoryTests`,
      `BankStatementImportTests` - asserting re-import of an identical file is a no-op and an
      internally-duplicated Line is skipped, `BankReconciliationMatchingTests`, `BankPermissionTests`,
      `BankCompanyGuardTests`, `BankPipelineEndToEndTests` - a real MediatR-container-driven Deposit
      Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipeline asserting a real
      Voucher/JournalEntry/LedgerBalance, a Reject path, a Transfer pipeline asserting one shared Voucher and
      a joint Reverse, a Fee/Interest pipeline, and an Import→Reconcile→Complete pipeline) - Finance module
      total confirmed live via a full `dotnet test ERP.slnx` run: 229 unit + 275 integration tests, zero
      regressions anywhere; solution total 2362 tests across 51 test assemblies (2237 → 2362). Additive fixes
      to the pre-existing `CashPipelineEndToEndTests`'/`VoucherPipelineEndToEndTests`'/
      `SupplierInvoicePipelineEndToEndTests`'/`CustomerInvoicePipelineEndToEndTests`' own test DI containers
      (registering the new Bank services so MediatR can construct `BankTransactionWorkflowOutcomeHandler`
      when those tests publish the shared notification - it still correctly no-ops on `TargetModule`).
      **Out of scope this sprint, documented as deferred Integration Points**: Bank<->Cash Account transfers
      (both remain same-kind-only transfers), OFX/MT940/direct bank-API statement fetch (CSV only),
      enforcing `BankPeriodClosing` against new Bank Transaction Create (today a readiness record only, same
      documented gap as `CashPeriodClosing`), multi-currency FX revaluation, and configurable auto-match
      tolerance (hardcoded ±3 days/exact amount this sprint). See
      `docs/specifications/usecases/finance/BankManagement.md` and `src/Modules/Finance/README.md`'s own
      "Bank Management" addendum. **This closes Phase 7's Bank feature** - Budget, Fixed Asset, Depreciation,
      Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all
      remain for future Phase 7 sprints.
- [x] Budget (completed 2026-08-27, see CHANGELOG.md's "Phase 7 — Finance: Budget Management" entry — `BudgetDefinition`
      (Company-owned aggregate root, one per Fiscal Year) owning `BudgetVersion[]` (Draft/PendingApproval/
      Approved/Rejected/Frozen/Superseded, exactly one `IsCurrent` per Definition) owning `BudgetLine[]`
      (Account × Fiscal Period × optional Department/Cost Center(string)/Project(string)/Currency × Amount ×
      Category). Submit starts a real Workflow approval instance exactly like Voucher's own Submit -
      `BudgetDefinitionWorkflowOutcomeHandler` (reacting to the pre-existing `ApprovalOutcomeAnnounced`
      notification) is the only place Approve/Reject are applied - no Finance-side approve/reject permission,
      mirroring Voucher exactly. Freeze locks an Approved Version against further line edits
      (`BUDGET_VERSION_IS_FROZEN`); Revision is Application-layer supersede-and-replay off a Frozen Version -
      RFQ's own mechanism reused unchanged in spirit: source Version marked `Superseded`/`IsCurrent = false`
      and retained forever (no hard delete), new Draft Version created with lines deep-copied and
      `CreatedFromVersionId` set. Budget vs Actual/Utilization/Variance are pure read-side projections joining
      `BudgetLine` sums against the pre-existing `LedgerBalance` read model by Account/Fiscal Period - Budget
      never creates a Journal Entry or mutates `LedgerBalance`, verified zero reference to
      `ApplyPosting`/`CreateForFirstTouch`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under
      the new `Budget/` folders. Cost Center and Project are plain strings, not master-data aggregates - no
      dedicated module for either exists anywhere in this platform, and Purchase Request's own `CostCenter`
      header field already set this precedent. Department reuses Organization's existing `Department` via a
      new `IDepartmentValidationService` port (Purchase's own pattern). `BudgetDefinitionCompanyGuard` written
      into every load-by-id handler from the start (Supplier Quotation's own lesson applied proactively, not
      retrofitted after a review finding) - confirmed by a dedicated cross-company IDOR regression test. New
      `Finance.Budget.Create/Read/Submit/Freeze/Revise` permissions (5 total - no Approve/Reject permission).
      One additive migration (`AddBudgetManagement`, three new tables, RowVersion concurrency on
      Definition/Version). Frontend: `frontend/src/modules/finance/budgets/` (List/Create/Detail/Bulk-Allocate
      views, three sibling Budget vs Actual/Utilization/Variance routes - this codebase has no Tab component
      anywhere, matching how AP Aging/Vendor Statement are already registered; Utilization uses PrimeVue's own
      `ProgressBar`, since no charting library exists in this repo's `package.json`; Department/Currency
      remain free-text Id inputs, the same precedent `VoucherListView`/`PurchaseRequestCreateView` already
      set, since no Organization/Currency master-data frontend module exists to source a picker from).
      70 new tests (24 unit + 46 integration, including the IDOR regression, freeze/revise lifecycle,
      fiscal-period-in-fiscal-year validation, permission tests, and Budget-vs-Actual/Utilization/Variance
      against real `LedgerBalance` fixture data) - solution total 2362 → 2432, zero regressions, confirmed
      live via a full `dotnet test ERP.slnx` run (51 test assemblies, 0 failures) and `dotnet build ERP.slnx`
      (0 errors); frontend `npm run type-check`/`npm run build` both 0 errors. **Documented, deliberate
      limitations**: `LedgerBalance` carries no Department/Cost Center/Project dimension today, so those
      filters narrow the Budget side of Budget vs Actual only, not the Actual side; no FX translation across
      `BudgetLine.CurrencyId` in the comparison queries (single-currency this sprint); Budget-side-driven
      grouping means an Account/Period with posted activity but no Budget Line produces no row, by design.
      See `docs/specifications/usecases/finance/BudgetManagement.md` and `src/Modules/Finance/README.md`'s own
      "Budget Management" addendum for the full write-up. **This closes Phase 7's Budget feature** - Fixed
      Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and
      Financial Reports all remain for future Phase 7 sprints, not started in this pass.)
- [x] Fixed Asset (completed 2026-08-28, see CHANGELOG.md's "Phase 7 — Finance: Fixed Asset Management" entry
      — tenth Phase 7 sprint. `AssetCategory` (classification master data, `AssetAccountId` validated
      Active/IsPostingAllowed/AccountGroup=Asset) and `FixedAsset` (Company-owned header + three append-only
      history collections — AssetTransferHistory/AssetValuationHistory/AssetStatusHistory), lifecycle
      Draft→Acquired→InService→Disposed/Retired, `AssetNumber` system-generated (`FA-{Year}-{Sequence:D6}`,
      mirroring RFQ's own sequence generator). Capitalization and Disposal/Retirement both post exclusively
      through the pre-existing `CreateVoucherCommand`/`VoucherPostingService` pipeline via new Workflow outcome
      handlers (`FixedAssetCapitalizationWorkflowOutcomeHandler`/`FixedAssetDisposalWorkflowOutcomeHandler`,
      mirroring `SupplierInvoiceWorkflowOutcomeHandler` exactly) — **Fixed Asset never calls
      `CreateJournalEntryCommand`/`PostJournalEntryCommand` or writes to `LedgerBalance`**, confirmed by direct
      grep. Transfer/Revalue (InService only) append history rows with no accounting impact — Revaluation
      records a fact, not a posting, a documented scope decision. 13 new permissions
      (`Finance.AssetCategory.*` (5) + `Finance.FixedAsset.*` (8)), no Fixed-Asset-side Approve/Reject
      permission. 149 new tests (95 unit + 54 integration, including a terminal-state-immutability sweep and
      full Capitalization/Disposal Workflow-approval pipeline tests against real Voucher/JournalEntry/
      LedgerBalance) — solution total 2432 → 2581, zero regressions, confirmed live via a full
      `dotnet test ERP.slnx` run (51 test assemblies, 0 failures) and `dotnet build ERP.slnx` (0 errors);
      frontend `npm run type-check`/`npm run build` both 0 errors. A dedicated security review found and fixed
      two Low-severity findings same-sprint (missing cross-Company check on a linked Supplier Invoice's Payable
      Account at Capitalization; Disposal Gain/Loss Account not restricted to Revenue/Expense AccountGroup) —
      no Critical/High findings. One EF Core owned-collection Guid-key tracking bug (the same class Budget's
      own `BudgetVersion`/`BudgetLine` already hit) was found by QA and fixed with `ValueGeneratedNever()`
      before merge. **Documented, deliberate limitations**: Depreciation calculation/schedule/posting is
      explicitly not built this sprint — `AccumulatedDepreciationAccountId`/`DepreciationExpenseAccountId`/
      `DefaultUsefulLifeMonths` are declared fields only; Disposal's Gain/Loss computation uses full
      `CapitalizedCost` as book value (no Accumulated Depreciation to net against yet); Revaluation posts no
      Journal Entry/Voucher; no Line-level Purchase Order/Goods Receipt three-way matching (header-level
      `SupplierInvoiceId` reference only); Custodian remains a plain string pending a future HR module. See
      `docs/specifications/usecases/finance/FixedAssetManagement.md` and `src/Modules/Finance/README.md`'s own
      "Fixed Asset Management" section for the full write-up. **This closes Phase 7's Fixed Asset feature** -
      Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial
      Reports all remain for future Phase 7 sprints, not started in this pass.)
- [x] Depreciation (completed 2026-08-28, see CHANGELOG.md's "Phase 7 — Finance: Depreciation Management"
      entry — eleventh Phase 7 sprint. `DepreciationSchedule` (one Active Schedule per FixedAsset, owned
      append-only `DepreciationSchedulePeriod[]`, Method Straight-Line/Declining Balance/Double Declining
      Balance/Units of Production, computed-never-stored AccumulatedDepreciation/NetBookValue) and
      `DepreciationRun` (owned `DepreciationRunLine[]`, Preview with zero persistence side effects, Post
      creates one consolidated multi-Asset Voucher per Run — Debit distinct Depreciation Expense Accounts /
      Credit distinct Accumulated Depreciation Accounts, summed per Account). `DepreciationCalculationService`
      is a pure, deterministic, zero-I/O calculation engine per Method, hosted in the Domain layer (a
      documented deviation from the original Application-layer plan, since Domain cannot reference
      Application in this codebase and `DepreciationSchedule.Create` must call it directly). Posting is
      exclusively through the pre-existing `CreateVoucherCommand`/`VoucherPostingService` pipeline via a new
      `DepreciationRunWorkflowOutcomeHandler` — **Depreciation never calls `CreateJournalEntryCommand`/
      `PostJournalEntryCommand` or writes to `LedgerBalance`**, confirmed by direct grep. **Closes the
      documented gap Fixed Asset Management's own Risk section flagged**: `FixedAssetPostingService
      .PostDisposalAsync` is additively enhanced (a new Company-scoped `IAccumulatedDepreciationQuery` port)
      to net Accumulated Depreciation out of Disposal book value and add a third Voucher line removing it
      from the books; `FixedAssetDisposalWorkflowOutcomeHandler` is additively enhanced to Suspend an Asset's
      own Active Schedule after Dispose/Retire — both changes are fully backward compatible with every
      already-shipped Fixed Asset Disposal test, confirmed live. 10 new permissions
      (`Finance.DepreciationSchedule.*` (4) + `Finance.DepreciationRun.*` (5) +
      `Finance.DepreciationMethod.Read` (1)). 169 new tests (111 unit + 58 integration, including the
      full Create Schedule→Preview→Run→Submit→Post pipeline against real Voucher/JournalEntry/LedgerBalance,
      a two-independent-Runs idempotency proof, Reversal, and Disposal-netting integration tests) — solution
      total 2581 → 2750, zero regressions including every pre-existing Fixed Asset test, confirmed live via a
      full `dotnet test ERP.slnx` run (51 test assemblies, 0 failures) and `dotnet build ERP.slnx` (0 errors);
      frontend `npm run type-check`/`npm run build` both 0 errors. **A Critical bug was found by this sprint's
      own QA pass and fixed before merge**: `DepreciationRunWorkflowOutcomeHandler` originally posted a real
      Voucher before checking whether the targeted Period was still Scheduled, letting a second independent
      Run double-post before its own idempotency guard fired — fixed by moving the Status check ahead of any
      Voucher-line construction, re-verified by a dedicated security review. **That same security review
      found and fixed three further issues**: a misleading EF index comment claiming a database-level
      uniqueness guarantee the actual index never enforced (replaced with a real filtered unique index on
      `(DepreciationScheduleId, FiscalPeriodId)`); closed-period rejection checked only the Run's own header
      FiscalPeriod, not each targeted Period's own FiscalPeriod (fixed with a per-Line re-check, failing only
      that Line rather than the whole Run); `IAccumulatedDepreciationQuery` had no Company scoping (fixed,
      defense-in-depth). **One limitation remains documented, not fixed**: a fully concurrent pair of Runs
      across separate database transactions could still each post before the new unique index rejects the
      second Period update — closing this fully requires restructuring the shared Voucher-posting transaction
      boundary every other Phase 7 posting-through-Voucher sprint (AP, AR, Cash, Bank, Budget, Fixed Asset)
      already depends on identically, out of proportion for this sprint alone per CLAUDE.md's own "do not
      refactor unrelated completed modules" instruction — tracked as a platform-wide concern, not swept under
      the rug; a related, pre-existing, module-wide gap (`FinanceUnitOfWork` never translates a raw
      `DbUpdateConcurrencyException` into the existing `ConcurrencyConflictException`/clean-409 path) is
      documented alongside it. See `docs/specifications/usecases/finance/DepreciationManagement.md` (including
      its own "Known Limitations" section) and `src/Modules/Finance/README.md`'s own "Depreciation Management"
      section for the full write-up. **This closes Phase 7's Depreciation feature** - Financial Closing,
      Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future
      Phase 7 sprints, not started in this pass.)
- [x] Financial Closing (completed 2026-08-28, see CHANGELOG.md's "Phase 7 — Finance: Financial Closing"
      entry — twelfth Phase 7 sprint, the most cross-cutting Finance sprint to date. `PeriodClosing`
      (Company-owned, one row per attempt to Close/Reopen a FiscalPeriod, owned append-only
      `ClosingChecklistItem[]` snapshot) and `YearEndClosing` (structural mirror for FiscalYear, single
      derived readiness check) orchestrate the pre-existing `FiscalYear.CloseFiscalPeriod`/
      `LockFiscalPeriod`/`ReopenFiscalPeriod`/`PrepareClosing` transitions — never a second accounting engine,
      never a duplicate of Fiscal Year/Period master data. A fixed, documented Closing Checklist (not an
      invented rule engine) checks each already-shipped Finance sub-feature's own repository for blocking
      conditions (Draft Journal Entries/Vouchers, pending AP/AR invoices, incomplete Cash/Bank Period
      Closing, pending Depreciation Runs, pending Fixed Asset transactions); Exchange Difference/Tax
      Posting/Required Adjustments are explicitly `NotApplicable` this sprint, not invented ahead of those
      features existing. `FiscalYearStatus` gains its long-deferred terminal `Closed` value (General Ledger's
      own spec named this "a separately-scoped future Financial Closing feature") via new additive
      `FiscalYear.CompleteYearEndClosing`/`ReopenYear` methods — `ReopenYear` verified to never touch any
      owned FiscalPeriod's own Status (Business Rule 7). **Closes Cash Management's own documented gap**:
      `CreateCashPayment`/`Receipt`/`Transfer`/`Adjustment`/`ReverseCashTransaction` and six Bank equivalents
      each gain an additive guard rejecting a new dated transaction against an already-`CashPeriodClosing`/
      `BankPeriodClosing`-closed Account/Period pair. 9 new permissions
      (`Finance.PeriodClosing.*`/`Finance.YearEndClosing.*`/`Finance.ClosingReadiness.Read`) — Reopen
      deliberately uses a distinct, stricter permission than Close. 135+ new tests (unit + integration,
      including full Close/Reopen pipelines against real Workflow approval, the Acceptance-Criterion-4
      regression proof that every existing posting command still rejects a Closed Period unchanged, and
      Cash/Bank enforcement tests) — solution total 2750 → 2887, zero regressions including every
      pre-existing Cash/Bank/Fixed Asset/Depreciation test, confirmed live via a full `dotnet test ERP.slnx`
      run (51 test assemblies, 0 failures) and `dotnet build ERP.slnx` (0 errors); frontend
      `npm run type-check`/`npm run build` both 0 errors. **Two real Critical/Medium bugs were found and
      fixed before merge**: (1) `PERIOD_CLOSING_ALREADY_PENDING`/`YEAR_END_CLOSING_ALREADY_PENDING` — the
      sprint's own explicitly-named "critical concurrency requirement" — was enforced only by an
      application-layer pre-check with no database backstop, found by QA and fixed with a real filtered
      unique index (the identical pattern Depreciation's own security review already applied to
      `DepreciationSchedulePeriod`), proven by a dedicated TOCTOU test; (2) a dedicated security review found
      Reopen shared the exact same permission/Workflow documentType as Close with no distinct authorization
      strength, fixed by splitting Submit into `.../submit-close`/`.../submit-reopen` endpoints with distinct
      permissions and a `CLOSING_TYPE_ENDPOINT_MISMATCH` server-side guard. **A third, unrelated pre-existing
      gap was also found and fixed while preparing this sprint's own migration**: the Depreciation sprint's
      own EF-configuration fix for `DepreciationSchedulePeriod`'s unique index had never actually been
      captured in a migration (model/migration drift) — closed with a new corrective migration,
      `FixDepreciationSchedulePeriodUniqueIndex`. **One limitation remains documented, not fixed**: the new
      unique indexes are a single-database guarantee (the "no inconsistent final state" requirement is fully
      satisfied), but `FinanceUnitOfWork` still does not translate the resulting raw exception into a clean
      409 for the losing caller — a pre-existing, module-wide gap already flagged the same way by
      Depreciation's own sprint, not introduced here. See
      `docs/specifications/usecases/finance/FinancialClosing.md` (including its own "Security Review Fixes
      Applied This Sprint"/"Known Limitations" sections) and `src/Modules/Finance/README.md`'s own "Financial
      Closing" section for the full write-up. **This closes Phase 7's Financial Closing feature** - Exchange
      Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7
      sprints, not started in this pass.)
- [x] Exchange Difference (completed 2026-08-29, see CHANGELOG.md's "Phase 7 — Finance: Exchange Difference
      Management" entry — thirteenth Phase 7 sprint. `RevaluationRun`/`RevaluationResult` compute Unrealized
      (foreign-currency balance restatement at a closing rate) and Realized (Cash/Bank settlement) exchange
      gain/loss via a pure `ExchangeDifferenceCalculationService`, sourcing every rate read-only from the
      existing Currency module's `GetRateAsOf`. Workflow-driven approval posts exactly one consolidated
      Voucher per Run through the pre-existing `CreateVoucherCommand`/`VoucherPostingService` pipeline, after
      every result's eligibility is re-validated - never a second accounting engine, never a direct
      `LedgerBalance` mutation. Idempotency backed by a real filtered unique index
      (`UX_RevaluationResult_Company_PostedIdempotencyKey`), not only an application check. A dedicated
      security review found no Critical/High/Medium issues. 7 new views under
      `frontend/src/modules/finance/exchange-difference/`. Solution total 2887 → 2955 tests, zero
      regressions; `dotnet build ERP.slnx` 0 errors; frontend `npm run type-check`/`npm run build` both 0
      errors. **This closes Phase 7's Exchange Difference feature** - Tax posting, Financial Dashboard, and
      Financial Reports all remain for future Phase 7 sprints, not started in this pass.)
- [x] Tax posting (completed 2026-09-02, see CHANGELOG.md — new `ERP.Modules.Finance.Domain/Application/
      Infrastructure/Api/TaxPosting` feature built entirely on top of the existing Tax module's master data
      (`TaxProfile`/`TaxRate`, consumed read-only through a new `ITaxProfileService` HTTP port mirroring
      Sales' own copy) and this module's own existing Voucher/Journal/General Ledger/Financial Closing
      pipeline — never a duplicate Tax master-data system, never a second posting engine, never a direct
      `LedgerBalance` mutation. Four new aggregates: `TaxAccountMapping` (Finance-owned config mapping an
      existing Tax Profile + Input/Output direction to an existing Chart-of-Accounts Account — the GL routing
      decision Tax master data deliberately does not carry), `TaxPosting` (the core accounting posting per
      source transaction — Draft → Posted/Skipped/Reversed, snapshots its own Tax Rate/Amount/Account so a
      historical posting stays reproducible even if the Tax Profile's rate later changes), `TaxSettlement`
      (periodic net settlement of accumulated Input Tax against Output Tax for one Tax Profile/Fiscal Period,
      posting one consolidated clearing Voucher), and a pure `TaxPostingCalculationService` (rate% × taxable
      amount, exemption/skip detection, balanced Debit/Credit direction — mirrors
      `ExchangeDifferenceCalculationService`'s own Domain-layer-service deviation and rationale exactly).
      Idempotency backed by a real filtered unique index (`UX_TaxPosting_Company_PostedIdempotencyKey` on
      `(CompanyId, PostedIdempotencyKey)`), not only an application-layer pre-check — the same
      database-level-guarantee pattern `UX_RevaluationResult_Company_PostedIdempotencyKey` already
      established. AP/AR integration closes a real pre-existing gap rather than inventing a new business
      transaction type: `SupplierInvoiceLine`/`CustomerInvoiceLine` gained an additive, optional
      `TaxProfileId` (mirrors `SalesOrderLine`'s own pattern), and two new
      `INotificationHandler<DomainEventNotification<...InvoiceApproved>>` handlers automatically Post an
      Input/Output Tax Posting per taxed Line the moment an Invoice is Approved — a Tax Posting's own
      `SourceReferenceId` is the Line's own Id (not the Invoice's), so multiple taxed Lines on one Invoice
      each get an independent, idempotent posting. Tax Posting's own contra account is deliberately the
      source Line's own Expense/Revenue Account (reclassifying the tax portion out of that already-posted,
      tax-inclusive Amount), never the Invoice's Payable/Receivable Account. "Tax Period" is not a new
      concept — every Fiscal Period reference here IS the existing Financial Closing `FiscalPeriod`; closed
      periods are re-checked via the pre-existing `FiscalPeriodResolution.RequireOpenAsync` at both
      create/adjust and post time. Full REST surface (`TaxAccountMappingsController`/`TaxPostingsController`/
      `TaxSettlementsController`) with per-action permissions (`Finance.TaxPosting.*`/
      `Finance.TaxSettlement.*`/`Finance.TaxAccountMapping.*`) and company-ownership guards surfacing a
      cross-Company mismatch as 404 (no IDOR), mirroring `RevaluationRunCompanyGuard` exactly. 8 new views
      under `frontend/src/modules/finance/tax-posting/`. Finance module test suite 618 unit + 533 integration
      (+41/+13 from this feature, all passing, zero regressions in the 577/520 pre-existing Finance tests);
      `dotnet build ERP.slnx` 0 errors; frontend `npm run type-check`/`npm run build` both 0 errors. Known,
      accepted limitations: no Application-layer translated retry on the rare concurrent-duplicate-Post race
      (relies on the same raw-DB-exception-propagates approach `CreateRevaluationRunCommandHandler` already
      established, documented in `PostTaxPostingCommandHandler`); Tax Settlement's clearing-account design
      (one caller-supplied Account nets Input vs Output, rather than two separate configured payable/
      refundable clearing Accounts) is a reasonable default that may want product sign-off before go-live.
      **This closes Phase 7's Tax posting feature** — Financial Dashboard and Financial Reports remain for
      future Phase 7 sprints, not started in this pass.)
- [x] Financial Dashboard
- [ ] Financial Reports

Estimated Complexity

Extra Large (double-entry correctness, period closing, and multi-currency posting all require careful
domain modeling before any code)

Blocking Dependencies

Sales' Invoice Request (Phase 3.1) and Purchase's Receiving/Purchase Invoice (Phase 4) are hard
prerequisites for AR/AP to have real source documents to post from. Security Hardening (Phase 3.4) remains
an open blocker for Journal/Voucher/AP/AR specifically (see Prerequisites above) - not for Chart of
Accounts, which is already complete.

---

# Phase 8 - Manufacturing

Status

⬜ Not Started

Prerequisites

Phase 5 (Inventory - Material Issue/Production Receipt consume real stock), Phase 7 (Finance -
production cost posting)

Features

- [ ] BOM
- [ ] Routing
- [ ] Production Order
- [ ] MRP
- [ ] Work Center
- [ ] Machine
- [ ] Capacity
- [ ] Material Issue
- [ ] Production Receipt
- [ ] Scrap
- [ ] Rework
- [ ] Production Dashboard
- [ ] Quality (Inspection / Non-Conformance / CAPA)
- [ ] Maintenance

Estimated Complexity

Extra Large

Blocking Dependencies

Finance must exist for cost-of-production postings; Inventory full build-out must exist for material
consumption.

---

# Phase 9 - HR

Status

⬜ Not Started

Prerequisites

Phase 7 (Finance - Payroll posts to GL/AP); Organization (done - Department hierarchy already exists)

Features

- [ ] Employee
- [ ] Attendance
- [ ] Leave
- [ ] Payroll
- [ ] Performance
- [ ] Recruitment
- [ ] Training
- [ ] Organization Chart
- [ ] HR Dashboard

Estimated Complexity

Large

Blocking Dependencies

Payroll needs Finance's GL/AP for posting; otherwise largely independent of Sales/Purchase/Inventory.

---

# Phase 10 - CRM

Status

⬜ Not Started

Objective

Also implements Campaign, which module-boundary-standard.md assigns here (Sales' own Campaign line
item was correctly deferred to this phase, not skipped).

Prerequisites

Sales (done), Customer (done)

Features

- [ ] Lead
- [ ] Opportunity
- [ ] Activity
- [ ] Visit
- [ ] Contract
- [ ] Marketing Campaign
- [ ] CRM Dashboard

Estimated Complexity

Medium

Blocking Dependencies

None beyond existing Sales/Customer.

---

# Phase 11 - Analytics & AI

Status

⬜ Not Started

Objective

Value is proportional to transactional data volume already flowing through Finance/Manufacturing/HR/
CRM, so this phase correctly sits last.

Prerequisites

Phase 3.2 (Reporting Engine/Dashboard Framework - Analytics extends these, doesn't replace them);
ideally Phase 7/8/9/10 populated with real transactional volume to forecast/recommend against

Features

- [ ] BI Dashboard
- [ ] KPI
- [ ] Forecast
- [ ] Recommendation
- [ ] Knowledge Base
- [ ] Semantic Search
- [ ] AI Copilot
- [ ] OCR
- [ ] Document Analysis

Estimated Complexity

Extra Large (LLM Gateway/Vector Store are new infrastructure categories, not just another business
module)

Blocking Dependencies

Meaningful accuracy depends on data volume from Phases 7-10; scaffolding can start earlier but full
value is intentionally back-loaded.

---

# Outside the Critical Path

- Integration Hub / EDI / SAP-MES-WMS-CRM connectors: slot after Phase 11 or opportunistically
  alongside any phase once its module's Public API stabilizes; no phase blocks on it.
- Mobile App, Offline Mode (BACKLOG.md Low priority): revisit only after Phase 7 (Finance) is
  production-viable.

---

# Platform Modules

Status

🚧 In Progress

Modules

- [x] Shared Kernel
- [x] Building Blocks
- [x] Workflow
- [x] Notification
- [x] Rule Engine Foundation (completed 2026-07-12, backend-only - see src/Modules/Core/RuleEngine/README.md and CHANGELOG.md)

Pending (see Phase 3.2 and Phase 3.4 for sequencing)

- [x] Reporting Engine (Phase 3.2, completed 2026-07-12)
- [x] Dashboard Framework (Phase 3.2, completed 2026-07-12)
- [x] Import/Export Framework (Phase 3.2, completed 2026-07-12)
- [ ] Event Bus (Phase 3.4)
- [ ] Scheduler (Phase 3.4)
- [ ] Attachment / Document Storage (Phase 3.4)
- [x] Barcode Foundation (completed 2026-07-20, scheduled inside Phase 6's sprint sequence but built as a
      Platform capability module, `src/Modules/Core/Barcode` - see Phase 6 section below and
      `src/Modules/Core/Barcode/README.md`)
- [x] RF Device Foundation (completed 2026-07-20, scheduled inside Phase 6's sprint sequence but built as a
      Platform capability module, `src/Modules/Core/RfDevice` - see Phase 6 section below and
      `src/Modules/Core/RfDevice/README.md`)
- [ ] Integration Hub (outside critical path)

---

# Technical Debt

Current Items

- [x] Reporting Engine required before module reports (Phase 3.2) — closed 2026-07-12
- [x] Dashboard Framework required before dashboards (Phase 3.2) — closed 2026-07-12
- [x] Import/Export Framework required before module bulk import/export (Phase 3.2) — closed 2026-07-12
- [ ] Event Bus required before further cross-module event choreography at scale (Phase 3.4)
- [ ] No database has been migrated against a real SQL Server instance yet - only SQLite-backed
      integration tests (Phase 3.4 DevOps Baseline)
- [ ] No CI/CD, containerization, or deployment artifacts exist yet (Phase 3.4 DevOps Baseline)
- [ ] MFA, OIDC federation, rate limiting, CORS policy, and security headers are not implemented
      (Phase 3.4 Security Hardening)

---

# AI Instructions

Before implementation

1. Read this file.
2. Detect current phase.
3. Detect completed features.
4. Detect next unfinished feature.
5. Verify dependencies.
6. Continue implementation.
7. Update this file.

Never rebuild completed features.

Never skip dependencies.

Never remove completed progress.

Always update this document before stopping.

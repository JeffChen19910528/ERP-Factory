# Depreciation Management

Eleventh Phase 7 Finance sprint, immediately following Fixed Asset Management. **Depreciation owns the
calculation, schedule, and posting-history of an asset's cost consumption over time — it never updates
General Ledger directly.** Every accounting posting is created exclusively through Finance's own pre-existing
`CreateVoucherCommand`/`VoucherPostingService` pipeline — the identical "owns the document, never the
balance" boundary Voucher established and every subsequent Phase 7 sprint (AP, AR, Cash, Bank, Budget, Fixed
Asset) has reused unchanged. Financial Closing, Exchange Difference, Tax Posting, Financial Dashboard, and
Financial Reports remain separate, not-started, later Phase 7 sprints — this spec does not implement them.

## Business Goal

Give Finance a deterministic, auditable record of how much of each capitalized asset's cost has been
consumed as of any point in time, so that:

- Depreciation Expense is posted to the correct Fiscal Period through the same controlled Voucher/Journal
  pipeline as every other Finance transaction, never as an ad hoc manual Journal Entry.
- Net Book Value (Capitalized Cost − Accumulated Depreciation) is always derivable and reconciles exactly
  against what has actually been posted — never a number invented independently of the posting history.
- A Depreciation Run can be safely re-executed without ever double-posting the same Asset/Period.
- Fixed Asset's own Disposal posting (which today, per `FixedAssetManagement.md`'s own documented Risk,
  treats the full `CapitalizedCost` as book value because no Accumulated Depreciation exists) can finally net
  against real Accumulated Depreciation, closing that sprint's own flagged gap.
- Historical, already-posted depreciation is never silently recalculated — a correction is always an explicit,
  visible Adjustment or Reversal, never an overwrite.

## Actors

- **Finance Manager / Depreciation Officer** — defines Depreciation Methods (or accepts the platform-supplied
  set), creates/edits a Depreciation Schedule for an In-Service Asset, executes/previews Depreciation Runs,
  records Adjustments, initiates Reversals.
- **Approver** (Workflow-module role, configurable) — approves a Depreciation Run's posting and a Reversal,
  mirroring Voucher/AP/AR/Fixed Asset's own approval pattern, for the same reason a real-money posting event
  warrants review.
- **Auditor** — reads Depreciation History/Schedule/Run records; never mutates.
- **System** — `DepreciationCalculationService`/`DepreciationPostingService`/`VoucherPostingService` create
  the accounting Voucher once a Run's approval is Approved.

## Preconditions

- Fixed Asset Management is already complete (confirmed live: `FixedAsset`/`AssetCategory` aggregates,
  `AssetCategory.AccumulatedDepreciationAccountId`/`DepreciationExpenseAccountId`/`DefaultUsefulLifeMonths`
  declared-only extension fields from that sprint — see `src/Modules/Finance/README.md`'s "Fixed Asset
  Management" section). Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts
  Receivable, Cash, Bank, and Budget are already complete.
- The `FixedAsset` to be depreciated must be `InService` (Capitalized) — a `Draft`/`Acquired` Asset has no
  posted cost to depreciate; a `Disposed`/`Retired` Asset's depreciation history is frozen (Business Rule 9).
- `AssetCategory.AccumulatedDepreciationAccountId`/`DepreciationExpenseAccountId` must both be set,
  `Active`/`IsPostingAllowed` (re-validated at posting time, the same re-validation `FixedAssetPostingService`
  already performs on `AssetAccountId`) — a Category created before this sprint with either left null cannot
  have any of its Assets scheduled for Depreciation until amended (`DEPRECIATION_ACCOUNTS_NOT_CONFIGURED`).
- An `Open` `FiscalPeriod` must exist for the Run's own posting date, reusing `FiscalPeriodResolution
  .RequireOpenAsync` unchanged.

## Domain Model — Aggregates

Depreciation is entirely additive — it introduces two new, Depreciation-owned aggregates inside the same
`ERP.Modules.Finance.*` projects and **does not modify the `FixedAsset` or `AssetCategory` tables/aggregates
at all** (the one exception, `FixedAssetPostingService.PostDisposalAsync`'s Application-layer enhancement to
query Accumulated Depreciation before computing Gain/Loss, is additive code inside an existing method, not a
schema or aggregate change — see Integration Points). This keeps "Do not rebuild Fixed Asset" literal: no
existing Fixed Asset column changes meaning, no existing Fixed Asset test's fixture data changes shape.

### `DepreciationSchedule` (Company-owned, header + owned `DepreciationSchedulePeriod[]`)

The asset's own depreciation configuration plus every calculated period — "Depreciation Schedule represents
calculated periods" per this sprint's own instruction.

- `FixedAssetId` (one active Schedule per Asset — `DEPRECIATION_SCHEDULE_ALREADY_EXISTS` on a second Create
  attempt while one is `Active`; a superseding Schedule is created only via `Reversal` of the current one,
  never a second concurrent Schedule)
- `AssetCategoryId` (loose reference, same-module read, for the two posting Accounts and default Useful Life)
- `Method` (`StraightLine` / `DecliningBalance` / `DoubleDecliningBalance` / `UnitsOfProduction`)
- `DepreciableBase` (snapshotted at Create from the Asset's own `CapitalizedCostAsPosted` — immutable
  thereafter; depreciating a still-un-Capitalized Asset is rejected, `FIXED_ASSET_NOT_CAPITALIZED`)
- `ResidualValue` (≥ 0, < `DepreciableBase` — `DEPRECIATION_RESIDUAL_VALUE_INVALID`)
- `UsefulLifeMonths` (required for `StraightLine`/`DecliningBalance`/`DoubleDecliningBalance`, defaults from
  `AssetCategory.DefaultUsefulLifeMonths` when the caller omits it and the Category has one set, otherwise
  required explicitly — `DEPRECIATION_USEFUL_LIFE_REQUIRED`)
- `DepreciationRate` (required only for `DecliningBalance` — a caller-supplied annual percentage; for
  `DoubleDecliningBalance` it is always `2 / UsefulLifeYears` and any caller-supplied value is rejected,
  `DEPRECIATION_RATE_NOT_ALLOWED_FOR_DDB`, since the method's own definition fixes it)
- `TotalProductionUnits` (required only for `UnitsOfProduction` — the denominator every period's own
  `ActualUnitsProduced` numerator is divided against; `DEPRECIATION_TOTAL_UNITS_REQUIRED`)
- `DepreciationStartDate` (required — the date depreciation begins accruing; must be on/after the Asset's own
  Capitalization date, `DEPRECIATION_START_BEFORE_CAPITALIZATION`)
- `DepreciationEndDate` (computed for time-based methods from `DepreciationStartDate + UsefulLifeMonths`,
  stored for query convenience — the one "duplicated derived value" this spec deliberately persists, justified
  by "required for audit/history/performance" per this sprint's own accounting rule: every Run/Schedule query
  needs it and recomputing it from `UsefulLifeMonths` on every read is wasted work for a value that cannot
  change after Create; nullable/absent for `UnitsOfProduction`, whose end is production-driven, not date-driven)
- `Frequency` (`Monthly` / `Quarterly` / `Annually` — how often a period is generated/posted)
- `Status` (`Active` → `FullyDepreciated` (terminal, reached when Accumulated Depreciation = Depreciable
  Base − Residual Value) / `Superseded` (terminal, set by Reversal) / `Suspended` (reversible, set when the
  Asset is Disposed/Retired — see Business Rule 9))
- `AccumulatedDepreciation` (computed property, never stored: `Periods.Where(Posted).Sum(Amount)` — "do not
  persist duplicated derived values" applied literally to the one value that is trivially and cheaply
  re-summed from a handful of owned rows on every read, unlike `DepreciationEndDate` above)
- `NetBookValue` (computed property: `DepreciableBase − AccumulatedDepreciation`)

Owned collection `DepreciationSchedulePeriod[]` (append-only in the sense that a `Posted` row is never
edited or deleted — see Business Rule 5):

- `PeriodNumber` (sequential within the Schedule)
- `FiscalPeriodId` (the Finance `FiscalPeriod` this row posts into — resolved at generation time, re-checked
  `Open` at posting time)
- `PeriodStartDate` / `PeriodEndDate`
- `DepreciationAmount` (the calculated amount for this period alone — never negative, never exceeding the
  remaining Depreciable Base, Business Rule 6)
- `AccumulatedDepreciationAsOf` (running total through this period — a per-row snapshot, justified the same
  "performance" reason as `DepreciationEndDate`, since a Schedule detail view renders every period's own
  running total without re-summing on every row)
- `NetBookValueAsOf` (`DepreciableBase − AccumulatedDepreciationAsOf`)
- `ActualUnitsProduced` (nullable, `UnitsOfProduction` only — recorded at Run time, not at Schedule-generation
  time, since production is not known in advance; a time-based Schedule's periods are fully calculated at
  generation time, a Units-of-Production Schedule's periods are placeholders until each Run supplies the
  actual figure)
- `Status` (`Scheduled` → `Posted` → `Reversed`; `Posted` → `Adjusted` (a following row corrects it, see
  Business Rule 5/8))
- `DepreciationRunId` (nullable — set once `Posted`, the only balance-affecting reference this row stores)
- `VoucherId` (nullable — set once `Posted`, mirrors `FixedAsset.CapitalizationVoucherId`'s own "reference
  only, never a balance mutation" convention)

### `DepreciationRun` (Company-owned, header + owned `DepreciationRunLine[]`)

One execution of depreciation processing — "Depreciation Run represents an execution of depreciation
processing" per this sprint's own instruction. Mirrors `Voucher`'s own approvable-document shape.

- `RunNumber` (system-generated, `DEP-{Year}-{Sequence:D6}`, mirroring `IAssetNumberGenerator`'s exact
  pattern via a new `IDepreciationRunNumberGenerator`)
- `FiscalPeriodId` (must be `Open` at Create — `FiscalPeriodResolution.RequireOpenAsync`, reused unchanged)
- `RunDate`
- `Scope` (`AllEligibleAssets` / a caller-supplied `AssetCategoryId` filter / a caller-supplied explicit
  `FixedAssetId[]` list — three mutually exclusive scoping modes)
- `Status` (`Draft` (a Preview was computed, nothing posted yet) → `PendingApproval` → `Posted`/`Rejected`;
  `Posted` → `Reversed`)
- `WorkflowInstanceId` (nullable)
- `RejectionReason` (nullable)

Owned collection `DepreciationRunLine[]` (one row per Asset the Run's Scope touched, snapshotting the
outcome — never recomputed after the Run completes, "preserve historical depreciation schedules and posted
results"):

- `FixedAssetId` / `DepreciationScheduleId` / `DepreciationSchedulePeriodId` (nullable until Posted)
- `DepreciationAmount` (copied from the calculation at Preview/Draft time, immutable thereafter)
- `Outcome` (`Eligible` → `Posted` / `Skipped` (with a `SkipReason` — Business Rule 3's "already depreciated
  this period", a Suspended/FullyDepreciated Schedule, or a missing/inactive posting Account) / `Failed`
  (with a `FailureReason` — e.g. the resolved `FiscalPeriod` closed between Preview and Post))
- `VoucherId` (nullable — set only for a `Posted` line; **every `Posted` line of one Run shares exactly one
  Voucher** — the Run posts one consolidated multi-line Voucher across every eligible Asset in scope, not one
  Voucher per Asset, the natural "batch" shape a Depreciation Run has that Fixed Asset's own per-Asset
  Capitalization/Disposal never needed)

`DepreciationSchedule`/`DepreciationRun` each raise one domain event per transition
(`DepreciationScheduleCreated`, `DepreciationSchedulePeriodPosted`, `DepreciationScheduleSuspended`/
`Resumed`, `DepreciationScheduleFullyDepreciated`, `DepreciationScheduleSuperseded`,
`DepreciationRunPreviewed`, `DepreciationRunSubmitted`, `DepreciationRunPosted`, `DepreciationRunRejected`,
`DepreciationRunReversed`) — mirrors every other Finance aggregate's own one-event-per-transition convention.

**Depreciation Adjustment** is not a third aggregate — it is `CreateDepreciationAdjustmentCommand`, an
Application-layer command that creates one new `DepreciationSchedulePeriod` row (`Status = Scheduled`, a
caller-supplied amount and reason, `PeriodNumber` continuing the sequence) which then flows through the
*exact same* Run/Post pipeline as an ordinary calculated period — an Adjustment is simply a period whose
`DepreciationAmount` was manually overridden rather than formula-derived, never a parallel posting mechanism.

**Depreciation Method** is not a fourth aggregate either — `Method` is a `DepreciationSchedule` field (an
enum), not master data with its own lifecycle; the sprint's "Depreciation Method Management" frontend
requirement is a read-only reference screen listing the four supported enum values and their required/
optional parameters (mirrors how `Voucher.VoucherType`/`Budget.Scenario` are enums, not aggregates, exposed
to the frontend via a static metadata endpoint, not a CRUD screen).

## Calculation Engine

A pure, stateless, deterministic function per Method — "the calculation engine should be deterministic and
testable independently of persistence" — implemented as `DepreciationCalculationService`, taking only
primitive inputs (`DepreciableBase`, `ResidualValue`, `UsefulLifeMonths`/`DepreciationRate`/
`TotalProductionUnits`, `PeriodIndex`, `ActualUnitsProduced` where applicable) and returning a decimal amount,
with zero repository/database access — callable identically from a Preview, a real Run, and a unit test.

- **Straight-Line**: `(DepreciableBase − ResidualValue) / TotalPeriods`, flat every period,
  `TotalPeriods = UsefulLifeMonths / MonthsPerPeriod(Frequency)`.
- **Declining Balance**: `NetBookValueAtPeriodStart × DepreciationRate`, capped so `AccumulatedDepreciation`
  never exceeds `DepreciableBase − ResidualValue` — the last period is a plug (`RemainingDepreciableAmount`)
  rather than the raw formula result, so the schedule always terminates exactly at Residual Value, never
  asymptotically approaching it forever (a standard, necessary deviation from the pure formula).
- **Double Declining Balance**: identical mechanics to Declining Balance with `DepreciationRate` fixed at
  `2 / UsefulLifeYears`, per CLAUDE.md's own explicit naming of it as a distinct, required method.
- **Units of Production**: `(DepreciableBase − ResidualValue) × (ActualUnitsProduced / TotalProductionUnits)`
  for the period being posted — the only Method whose per-period amount is not knowable until Run time, since
  `ActualUnitsProduced` is an operational fact supplied at posting, not a schedule-generation-time constant.

**Rounding**: every computed amount is rounded to the Account's own posting precision (2 decimal places,
matching every other Voucher-posting amount in this module — `MidpointRounding.AwayFromZero`, matching
`decimal(18,4)` storage but 2-decimal display/posting convention already used elsewhere in Finance); the
final period of a time-based Schedule always posts the exact remainder needed to reach
`DepreciableBase − ResidualValue`, absorbing any accumulated rounding drift there rather than leaving a
residual fractional cent unaccounted for at the end of the asset's life.

**Partial periods**: a `DepreciationStartDate` that falls mid-period prorates that first period's amount by
the fraction of the period elapsed (days-in-period basis); a Schedule reaching its `DepreciationEndDate`
mid-period similarly prorates the final period.

## Lifecycle

```
DepreciationSchedule: Active → FullyDepreciated (terminal)
                          ↓  ↑
                      Suspended (Disposal/Retirement) → Resumed (never happens automatically - a
                                                          Disposed/Retired Asset is terminal itself)
                       Active → Superseded (terminal, via Reversal of a Posted period)

DepreciationRun: Draft (Preview) → PendingApproval → Posted → Reversed
                              ↘ Rejected
```

- **Create Schedule** (`Active`) — for an `InService` Asset with no existing `Active` Schedule; generates
  every `DepreciationSchedulePeriod` up front for time-based Methods (`Scheduled`, amounts pre-calculated),
  or a single open-ended placeholder cadence for `UnitsOfProduction` (periods materialize as the Run supplies
  actuals).
- **Preview a Run** (`Draft`) — `PreviewDepreciationRunCommand` computes, for every eligible Asset in Scope,
  what *would* post (Eligible/Skipped with reason) **without persisting a Voucher or advancing any Schedule
  Period's own Status** — read-only against the calculation engine, safe to call repeatedly.
- **Submit a Run** (`Draft` → `PendingApproval`) — starts a Workflow approval instance,
  `documentType = "Finance.DepreciationRun"`, mirroring Fixed Asset Capitalization's own Submit shape.
- **Post** (`PendingApproval` → `Posted`, only ever via `DepreciationRunWorkflowOutcomeHandler` on a final
  Approval) — `DepreciationPostingService` builds one consolidated `VoucherLineRequest[]` (one Debit line per
  distinct Depreciation Expense Account touched, one Credit line per distinct Accumulated Depreciation
  Account touched, amounts summed per Account when multiple Assets in the Run share a Category — never one
  line pair per Asset, keeping the Voucher's own line count proportional to distinct Accounts, not distinct
  Assets) through the pre-existing `CreateVoucherCommand`(`VoucherType.Journal`,
  `VoucherNumber = "DEP-" + RunNumber`)/`VoucherPostingService.PostAsync`, then marks every `Eligible` line's
  own `DepreciationSchedulePeriod` `Posted` with the shared `VoucherId`/`DepreciationRunId`. A Rejected
  outcome leaves the Run `Rejected` and every Schedule Period untouched (`Scheduled`), re-Previewable/
  re-Submittable from a fresh Run.
- **Reverse** (`Posted` → `Reversed`, `DepreciationSchedulePeriod.Posted` → `Reversed`) — creates a real
  accounting reversal through the pre-existing `ReverseVoucherCommand` (General Ledger's own reversal
  mechanism, unchanged), never a silent status flip with no accounting consequence — "Reversal must create an
  explicit accounting reversal through the existing Finance mechanism." The reversed period's own Schedule
  recomputes `AccumulatedDepreciation` (a pure re-sum over `Posted`-status periods, per the computed-property
  design above) automatically; the Schedule's own `Status` reverts from `FullyDepreciated` to `Active` if the
  reversal drops it below full depreciation.
- **Disposal/Retirement suspension** — `FixedAssetDisposalWorkflowOutcomeHandler`'s existing final-Approval
  branch (Fixed Asset's own code, additively touched — see Integration Points) calls a new
  `DepreciationScheduleSuspensionService.SuspendForAssetAsync(assetId)` immediately after `Dispose()`/
  `Retire()` succeeds, moving that Asset's `Active` Schedule to `Suspended` — "Disposed/Retired assets cannot
  receive normal future depreciation" (Business Rule 9). A `Suspended` Schedule is excluded from every future
  Run's eligibility scan, but its already-`Posted` periods remain untouched, fully queryable history.

## Business Rules

1. **Determinism**: `DepreciationCalculationService`'s output for a given `(Method, DepreciableBase,
   ResidualValue, UsefulLifeMonths/Rate/TotalUnits, PeriodIndex, ActualUnits)` tuple is always identical,
   with no hidden dependency on wall-clock time, random state, or database round-trips
   (`DEPRECIATION_CALCULATION_NOT_DETERMINISTIC` is not a runtime error — it is a design constraint enforced
   by the service's own signature and covered by repeatability unit tests).
2. **Idempotency**: Posting the same `DepreciationRun` twice (e.g. a retried HTTP call) has no additional
   effect the second time — `Post` is a Domain guard on `DepreciationRun.Status != PendingApproval`, and
   `VoucherPostingService.PostAsync` itself is already idempotent-safe per its own existing contract.
3. **No double depreciation**: a unique constraint on `(FixedAssetId, FiscalPeriodId)` across every `Posted`
   `DepreciationSchedulePeriod` for the same Schedule prevents two different Runs from ever posting the same
   Asset/Period combination (`DEPRECIATION_PERIOD_ALREADY_POSTED`) — enforced at the repository/database
   level, not merely by application-layer scope-checking, since two concurrent Runs must not both succeed.
4. **Closed periods reject postings**: identical to every other Finance posting feature —
   `FiscalPeriodResolution.RequireOpenAsync` re-checked at Post time, not just at Submit time (the Period may
   have closed in between).
5. **Posted is immutable except through Reversal/Adjustment**: no command edits a `Posted`
   `DepreciationSchedulePeriod`'s own `DepreciationAmount`/`Status` in place
   (`DEPRECIATION_PERIOD_POSTED_IMMUTABLE`) — a correction is always a new Adjustment period (increases/
   decreases future Accumulated Depreciation going forward) or a full Reversal (undoes that specific period).
6. **Cannot exceed depreciable base**: `Sum(all Posted + this new period's DepreciationAmount) <=
   DepreciableBase − ResidualValue` (`DEPRECIATION_EXCEEDS_DEPRECIABLE_BASE`) — enforced both at Schedule
   generation time (the calculation engine's own capping behavior, see Calculation Engine) and again
   defensively at Post time before the Voucher is created.
7. **Residual Value respected**: `NetBookValue` never drops below `ResidualValue` under normal depreciation
   (only a Disposal, a separate Fixed Asset lifecycle event, removes the Asset from the books entirely).
8. **Disposed/Retired assets excluded from future normal depreciation**: a `Suspended` Schedule (Business
   Rule per Lifecycle above) is never eligible for a future Run's Scope; its history remains fully queryable.
9. **Company isolation** (`EnsureBelongsToCompany`) applied on every caller-suppliable-id load path
   (`DepreciationScheduleId`, `DepreciationRunId`, `FixedAssetId` when used as a query filter) — the same
   IDOR guard every prior Finance aggregate applies.
10. **No second accounting engine**: Depreciation never calls `CreateJournalEntryCommand`/
    `PostJournalEntryCommand` or writes to `LedgerBalance` anywhere — only ever `CreateVoucherCommand`/
    `VoucherPostingService.PostAsync`/`ReverseVoucherCommand`, verified by direct grep in this sprint's own
    security review, the same check every prior Phase 7 sprint's write-up records.
11. A `DepreciationSchedule` may only be created for an Asset whose `AssetCategory` has both
    `AccumulatedDepreciationAccountId` and `DepreciationExpenseAccountId` set and currently
    `Active`/`IsPostingAllowed` (`DEPRECIATION_ACCOUNTS_NOT_CONFIGURED`), re-validated again at Post time.

## Integration Points

- **Fixed Asset Disposal netting (the documented gap this sprint closes)**: `FixedAssetPostingService
  .PostDisposalAsync` (`src/Modules/Finance/ERP.Modules.Finance.Application/FixedAssets/Services/
  FixedAssetPostingService.cs`) is additively enhanced to call a new, Depreciation-owned
  `IAccumulatedDepreciationQuery.GetAsOfAsync(fixedAssetId, asOfDate)` (a thin, same-module, same-schema
  read — not an HTTP hop, exactly like this method already reads `ISupplierInvoiceRepository` directly) and
  use `bookValue = CapitalizedCostAsPosted − AccumulatedDepreciation` instead of full `CapitalizedCostAsPosted`
  when computing Gain/Loss, and adds a third Debit line (`AccumulatedDepreciationAccountId`,
  `AccumulatedDepreciation`) removing the accumulated depreciation from the books alongside the existing
  Credit-the-Asset-Account line — the standard disposal accounting shape (remove both Cost and Accumulated
  Depreciation, recognize Gain/Loss on the net). An Asset with no Depreciation Schedule at all (never
  configured for depreciation) computes `AccumulatedDepreciation = 0`, falling back to today's exact existing
  behavior — **fully backward compatible with every already-shipped Fixed Asset Disposal test**.
- Chart of Accounts (`Account`, same-module) — Depreciation Expense/Accumulated Depreciation control accounts,
  sourced from `AssetCategory`, never re-entered on the Schedule itself.
- General Ledger / Journal / Voucher (same-module) — `CreateVoucherCommand`/`ReverseVoucherCommand`/
  `VoucherPostingService`/`FiscalPeriodResolution`, the exclusive posting path.
- Workflow (Finance's own pre-existing `IWorkflowService`/`HttpWorkflowService`, reused unchanged) — Run
  approval.
- Attachment (frontend-only, `AttachmentPanel.vue`, zero backend dependency, reused unchanged) — supporting
  documentation for a manual Adjustment.
- Audit (`IAuditableCommand`, reused unchanged).
- Notification — a Run reaching `Posted`/`Rejected` notifies the Depreciation Officer who Submitted it,
  reusing the existing cross-module `NotificationRequested` event contract, the same shape Purchase Request's
  own Approve/Reject notification already established.
- Currency — `VoucherLineRequest`'s existing `CurrencyId` parameter, sourced from the Asset's own `CurrencyId`
  unchanged, no new currency-conversion logic.

## Constraints

- No new shared library/project reference — Depreciation is a new sibling area inside the existing
  `ERP.Modules.Finance.*` projects (`Domain/Depreciation/`, mirroring `Domain/FixedAssets/`'s own placement),
  reusing `Account`/`FixedAsset`/`AssetCategory`/`CreateVoucherCommand`/`ReverseVoucherCommand`/
  `VoucherPostingService`/`FiscalPeriodResolution` same-module with no HTTP hop.
- No Financial Closing interaction, no Exchange Difference/Tax Posting, no Depreciation-specific Dashboard/
  Report page beyond the History/Status views this sprint's own frontend scope lists — all explicitly out of
  scope per this sprint's instructions.
- No hard delete anywhere — every row this sprint creates is either immutable-once-posted or reversible via
  an explicit, auditable Reversal.
- `FixedAsset`/`AssetCategory` tables are not altered by this sprint's own migration (only new tables) —
  the Disposal-netting enhancement is Application-layer code only.

## Risk

- **Declining Balance's terminal-period plug** (Calculation Engine) could read as a formula deviation to an
  auditor expecting the pure geometric result every period — mitigated by documenting it explicitly here and
  in the aggregate's own class documentation, the same transparency Fixed Asset's own "book-value
  simplification" risk already used successfully.
- **Units of Production periods are not fully pre-calculated at Schedule-Create time** (unlike the three
  time-based Methods) — a Schedule detail view must clearly distinguish "placeholder, awaiting actuals" rows
  from "calculated" rows; documented, not hidden.
- **Consolidated multi-Asset Voucher per Run** means a single Account-level posting error (e.g. a Category's
  Accumulated Depreciation Account was deactivated mid-Run) fails the *entire* Run's Voucher, not just the
  one Asset — mitigated by Preview surfacing exactly which Assets would be `Skipped`/`Failed` before any
  Submit, and by each `DepreciationRunLine`'s own per-Asset `Outcome` recording precisely what happened even
  when the whole Voucher-create call itself fails (the Run transitions to a state exposing partial failure
  detail, never a silent all-or-nothing black box).
- **Reversal recomputing `AccumulatedDepreciation` as a computed property** means reversing a *non-final*
  Posted period (not the most recent one) leaves the Schedule's own running Status/eligibility in a state a
  human must review before the next Run — documented as an edge case (see below), not silently auto-corrected
  by re-sequencing every later period.

## Acceptance Criteria

1. **Given** an `InService` Asset whose Category has both Depreciation Accounts configured, **when** a
   Depreciation Officer creates a Straight-Line `DepreciationSchedule` with a 36-month Useful Life and zero
   Residual Value, **then** exactly 36 `DepreciationSchedulePeriod` rows are generated, each with an equal
   `DepreciationAmount` (the final period absorbing any rounding remainder), summing exactly to
   `DepreciableBase`.
2. **Given** that Schedule, **when** a Depreciation Run is Previewed for the first eligible Period,
   **then** the Preview reports the Asset `Eligible` with the correct amount and **no** Voucher/
   `DepreciationSchedulePeriod.Status` change occurs.
3. **Given** the same Run is then Submitted and its Workflow approval reaches a final Approved outcome,
   **then** the targeted `DepreciationSchedulePeriod` becomes `Posted`, a real `Voucher`/`JournalEntry`/
   `LedgerBalance` movement exists (Debit Depreciation Expense / Credit Accumulated Depreciation for the
   period amount), confirmed by an end-to-end integration test mirroring
   `FixedAssetCapitalizationPipelineEndToEndTests`.
4. **Given** that same Period is targeted by a second, independent Run attempting to post it again,
   **then** the second Run's own line for that Asset/Period is `Skipped` with reason
   `DEPRECIATION_PERIOD_ALREADY_POSTED` — no duplicate posting, no duplicate Voucher line (Idempotency/
   No-double-depreciation, directly testable).
5. **Given** a Posted Period, **when** `ReverseDepreciationPeriodCommand` is called, **then** a real Voucher
   reversal is created through `ReverseVoucherCommand`, the Period becomes `Reversed`, and the Schedule's own
   computed `AccumulatedDepreciation` drops by that amount immediately (no separate recompute step needed).
6. **Given** an `InService` Asset with an `Active` Schedule, **when** that Asset is Disposed with
   `AccumulatedDepreciation > 0` already Posted, **then** the Disposal Voucher's Gain/Loss is computed against
   net book value (`CapitalizedCostAsPosted − AccumulatedDepreciation`), not full cost, and a third Voucher
   line removes the Accumulated Depreciation balance — confirmed by an integration test extending (not
   replacing) `FixedAssetDisposalPipelineEndToEndTests`' own existing Gain/Loss assertions.
7. **Given** two different Companies, **when** either attempts to load, Post, or Reverse a
   `DepreciationSchedule`/`DepreciationRun` belonging to the other Company by id, **then** the request is
   rejected by `EnsureBelongsToCompany` (IDOR regression test, mirroring every prior Finance aggregate's own
   `CompanyGuardTests`).
8. **Given** a Schedule whose Accumulated Depreciation has reached `DepreciableBase − ResidualValue`,
   **when** a further Run targets that Asset, **then** it is `Skipped` with reason "fully depreciated," and
   the Schedule's own `Status` reads `FullyDepreciated`.
9. **Given** a full solution test run, **then** zero references to `LedgerBalance`/`CreateJournalEntryCommand`/
   `PostJournalEntryCommand` exist anywhere under the new `Depreciation/` folders (confirmed by direct grep in
   the sprint's own security review, the same check every prior Phase 7 sprint's write-up records).

## Edge Cases

- **Partial first period**: `DepreciationStartDate` mid-month with `Frequency = Monthly` prorates that first
  period's amount by days-elapsed/days-in-period; the Schedule's remaining periods are full periods, and the
  *final* period absorbs the remainder so the total still sums exactly to `DepreciableBase − ResidualValue`.
- **Zero/negative validation**: `ResidualValue < 0`, `ResidualValue >= DepreciableBase`, `UsefulLifeMonths <=
  0`, `DepreciationRate <= 0` (for Declining Balance), `TotalProductionUnits <= 0` (for Units of Production)
  are all rejected at Schedule-Create time with distinct error codes, never silently clamped.
- **Fully depreciated asset**: once `AccumulatedDepreciation = DepreciableBase − ResidualValue`, every
  subsequent Run Skips that Asset (Acceptance Criterion 8) rather than posting a zero-amount line — a
  zero-amount Voucher line is never created.
- **Disposed/Retired asset with an in-flight (`Draft`/`PendingApproval`) Run**: if an Asset is Disposed
  between a Run's Preview and its Post, the affected line is `Failed` at Post time
  (`FIXED_ASSET_NOT_IN_SERVICE`), not silently skipped or force-posted — the whole Run's remaining eligible
  lines still post normally (per-Asset failure isolation, see Risk above).
- **Reversing a non-final Posted period**: permitted (Business Rule 5 allows Reversal of any Posted period,
  not only the most recent), but the Schedule surfaces a "history has a gap" indicator on read rather than
  silently renumbering or re-dating later periods — a human decides whether a follow-up Adjustment is needed.
- **Declining Balance/Double Declining Balance mathematically never reaching exactly Residual Value**: the
  capped final-period plug (Calculation Engine) guarantees termination at exactly
  `DepreciableBase − ResidualValue` by the Schedule's own last generated period, never an infinite tail of
  shrinking amounts.
- **`AssetCategory`'s Depreciation Accounts deactivated after Schedules already reference it**: existing
  `Posted` periods are unaffected (they already posted); any future Run against that Category's Assets fails
  cleanly at Post time (Business Rule 11's re-validation) with the Asset(s) `Failed`, not silently skipped
  without explanation.
- **Units of Production with zero `ActualUnitsProduced` supplied for a period**: valid — posts a zero-amount
  line only if the caller explicitly confirms it (otherwise the line is `Skipped`, "no production reported"),
  since a legitimate idle period exists (e.g. a machine offline for maintenance) and must not be conflated
  with a data-entry omission.

## Known Limitations (found by security review, 2026-08-28, accepted rather than fixed this sprint)

- **Cross-transaction concurrent-Run race remains possible.** `DepreciationRunWorkflowOutcomeHandler` checks
  each targeted `DepreciationSchedulePeriod`'s own `Status` before building any Voucher line, which closes the
  single-process/single-call double-posting bug this sprint's own QA pass found and this fix corrected. A
  genuine database-level unique index (`UX_DepreciationSchedulePeriod_Schedule_FiscalPeriod_Posted`, filtered
  to Posted/Adjusted rows) now also exists to reject a second Posted/Adjusted row for the same
  `(DepreciationScheduleId, FiscalPeriodId)` pair. What remains unresolved: `DepreciationPostingService
  .PostAsync` (via `CreateVoucherCommand`/`VoucherPostingService.PostAsync`) commits its own
  `SaveChangesAsync` in a separate transaction from the outer handler's final `MarkPeriodPosted`/
  `unitOfWork.SaveChangesAsync()` — two fully concurrent Runs, each in its own `DbContext`, could both read the
  Period as `Scheduled` before either commits, and both would then independently create and Post a real
  Voucher; the new unique index would reject the *second* Period-row update at that point, but the second
  Voucher itself would already be committed with no automatic compensating reversal. This is the same
  transactional-boundary shape every other Phase 7 posting-through-Voucher sprint (AP, AR, Cash, Bank, Budget,
  Fixed Asset) already shares — closing it fully requires restructuring the shared Voucher-posting transaction
  boundary those sprints all depend on, out of proportion for this sprint alone per CLAUDE.md's own "do not
  refactor unrelated completed modules" instruction. Tracked as a platform-wide concern, not swept under the
  rug: a real, unhandled `DbUpdateConcurrencyException` from this race would also currently surface as an
  unmapped 500 (see next bullet), not a clean error.
- **`DbUpdateConcurrencyException` is not translated anywhere in `FinanceUnitOfWork`.** A genuine `RowVersion`
  conflict (from the race above, or any other concurrent write to the same Finance aggregate) surfaces as a
  raw, unmapped `DbUpdateConcurrencyException` rather than the existing `ConcurrencyConflictException`
  `ExceptionHandlingMiddleware` already knows how to map to a clean 409. Pre-existing across the entire
  Finance module, not introduced by this sprint — flagged here because Depreciation's own concurrent-Run
  scenario is the first place in this module a real trigger for it was concretely identified.

## Out of Scope (this sprint)

Depreciation Method as configurable master data (it remains a fixed enum, not an editable aggregate),
Financial Closing integration, Exchange Difference, Tax Posting, a dedicated Financial Dashboard/Reports
page beyond this sprint's own History/Status views, multi-currency depreciation conversion, tax-basis
(as opposed to book-basis) parallel depreciation books. Each is either a separate, already-listed future
Phase 7 sprint, or an explicitly-flagged extension deliberately not built this pass.

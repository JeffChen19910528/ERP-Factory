# Financial Closing

Twelfth Phase 7 Finance sprint, immediately following Depreciation Management. **Financial Closing is a
control/orchestration capability, never a second accounting engine** — it never creates a Journal Entry,
never touches `LedgerBalance`, never duplicates Fiscal Year/Fiscal Period master data. It orchestrates and
audits transitions that already exist (`FiscalYear.CloseFiscalPeriod`/`LockFiscalPeriod`/`ReopenFiscalPeriod`/
`PrepareClosing`, `CashPeriodClosing`, `BankPeriodClosing`), adds the one true Year-End "Closed" terminal
state and its Reopen path that General Ledger's own spec explicitly deferred, and closes two real,
already-documented gaps: (1) a structured Closing Checklist/Readiness report across every already-shipped
Finance sub-feature, with Workflow-backed approval and an explicit audit trail, where today Close/Lock/Reopen
are direct, ungated Finance Manager actions with no readiness check at all; (2) `CashPeriodClosing`/
`BankPeriodClosing`'s own documented "a future sprint enforcing it against new Cash Transaction Create is a
deliberately deferred enhancement" — this sprint closes that. Exchange Difference, Tax Posting, Financial
Dashboard, and Financial Reports remain separate, not-started, later Phase 7 sprints.

## Business Goal

Give Finance an enterprise-grade, auditable Period/Year closing process that:

- Prevents unauthorized accounting changes after a period is closed, while never becoming a second place
  postings are validated (the existing `FiscalPeriodResolution.RequireOpenAsync` check every Finance
  posting command already calls remains the *only* enforcement point for Journal Entry/Voucher/AP/AR/Budget/
  Fixed Asset/Depreciation postings — Financial Closing changes `FiscalPeriod.Status`, it does not duplicate
  the check against it).
- Surfaces, before a Close is even attempted, exactly which already-shipped Finance capability has an
  outstanding item blocking it (a Draft Voucher, a PendingApproval Supplier Invoice, an incomplete Cash/Bank
  Reconciliation, an unposted Depreciation Run, a pending Fixed Asset Capitalization/Disposal) — never a
  silent failure or a post-hoc discovery after the period is already closed.
- Makes Close/Lock a reviewed, approved, and permanently auditable event (Operator, Timestamp, Reason,
  Approval), not merely a permission-gated Finance Manager button click as it is today.
- Allows a genuinely exceptional Reopen (of a Period or, newly, a Fiscal Year) only through an explicit,
  separately authorized, fully audited path — never a silent reversal of the Close decision.
- Finally lets `CashPeriodClosing`/`BankPeriodClosing`'s own existence actually mean something: a new Cash/
  Bank Transaction dated into an already-closed (Account, Period) pair is rejected, closing the one
  documented gap Cash Management's own spec left open.

## Actors

- **Finance Manager / Closing Officer** — runs Closing Readiness, submits a Period/Year Closing for approval,
  executes Reopen requests.
- **Approver** (Workflow-module role, configurable) — approves Period Closing, Year-End Closing, and every
  Reopen — a strictly more sensitive action than Voucher/AP/AR's own approval, since it changes what an
  entire Company can post into, not one document.
- **Auditor** — reads Closing History/Checklist/Exceptions; never mutates.
- **System** — the Closing Readiness Service (queries every already-shipped Finance sub-feature's own
  same-module repository, no HTTP hop, no shared database access beyond what already exists inside this one
  module) and the Workflow outcome handlers that execute the already-existing `FiscalYear` transitions once
  approved.

## Preconditions

- Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, Bank,
  Budget, Fixed Asset, and Depreciation are already complete (confirmed live — `FiscalPeriodResolution
  .RequireOpenAsync` is already called by every one of those features' own Create/Reverse/Post commands).
- A `FiscalPeriod`/`FiscalYear` to be closed must already exist (`FiscalYear.Open`, unchanged).
- Workflow module is already complete and reused unchanged (`IWorkflowService`/`HttpWorkflowService`,
  Finance's own existing copy).

## What Already Exists — Verified, Not Rebuilt

- `FiscalPeriod.Close()`/`Lock()`/`Reopen()` (internal, called only via `FiscalYear.CloseFiscalPeriod`/
  `LockFiscalPeriod`/`ReopenFiscalPeriod`) — direct, permission-gated commands today
  (`Finance.FiscalPeriod.Close/Lock/Reopen`), no readiness check, no approval, no structured audit beyond the
  generic `IAuditableCommand` pipeline. **Unchanged this sprint** — Financial Closing's own orchestration
  calls these same methods, on the same `FiscalYear` aggregate, rather than reimplementing period status
  transitions.
- `FiscalYear.PrepareClosing(hasDraftEntries, actorId)` — readiness-gate-only, `Open → PendingClose`,
  requires every Period `Closed` and no Draft Journal Entry referencing this Year's Periods. **Unchanged**;
  this sprint's Year-End Closing orchestration calls it as the first of two steps, then adds the second step
  General Ledger's own spec explicitly deferred: actually finalizing the year.
- `CashPeriodClosing`/`BankPeriodClosing` — one immutable readiness-gate record per `(Account, FiscalPeriod)`
  pair, requiring a Completed Reconciliation and no open Transactions. **Unchanged in shape**; this sprint (a)
  surfaces their absence as a Closing Checklist item for Period Closing, and (b) closes their own
  already-documented gap by making their existence actually block a new dated Transaction (see Business Rule
  8).
- `FiscalYearStatus` currently has only two values (`Open`, `PendingClose`) — General Ledger's own spec
  called this "terminal this sprint," explicitly naming "actually closing a year... a separately-scoped
  future Financial Closing feature." **This sprint adds the terminal `Closed` value** (additive enum member,
  no existing value renumbered) and the Execute step that reaches it.

## Domain Model — Aggregates

Two new, Financial-Closing-owned aggregates, both additive, inside the same `ERP.Modules.Finance.*` projects.
Neither owns a Journal Entry, a Voucher, or a balance — both only ever reference a `FiscalPeriod`/`FiscalYear`
by id and, once Approved, call the *existing* `FiscalYear` methods listed above.

### `PeriodClosing` (Company-owned, header + owned `ClosingChecklistItem[]`)

One row per **attempt** to close (or reopen) one `FiscalPeriodId` — not a single mutable "the period's own
closing state" record, since a rejected or reopened attempt must remain in history unmutated, and a period
can be legitimately closed, reopened, and re-closed more than once over its life (the spec's own "Closed →
Reopened → Open" lifecycle, which can repeat).

- `FiscalPeriodId` / `FiscalYearId` (denormalized for query convenience — never a second source of truth,
  both loosely validated against the loaded `FiscalYear` at every command)
- `ClosingType` (`PeriodClose` / `PeriodReopen` — one aggregate, two attempt kinds, mirroring `SupplierNote`'s
  own "one aggregate + Type enum" precedent rather than two near-duplicate aggregates)
- `Status` (`Draft` (readiness computed, not yet submitted) → `PendingApproval` → `Approved`/`Rejected`;
  `Approved` → `Executed` (the actual `FiscalYear.CloseFiscalPeriod`/`ReopenFiscalPeriod` call has run) —
  `Executed` is the only status that ever actually flips `FiscalPeriod.Status`)
- `Reason` (required — "Closing Reason"/"Reopen Reason", free text, the human-readable justification a
  Reopen especially must always carry)
- `Operator` — not a separate field: `CreatedBy`/`UpdatedBy` (already provided by
  `CompanyOwnedAggregateRoot`) *are* the Closing Operator per this platform's own audit-column convention;
  no duplicate field invented.
- `Timestamp` — likewise `CreatedAt`/`UpdatedAt`, not duplicated.
- `WorkflowInstanceId` (nullable)
- `RejectionReason` (nullable)
- `HasExceptions` (computed: any owned `ClosingChecklistItem` with `Result = Failed` and
  `OverrideJustification` set — see Business Rule 4)

Owned collection `ClosingChecklistItem[]` (append-only snapshot, computed once at readiness-check time, never
recomputed after `PendingApproval` — an approver must review the *exact* checklist that was true at Submit
time, not a live-recomputed one that could have silently changed):

- `ItemType` (enum — see Closing Checklist below)
- `Result` (`Passed` / `Failed` / `NotApplicable` — a feature not yet built, e.g. Exchange Difference/Tax
  Posting, is `NotApplicable`, never silently `Passed`)
- `Detail` (free text — e.g. "3 Draft Vouchers reference this Period", "CashPeriodClosing missing for Cash
  Account 'Petty Cash — HQ'")
- `OverrideJustification` (nullable — set only when a Closing Officer explicitly overrides a `Failed` item at
  Submit time; a `Failed` item with no override blocks Submit entirely, see Business Rule 4)

### `YearEndClosing` (Company-owned, flat)

One row per **attempt** to close (or reopen) one `FiscalYearId` — the Year-level structural mirror of
`PeriodClosing`, without a per-item checklist collection of its own (Year-End Closing's own readiness is
"every Period already went through a `PeriodClosing`'s own `Executed` `PeriodClose`," not a second,
independent set of checks — see Lifecycle).

- `FiscalYearId`
- `ClosingType` (`YearClose` / `YearReopen`)
- `Status` (`Draft` → `PendingApproval` → `Approved`/`Rejected`; `Approved` → `Executed`)
- `Reason` / `WorkflowInstanceId` / `RejectionReason` (identical shape to `PeriodClosing`)

`PeriodClosing`/`YearEndClosing` each raise one domain event per transition (`PeriodClosingSubmitted`,
`PeriodClosingApproved`(→ `FiscalPeriodClosed`/`FiscalPeriodReopened` reused unchanged from `FiscalYear`'s own
existing events), `PeriodClosingRejected`, `YearEndClosingSubmitted`, `YearEndClosingApproved`,
`YearEndClosingRejected`) — mirrors every other Finance aggregate's own one-event-per-transition convention.

**Closing History** is not a third aggregate — it is `SearchPeriodClosingsQuery`/`SearchYearEndClosingsQuery`,
a read over the two aggregates above, which are themselves already the append-only history (every attempt, a
new row, nothing overwritten) — the same "history is the aggregate's own append-only record, not a separate
projection" precedent Fixed Asset's `AssetStatusHistory` and Voucher's own event-sourced-adjacent Reverse
pattern already established.

## Closing Checklist — a fixed, documented set, not an invented rule engine

Per this sprint's own explicit instruction ("Do not invent arbitrary blocking rules... inspect existing
Finance specifications and implementation first"), `ClosingChecklistItemType` is a fixed enum, each member
mapped to a check the Closing Readiness Service runs against an **already-shipped** Finance capability's own
same-module repository — never a new, independently-configurable rule engine (which this feature does not
need and CLAUDE.md's own "no unnecessary abstraction" rule would reject):

| `ItemType` | Checked against | Failure condition |
|---|---|---|
| `NoDraftJournalEntries` | `IJournalEntryRepository` | Any `JournalEntry.Status = Draft` referencing this `FiscalPeriodId` |
| `NoDraftOrPendingVouchers` | `IVoucherRepository` | Any `Voucher.Status ∈ {Draft, PendingApproval}` referencing this `FiscalPeriodId` |
| `NoPendingSupplierInvoices` | `ISupplierInvoiceRepository` | Any `SupplierInvoice.Status ∈ {Draft, PendingApproval}` referencing this `FiscalPeriodId` |
| `NoPendingCustomerInvoices` | `ICustomerInvoiceRepository` | Any `CustomerInvoice.Status ∈ {Draft, PendingApproval}` referencing this `FiscalPeriodId` |
| `CashPeriodClosingComplete` | `ICashPeriodClosingRepository`/`ICashAccountRepository` | Any Active `CashAccount` in the Company with no `CashPeriodClosing` row for this `FiscalPeriodId` |
| `BankPeriodClosingComplete` | `IBankPeriodClosingRepository`/`IBankAccountRepository` | Any Active `BankAccount` in the Company with no `BankPeriodClosing` row for this `FiscalPeriodId` |
| `NoPendingDepreciationRuns` | `IDepreciationRunRepository` | Any `DepreciationRun.Status ∈ {Draft, PendingApproval}` referencing this `FiscalPeriodId`, **or** any `Active` `DepreciationSchedule` with a `Scheduled` Period whose own `FiscalPeriodId` equals this Period and whose `PeriodEndDate` is on/before the Period's own `EndDate` (depreciation due but not yet run) |
| `NoPendingFixedAssetTransactions` | `IFixedAssetRepository` | Any `FixedAsset` with a non-null `WorkflowInstanceId` (Capitalization or Disposal outstanding) whose staged `PendingFiscalPeriodId` equals this `FiscalPeriodId` |
| `ExchangeDifferencePosted` | — | Always `NotApplicable` this sprint — Exchange Difference is a separate, not-yet-built Phase 7 feature; never invented as a blocking rule ahead of that feature existing |
| `TaxPostingComplete` | — | Always `NotApplicable` this sprint — Tax Posting is a separate, not-yet-built Phase 7 feature, same reasoning |
| `RequiredAdjustmentsPosted` | — | Always `NotApplicable` this sprint — "required accounting adjustments" has no independently-trackable concept in this platform yet (an Adjustment today is either a Journal Entry of `JournalType.Adjustment`, already covered by `NoDraftJournalEntries`, or a Depreciation Adjustment, already covered by `NoPendingDepreciationRuns`) — listed for completeness, never a phantom second check |

Budget is deliberately **absent** from this table — Budget never posts to General Ledger and has no
Fiscal-Period-blocking transactional state of its own (`BudgetDefinition`/`BudgetVersion`/`BudgetLine` are
planning data); nothing about a Budget's own Status blocks a Period from closing, and the sprint's own
instruction not to invent rules applies here too.

**Year-End Closing's own checklist** is a single derived check, not a repeat of the table above: every
`FiscalPeriod` in the Year must have reached `Closed` via an `Executed` `PeriodClosing` (`PeriodClose`) row —
`FiscalYear.PrepareClosing`'s own existing `FISCAL_YEAR_HAS_OPEN_PERIODS`/`FISCAL_YEAR_HAS_DRAFT_ENTRIES`
guards, called unchanged.

## Lifecycle

```
PeriodClosing (ClosingType = PeriodClose):
  Draft (readiness computed) → PendingApproval → Approved → Executed (FiscalPeriod -> Closed)
                                              ↘ Rejected

PeriodClosing (ClosingType = PeriodReopen):
  Draft → PendingApproval → Approved → Executed (FiscalPeriod -> Open)
                         ↘ Rejected

YearEndClosing (ClosingType = YearClose):
  Draft (every Period already Closed via its own Executed PeriodClose) → PendingApproval → Approved
    → Executed (FiscalYear.PrepareClosing, then FiscalYear -> Closed)
                                              ↘ Rejected

YearEndClosing (ClosingType = YearReopen):
  Draft → PendingApproval → Approved → Executed (FiscalYear -> Open, every Period left exactly as it was -
    Reopening the Year does NOT reopen its own Periods, see Business Rule 7)
                         ↘ Rejected
```

- **Draft** — `RunClosingReadinessQuery`/`CreatePeriodClosingCommand` computes the full Checklist (or the
  single derived Year check) and persists it as a `Draft` `PeriodClosing`/`YearEndClosing` row — a Closing
  Officer reviews the Checklist before deciding to Submit; a `Draft` row with `Failed` items and no override
  can be discarded (no state changed yet) or corrected upstream (e.g. Submit the blocking Voucher first, then
  re-run readiness) rather than Submitted.
- **Submit** (`Draft → PendingApproval`) — requires every Checklist item to be `Passed`/`NotApplicable`, or
  `Failed` with an explicit `OverrideJustification` (Business Rule 4) — starts a Workflow approval instance,
  `documentType = "Finance.PeriodClosing"` / `"Finance.YearEndClosing"`.
- **Approve/Reject** — Workflow's own generic policies, no Finance-side approve/reject permission, mirroring
  every prior Phase 7 sprint's own precedent exactly.
- **Execute** (`Approved → Executed`, only ever via `PeriodClosingWorkflowOutcomeHandler`/
  `YearEndClosingWorkflowOutcomeHandler` on a final Approval) — calls the *existing*
  `FiscalYear.CloseFiscalPeriod`/`ReopenFiscalPeriod` (for `PeriodClosing`) or
  `FiscalYear.PrepareClosing` + a new `FiscalYear.CompleteYearEndClosing` (for `YearEndClosing`'s `YearClose`)
  or a new `FiscalYear.ReopenYear` (for `YearEndClosing`'s `YearReopen`). A Rejected outcome leaves
  `FiscalPeriod`/`FiscalYear` completely untouched — Rejection is a no-op on the underlying master data, not a
  partial rollback of anything, since nothing was ever mutated before `Executed`.
- **Lock** is not a separate `PeriodClosing` `ClosingType` — `FiscalPeriod.Lock` remains the existing direct,
  permission-gated action (`Finance.FiscalPeriod.Lock`), unchanged; this sprint's own Closing orchestration
  targets Close/Reopen specifically, the two transitions CLAUDE.md's own lifecycle diagram names
  (`Open → Closing → Closed` and `Closed → Reopened → Open`) — `Locked` remains an intermediate, lighter-weight
  state with no readiness-checklist ceremony of its own, exactly as General Ledger's own spec already scoped
  it ("a deliberately separate, more sensitive permission than the routine Close/Lock" — Lock is routine,
  Close is not).

## Business Rules

1. **Financial Closing never creates a Journal Entry, never touches `LedgerBalance`, never calls
   `CreateJournalEntryCommand`/`PostJournalEntryCommand`** — verified by direct grep in this sprint's own
   security review, the same check every prior Phase 7 sprint's write-up records. Closing only ever calls the
   pre-existing `FiscalYear` aggregate methods.
2. **A `PeriodClosing`/`YearEndClosing` targeting a `FiscalPeriodId`/`FiscalYearId` that already has another
   `PendingApproval` attempt outstanding is rejected** (`PERIOD_CLOSING_ALREADY_PENDING`/
   `YEAR_END_CLOSING_ALREADY_PENDING`) — at most one in-flight Closing/Reopen attempt per Period/Year at a
   time, checked at Submit and re-checked at Execute (the concurrency guard, Business Rule 9).
3. **`Executed` is terminal for that specific `PeriodClosing`/`YearEndClosing` row** — no command mutates it
   further; a subsequent Close/Reopen of the same `FiscalPeriodId`/`FiscalYearId` is always a **new** row,
   preserving full history (Closing History, per this sprint's own requirement).
4. **A `Failed` Checklist item blocks Submit unless explicitly overridden** with a non-empty
   `OverrideJustification` (`PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS`) — the override itself is what "Closing
   Exceptions" means: a recorded, justified, auditable decision to close anyway, never a silent bypass. Every
   override is visible on the Checklist forever (an append-only owned row), and `HasExceptions` flags it on
   every read so an Approver/Auditor never has to open the full Checklist to notice one exists.
5. **A `FiscalPeriod` must be `Open` to submit a `PeriodClose` attempt against it**
   (`FISCAL_PERIOD_NOT_OPEN_FOR_CLOSING` — reuses the existing `FiscalPeriodStatus` check, not a new one) and
   must be `Closed` (or `Locked`) to submit a `PeriodReopen` attempt (`FISCAL_PERIOD_NOT_CLOSED_FOR_REOPENING`).
6. **A `FiscalYear` must be `Open` with every Period `Closed` to submit a `YearClose` attempt**
   (delegates to `FiscalYear.PrepareClosing`'s own existing guards, called at Execute — not duplicated at
   Submit, since Periods can still change state between Submit and Approval, exactly the same "re-check at
   Post time" pattern `FiscalPeriodResolution.RequireOpenAsync` already established for ordinary postings).
7. **Reopening a Fiscal Year does not reopen its own Periods.** `FiscalYear.ReopenYear` only changes
   `FiscalYearStatus` back to `Open`; every `FiscalPeriod`'s own `Status` is unchanged (still `Closed`) —
   posting into any of them still requires its own, separate `PeriodReopen` attempt. This prevents a single
   Year-level Reopen from silently reopening twelve Periods' worth of posting exposure at once.
8. **`CashPeriodClosing`/`BankPeriodClosing`'s own existence now actually blocks a new dated Transaction** —
   the documented gap this sprint closes: `CreateCashTransaction*`/`CreateBankTransaction*` command handlers
   additionally check (same-module, same-schema, no new HTTP hop) whether a `CashPeriodClosing`/
   `BankPeriodClosing` row already exists for `(the transaction's own CashAccountId/BankAccountId,
   FiscalPeriodId)`, rejecting with `CASH_PERIOD_ALREADY_CLOSED`/`BANK_PERIOD_ALREADY_CLOSED` if so — this is
   an *additive* check alongside the pre-existing `FiscalPeriodResolution.RequireOpenAsync` call already made
   by every one of those handlers, never a replacement for it.
9. **Concurrency**: two concurrent Execute attempts against the same `FiscalPeriodId`/`FiscalYearId` must not
   both succeed. `FiscalYear`'s own `RowVersion` (already present, `CompanyOwnedAggregateRoot`) is the
   optimistic-concurrency guard on the actual state-changing call (`CloseFiscalPeriod`/`ReopenFiscalPeriod`/
   `PrepareClosing`); `PeriodClosing`/`YearEndClosing`'s own Business Rule 2 (at most one `PendingApproval`
   attempt) is the *earlier*, cheaper guard that prevents the common case (two Closing Officers both trying to
   Submit) well before either reaches Execute — the same "two-layer" idempotency shape Depreciation's own
   sprint had to add after its own concurrency finding (an application-layer pre-check plus the aggregate's
   own `RowVersion` as the last line of defense), applied here from the start rather than discovered by an
   audit after the fact.
10. **Company isolation** (`EnsureBelongsToCompany`) applied on every caller-suppliable-id load path
    (`PeriodClosingId`, `YearEndClosingId`, and every `FiscalPeriodId`/`FiscalYearId` used as a query filter).
11. **Historical posted transactions remain immutable** — Financial Closing changes only `FiscalPeriod`/
    `FiscalYear` Status; it has no command that edits any already-Posted `JournalEntry`/`Voucher`/
    `SupplierInvoice`/`CustomerInvoice`/`CashTransaction`/`BankTransaction`/`DepreciationSchedulePeriod`
    anywhere.

## Integration Points

- Fiscal Year / Fiscal Period (same-module) — `FiscalYear.CloseFiscalPeriod`/`LockFiscalPeriod`/
  `ReopenFiscalPeriod`/`PrepareClosing`, reused unchanged; two new aggregate methods added additively
  (`CompleteYearEndClosing`, `ReopenYear`) plus one new `FiscalYearStatus.Closed` enum value.
- General Ledger / Journal / Voucher / AP / AR / Cash / Bank / Depreciation / Fixed Asset (same-module,
  read-only for the Checklist) — each already-shipped repository is read directly, no HTTP hop, exactly like
  `FixedAssetPostingService` already reads `ISupplierInvoiceRepository` directly.
- Cash / Bank (same-module, one additive check each) — `CreateCashTransaction*`/`CreateBankTransaction*`
  handlers gain the `CashPeriodClosing`/`BankPeriodClosing` existence check (Business Rule 8).
- Workflow (Finance's own pre-existing `IWorkflowService`/`HttpWorkflowService`, reused unchanged) — Period/
  Year Closing and Reopen approval.
- Audit (`IAuditableCommand`, reused unchanged) — every mutating Financial Closing command, plus the two new
  additive Cash/Bank rejection paths remain covered by those commands' own existing `IAuditableCommand`
  status (no new audit wiring needed there, the command itself doesn't change shape).
- Notification — a Closing/Reopen reaching `Approved`/`Rejected`/`Executed` notifies the Closing Officer who
  Submitted it, reusing the existing cross-module `NotificationRequested` event contract.
- Permission (Finance's own existing policy infrastructure, reused unchanged).

## Constraints

- No new shared library/project reference — Financial Closing is a new sibling area inside the existing
  `ERP.Modules.Finance.*` projects (`Domain/Closing/`), reusing `FiscalYear`/`IFiscalYearRepository` and
  every read-only repository listed above same-module, no HTTP hop.
- No Exchange Difference, Tax Posting, or Financial Dashboard/Reports integration beyond the explicit
  `NotApplicable` Checklist placeholders — all three remain separate, not-started, later Phase 7 sprints.
- No hard delete anywhere — every `PeriodClosing`/`YearEndClosing` row is either terminal (`Executed`/
  `Rejected`) or a live, singly-outstanding `Draft`/`PendingApproval` attempt; nothing is ever deleted.
- `CashTransaction`/`BankTransaction`/`JournalEntry`/`Voucher`/etc. tables are not altered by this sprint's
  own migration (only new tables) — the Cash/Bank Create-handler enhancement is Application-layer code only.

## Risk

- **Checklist snapshot staleness between Submit and Approve** — a Checklist computed at Submit time could, in
  principle, no longer reflect reality by the time an Approver acts (e.g. a new Supplier Invoice was Created
  against the Period in between). Mitigated the same way Depreciation's own Run-Preview-then-Post gap is
  mitigated: `FiscalPeriodResolution.RequireOpenAsync` and every individual posting command's own guards are
  the *real* last line of defense (they run again, independently, at the moment any new posting is actually
  attempted) — the Checklist is a decision-support snapshot for the human Approver, never the sole
  enforcement mechanism, exactly matching this sprint's own explicit "the UI must never be the sole
  enforcement mechanism... all closing restrictions must be enforced server-side" instruction applied one
  layer deeper.
- **Year Reopen's "does not reopen Periods" rule (Business Rule 7) could surprise an operator** expecting a
  single action to fully undo a Year Close — mitigated by making this explicit in both this spec and the
  `YearEndClosing` aggregate's own class documentation, plus a frontend confirmation step naming it plainly.
- **The Cash/Bank Create-handler enhancement (Business Rule 8) is the one place this sprint touches
  already-shipped Cash/Bank command handlers** — kept to the smallest possible additive check (one repository
  existence lookup, one new guard clause) per file, no other logic in those handlers touched, mirroring how
  Depreciation's own sprint touched `FixedAssetPostingService`/`FixedAssetDisposalWorkflowOutcomeHandler`
  minimally and additively.

## Acceptance Criteria

1. **Given** a `FiscalPeriod` with two Draft Vouchers referencing it, **when** `RunClosingReadinessQuery` is
   called, **then** the resulting Checklist reports `NoDraftOrPendingVouchers = Failed` with a Detail naming
   the count, and every other applicable item's own independent result.
2. **Given** that same Period after both Vouchers are Submitted/Posted, **when** readiness is re-run,
   **then** `NoDraftOrPendingVouchers = Passed`.
3. **Given** a `Draft` `PeriodClosing` with one `Failed` item and no override, **when** `SubmitPeriodClosing`
   is called, **then** it is rejected with `PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS`; supplying a non-empty
   `OverrideJustification` for that item allows Submit to proceed, and `HasExceptions` reads `true`
   thereafter.
4. **Given** a `PendingApproval` `PeriodClosing` (`PeriodClose`) whose Workflow approval reaches a final
   Approved outcome, **then** the `PeriodClosing` becomes `Executed`, the targeted `FiscalPeriod.Status`
   becomes `Closed`, and a subsequent attempt to Create a Voucher/Journal Entry/Supplier Invoice/Cash
   Transaction/Bank Transaction/Depreciation Run dated into that Period is rejected by each feature's own
   pre-existing `FiscalPeriodResolution.RequireOpenAsync` call (regression-proof: no change to any of those
   commands was needed for this to be true).
5. **Given** a `Closed` `FiscalPeriod`, **when** a `PeriodReopen` `PeriodClosing` reaches `Executed`, **then**
   `FiscalPeriod.Status` returns to `Open` and postings into it succeed again.
6. **Given** every `FiscalPeriod` in a `FiscalYear` has an `Executed` `PeriodClose` `PeriodClosing`, **when**
   a `YearClose` `YearEndClosing` reaches `Executed`, **then** `FiscalYear.Status` becomes `Closed`.
7. **Given** a `Closed` `FiscalYear`, **when** a `YearReopen` `YearEndClosing` reaches `Executed`, **then**
   `FiscalYear.Status` returns to `Open` while every one of its own `FiscalPeriod`s remains `Closed`
   (Business Rule 7, directly tested).
8. **Given** an Active `CashAccount` with a `CashPeriodClosing` row for a given `FiscalPeriodId`, **when** a
   new Cash Transaction dated into that same Period for that same Account is attempted, **then** it is
   rejected with `CASH_PERIOD_ALREADY_CLOSED` — the exact regression this sprint's own spec names as closing
   Cash Management's own documented gap; **and** a Cash Transaction for a *different* Cash Account with no
   `CashPeriodClosing` row for that Period still succeeds (the check is Account-scoped, not Period-wide).
9. **Given** two different Companies, **when** either attempts to load, Submit, or Execute a
   `PeriodClosing`/`YearEndClosing` belonging to the other Company by id, **then** the request is rejected by
   `EnsureBelongsToCompany` (IDOR regression test, mirroring every prior Finance aggregate's own
   `CompanyGuardTests`).
10. **Given** two concurrent Submit calls for the same `FiscalPeriodId`, **then** only one succeeds in
    reaching `PendingApproval`; the second is rejected with `PERIOD_CLOSING_ALREADY_PENDING` (Business Rule
    2/9, directly tested).
11. **Given** a full solution test run, **then** zero references to `LedgerBalance`/`CreateJournalEntryCommand`/
    `PostJournalEntryCommand` exist anywhere under the new `Closing/` folders.

## Edge Cases

- **Submitting a `PeriodClose` for a Period that is already `Locked`, not `Open`**: rejected
  (`FISCAL_PERIOD_NOT_OPEN_FOR_CLOSING`) — `Locked` is its own intermediate state, closing directly from
  `Locked` is not a supported transition on `FiscalPeriod` itself (`Lock` requires predecessor `Open`,
  `Close` requires... check `FiscalPeriod.Close`'s own guard: it rejects only if already `Closed`, so `Locked
  → Closed` *is* structurally permitted by the existing aggregate) — Financial Closing's own Submit guard is
  therefore intentionally *not* stricter than `FiscalPeriod.Close` itself; `Open` or `Locked` are both valid
  predecessors for a `PeriodClose` attempt, only `Closed` itself is rejected (`already Closed`, mirrored by
  `PERIOD_CLOSING_ALREADY_PENDING`'s own sibling check at the `PeriodClosing` layer, not a second, stricter
  Financial-Closing-only rule invented on top of the aggregate's own).
- **Two Closing Officers both open the same Period's Readiness screen simultaneously**: both may compute a
  `Draft` Checklist freely (no state changed by a read), but only one may successfully Submit — Business Rule
  2 rejects the second.
- **A Checklist item flips from `Failed` to `Passed` between Submit and Approve** (e.g. the blocking Voucher
  gets Posted while the Closing sits `PendingApproval`): the *snapshot* on the `PeriodClosing` row is not
  live-updated (Domain Model's own "never recomputed after PendingApproval" rule) — the Approver reviews the
  Checklist as it was at Submit time; Execute itself does not re-run the full Checklist (Business Rule 6's own
  "not duplicated at Submit" reasoning applies symmetrically here: `FiscalPeriodResolution`-style guards on
  the underlying postings are the real-time truth, the Checklist is a point-in-time decision aid).
- **Reopening a Period whose Fiscal Year is already `Closed`**: rejected — a `YearReopen` must happen first
  (an Open Year is a precondition for any of its own Periods to be Reopened, the natural inverse of "every
  Period must be Closed before the Year can Close").
- **`OverrideJustification` supplied for an item that is not actually `Failed`**: ignored/rejected at the
  Domain layer (`PERIOD_CLOSING_OVERRIDE_ON_NON_FAILED_ITEM`) — an override only ever means something on a
  genuinely `Failed` item, never a cosmetic no-op on a `Passed`/`NotApplicable` one.
- **A `Rejected` `PeriodClosing`/`YearEndClosing`**: terminal for that row (Business Rule 3) — a Closing
  Officer wanting to try again creates a brand-new `PeriodClosing`/`YearEndClosing`, re-running readiness
  fresh; nothing about a Rejected attempt is resurrected or resubmitted.

## Security Review Fixes Applied This Sprint (2026-08-28)

- **Reopen now requires a distinct, stricter permission than Close.** The security review found that
  `PeriodClosing`/`YearEndClosing` Submit originally used one permission (`Finance.PeriodClosing.Submit`/
  `Finance.YearEndClosing.Submit`) and one Workflow `documentType` for both `ClosingType`s, so Reopen (the
  more sensitive action, per the same reasoning that already makes `FiscalPeriod.Reopen`'s own direct-action
  permission "deliberately separate, more sensitive... than Close/Lock") carried no distinct authorization
  strength of its own. Fixed by splitting each `.../submit` endpoint into `.../submit-close` (existing
  permission) and `.../submit-reopen` (new `Finance.PeriodClosing.SubmitReopen`/
  `Finance.YearEndClosing.SubmitReopen` permission), with the Handler independently asserting the loaded
  row's own `ClosingType` matches the endpoint used (`CLOSING_TYPE_ENDPOINT_MISMATCH`) so this is a real
  authorization boundary, not cosmetic route naming - and varying the Workflow `documentType` by `ClosingType`
  (`"Finance.PeriodClosing.Close"` vs. `"...Reopen"`, `TargetModule` unchanged) so a Workflow administrator can
  configure a stricter approval chain for Reopen independently of Close.
- **`PERIOD_CLOSING_ALREADY_PENDING`/`YEAR_END_CLOSING_ALREADY_PENDING` now has a real database-level
  backstop.** A prior test-writing pass found the guard was enforced only by an application-layer pre-check,
  with no unique constraint - two concurrent Submit calls could both reach `PendingApproval` for the same
  Fiscal Period/Year. Fixed with a real filtered unique index (`UX_PeriodClosing_FiscalPeriod_PendingApproval`
  / `UX_YearEndClosing_FiscalYear_PendingApproval`, filtered to `Status = PendingApproval`), the identical
  pattern the Depreciation sprint's own security review already applied to `DepreciationSchedulePeriod`. See
  "Known Limitations" immediately below for what this does and does not guarantee.

## Known Limitations (accepted, not fixed this sprint)

- **Filtered-unique-index concurrency guard is a single-transaction/single-database guarantee, not a
  distributed one.** The new unique indexes correctly reject a second `PendingApproval` row once both
  callers' writes reach the same database - the exact scenario the sprint's own critical concurrency
  requirement names ("two users must not be able to successfully close/reopen the same period concurrently in
  a way that produces an inconsistent final state") is satisfied: the final persisted state can never contain
  two `PendingApproval` rows for the same Fiscal Period/Year. What remains a documented, pre-existing,
  module-wide gap (not introduced by this sprint, already flagged the same way by Depreciation's own
  security review): `FinanceUnitOfWork` never translates the resulting raw `DbUpdateException`/
  `DbUpdateConcurrencyException` into the platform's own `ConcurrencyConflictException` clean-409 path, so the
  losing caller sees an unmapped 500 rather than a friendly "someone else is already closing this period"
  message. The safety property (no inconsistent final state) holds regardless; only the error-message quality
  for the losing caller does not.

## Out of Scope (this sprint)

Exchange Difference, Tax Posting, Financial Dashboard, Financial Reports (each a separate, already-listed
future Phase 7 sprint — this sprint's own Checklist explicitly marks their corresponding items
`NotApplicable` rather than inventing a check ahead of their existence). A fully dynamic/configurable Closing
Checklist rule engine (the fixed enum table above is deliberately the entire scope, per the sprint's own "do
not invent arbitrary blocking rules" instruction). Automatic period-end balance roll-forward / a "Retained
Earnings" closing entry (year-end net-income-to-equity posting) — Financial Closing controls *whether*
further postings are accepted, it does not itself generate any accounting entry; that remains, if ever
needed, a distinct future capability layered on top, not conflated with this one (the same "control, not a
second accounting engine" boundary this entire spec is built around).

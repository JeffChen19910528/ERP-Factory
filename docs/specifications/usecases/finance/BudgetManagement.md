# Budget Management

## Business Goal

Give Finance the ability to plan, allocate, submit, approve, freeze, and monitor a Company's spending/revenue
plan per Fiscal Year — and compare it against what Chart of Accounts/General Ledger/Journal/Voucher have
actually posted — without inventing a second accounting ledger. This is Phase 7's ninth sprint: **Budget owns
planning and control data only. Actuals are always derived, read-only, from the existing `LedgerBalance`
projection Journal/Voucher already maintain. Budget never writes to General Ledger, Journal, or Voucher, and
never creates a Journal Entry** — the same "owns the document, never the balance" boundary Voucher's own spec
established for itself relative to Journal/Ledger.

## Actors

- **Budget Owner (Finance Clerk / Department representative)** — creates a Draft `BudgetDefinition` for a
  Fiscal Year, adds `BudgetLine`s (Account × Fiscal Period × optional Department/Cost Center/Project/Currency
  × Amount) to its current Draft `BudgetVersion`, submits for approval.
- **Finance Manager / Approver** — approves or rejects the Definition's Workflow instance via the Workflow
  module's own generic approve/reject endpoints — never a Budget-specific approve/reject action, mirroring
  Voucher/Purchase Order's own precedent exactly.
- **Workflow module** — owns the approval state machine; announces the outcome via the pre-existing
  `ApprovalOutcomeAnnounced` notification.
- **Finance's own `BudgetDefinitionWorkflowOutcomeHandler`** — the only place a Definition's current Version
  actually becomes `Approved` (control-ready) or `Rejected` — mirrors `VoucherWorkflowOutcomeHandler` exactly.
- **Finance Manager (Freeze authority)** — freezes an Approved Version (locks it against further line edits)
  and, separately, authorizes a Revision (new Draft Version superseding a Frozen one).
- **Any Finance user with `Finance.Budget.Read`** — runs Budget vs Actual / Utilization / Variance queries.

## Preconditions

- Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, and Bank
  (Phase 7's first eight sprints) are complete — `Account`, `FiscalYear`/`FiscalPeriod`, `LedgerBalance` all
  exist and are unchanged by this sprint. `LedgerBalance` (one row per Account × FiscalPeriod × Company,
  `DebitTotal`/`CreditTotal`/`OpeningBalance`/`ClosingBalance`) is Budget vs Actual's sole source of Actual
  amounts — Budget adds no new read path into Journal/Voucher.
- Organization's `Department` (hierarchical master data) already exists and is reused unchanged as an optional
  Budget Line dimension, the exact same validation-port pattern Purchase already established
  (`IDepartmentValidationService`).
- **Cost Center and Project have no dedicated master-data module anywhere in this platform today** (confirmed
  by repository search). Per this platform's own precedent — Purchase Request's `CostCenter` header field is a
  plain string, not a master-data reference — Cost Center and Project are modeled the same way here: optional
  free-text `BudgetLine` fields, not invented master-data aggregates. If a future sprint introduces real Cost
  Center/Project modules, this becomes a additive foreign-key migration, not a redesign.
- Currency module (`ERP.Modules.MasterData.Currency`) already exists and is reused unchanged, the same
  validation-port pattern Journal/Voucher/AP/AR already use.
- The Workflow module's generic `WorkflowInstance` approve/reject API and `ApprovalOutcomeAnnounced`
  notification already exist and are reused unchanged.
- The Attachment module's generic, polymorphic `AttachmentFile` API already exists — frontend-only embed, no
  backend dependency, the same pattern every prior Finance sprint has used.

## Business Rules

1. **`BudgetDefinition`** (Company-owned aggregate root) — the planning header for one Fiscal Year:
   `Name`, `FiscalYearId` (immutable), `Scenario` (`Baseline`/`Optimistic`/`Pessimistic`/`Revised` — a
   classification enum, not a master-data entity, mirroring `Account`'s own `AccountGroup`/`AccountCategory`
   enum pattern rather than inventing a `BudgetScenario` CRUD aggregate for four fixed values), `Status`
   (`Draft`→`PendingApproval`→`Approved`/`Rejected`; `Approved`→`Frozen`; `Frozen`→`Revising`→ new Draft
   Version cycle — see Rule 7), `Description` (nullable), `WorkflowInstanceId` (nullable, set once Submitted),
   `RejectionReason` (nullable, set only on Reject). Owns a collection of `BudgetVersion`.
2. **`BudgetVersion`** (owned entity, one Definition can accumulate many over its life) — `VersionNumber`
   (1, 2, 3… monotonic per Definition), `Status` (`Draft`/`PendingApproval`/`Approved`/`Rejected`/`Frozen`/
   `Superseded`), `IsCurrent` (exactly one non-`Superseded` Version per Definition is current at any time),
   `CreatedFromVersionId` (nullable — set on Revision, Rule 7). Owns a collection of `BudgetLine`. Only the
   Definition's current Version can be edited/submitted/approved/frozen; every prior Version is retained
   immutably for history (Constraints — no hard delete anywhere in this feature, matching
   `database-standard.md`).
3. **`BudgetLine`** (owned entity of `BudgetVersion`, one row = one allocation cell) — `AccountId` (required,
   must be a posting-allowed, Active Account in the same Company — `ACCOUNT_NOT_POSTING_ALLOWED`/
   `ACCOUNT_NOT_ACTIVE`, the same guard `VoucherLineAccountValidation` already applies), `FiscalPeriodId`
   (required, must belong to the Definition's own `FiscalYearId` — `FISCAL_PERIOD_NOT_IN_FISCAL_YEAR`),
   `DepartmentId` (nullable FK, validated via `IDepartmentValidationService` when present), `CostCenter`
   (nullable string, Rule "Preconditions"), `Project` (nullable string, ditto), `CurrencyId` (nullable —
   unset means Company's functional currency, the exact convention `Account.CurrencyId` already uses),
   `Amount` (required, > 0 — `BUDGET_LINE_AMOUNT_MUST_BE_POSITIVE`; a reduction is expressed by revising the
   line's Amount downward in a new Version, never by a negative Line). Immutable once its owning Version
   leaves `Draft`.
4. **Budget Allocation** is simply the full set of a Version's `BudgetLine`s — no separate allocation
   aggregate. `AllocateLinesCommand` (bulk add/replace of Draft-Version lines in one call) is an Application-
   layer convenience over the same per-line invariants Rule 3 already states, not a new domain concept.
5. **Create** (`CreateBudgetDefinitionCommand`) requires an existing, Open `FiscalYear` in the caller's own
   Company (`FISCAL_YEAR_NOT_FOUND`/cross-company `FISCAL_YEAR_NOT_IN_COMPANY`) and creates Version 1 as
   `Draft` with zero lines — lines are added afterward via `AddBudgetLineCommand`/`AllocateLinesCommand`.
6. **Submit** (`SubmitBudgetDefinitionCommand`) requires the current Version to be `Draft` with ≥1 `BudgetLine`
   (`BUDGET_VERSION_HAS_NO_LINES`) and starts a real Workflow approval instance exactly like Voucher's own
   Submit — both the Definition and its current Version move to `PendingApproval`.
   `BudgetDefinitionWorkflowOutcomeHandler` (reacting to `ApprovalOutcomeAnnounced`, the same cross-module
   notification every prior Finance approval sprint reacts to) is the *only* place Approve/Reject are applied:
   Approve moves Definition+Version to `Approved`; Reject moves both to `Rejected` and records
   `RejectionReason`, after which a new Draft Version may be created directly (Rule 7) to try again.
7. **Freeze** (`FreezeBudgetVersionCommand`, `Finance.Budget.Freeze` permission) moves an `Approved` Version to
   `Frozen` — **no further `BudgetLine` may be added, changed, or removed on a Frozen Version**
   (`BUDGET_VERSION_IS_FROZEN`), the feature's own equivalent of a Fiscal Period lock. **Revision**
   (`CreateBudgetRevisionCommand`, `Finance.Budget.Revise` permission, `Frozen` Versions only) is
   Application-layer supersede-and-replay — mirroring RFQ's own Revision mechanism exactly: the source
   Version is marked `Superseded` (`IsCurrent = false`, retained forever, never deleted), a new Version
   `VersionNumber + 1` is created as `Draft` with `CreatedFromVersionId` set, its `BudgetLine`s deep-copied
   from the source Version unchanged, ready for the Budget Owner to edit before re-submitting through Rules
   5-7 again. A Frozen Version's own history (who froze it, when, and every superseded Version before it) is
   fully reconstructable from `AuditBehavior`'s existing audit trail plus `CreatedFromVersionId`'s chain — no
   separate "Budget History" aggregate invented.
8. **Budget vs Actual** (`GetBudgetVsActualQuery`) — for one Definition's current (or any explicitly chosen)
   Version, groups its `BudgetLine`s by `AccountId` (+ optional `FiscalPeriodId`/`DepartmentId` filter) and
   joins each group's summed `Amount` against `LedgerBalance` rows for the same `AccountId`/`FiscalPeriodId`/
   Company — Actual is `LedgerBalance`'s own posted `DebitTotal`/`CreditTotal` net movement for that
   Account/Period (sign convention follows the Account's own `AccountGroup`, the identical convention Trial
   Balance already uses), never a second aggregation of raw Journal Entries. A Department/Cost Center/Project
   filter narrows the Budget side only — `LedgerBalance` carries no such dimension today (Constraints,
   Rule 12), so Actual at that granularity is a documented, and intentional, limitation.
9. **Budget Utilization** (`GetBudgetUtilizationQuery`) — `Actual / Budget` percentage per the same grouping
   as Rule 8, computed from the identical two numbers, not a separately persisted metric — always current,
   never stale.
10. **Budget Variance** (`GetBudgetVarianceQuery`) — `Actual - Budget` (absolute) and `(Actual - Budget) /
    Budget` (percentage) per the same grouping — a pure projection over Rule 8's own two numbers, no new
    persisted state.
11. **`BudgetCategory`** — a classification enum on `BudgetLine` (`OperatingExpense`/`CapitalExpenditure`/
    `Revenue`/`Other`), mirroring Rule 1's `Scenario` reasoning exactly: a small fixed vocabulary belongs in
    the Domain Layer as an enum (`coding-standard.md`'s "avoid magic numbers/strings"), not a CRUD master-data
    aggregate with no behavior of its own. Optional per Line — defaults to `Other` when the caller doesn't
    care to classify further; `GetBudgetVsActualQuery`/`GetBudgetUtilizationQuery` accept an optional
    `BudgetCategory` filter.
12. **Company isolation** is mandatory throughout — every load-by-id handler applies a
    `BudgetDefinitionCompanyGuard.EnsureBelongsToCompany` (mirrors `VoucherCompanyGuard`/
    `SupplierQuotationCompanyGuard`'s own precedent, written in from the start this time rather than added
    after a security-review finding, per the lesson Supplier Quotation's own spec already recorded).
13. **Concurrency** — `BudgetVersion`/`BudgetDefinition` both carry `RowVersion` (`database-standard.md`); a
    concurrent Freeze-vs-AddLine race on the same Version is rejected as a normal EF Core optimistic-
    concurrency conflict, surfaced as a standard `409 Conflict`, not a Budget-specific mechanism.

## Constraints

- No new Journal Entry, no new posting logic, no new ledger balance mutation anywhere in this sprint —
  verified the same way AP/AR/Voucher's own specs were verified: zero reference to `LedgerBalance` mutation
  APIs (`ApplyPosting`, `CreateForFirstTouch`) or `CreateJournalEntryCommand`/`PostJournalEntryCommand`
  anywhere under the new `Budget/` folders.
- No Cost Center/Project master-data aggregate is introduced (Preconditions) — both remain plain strings on
  `BudgetLine` until a real master-data module for either exists.
- `LedgerBalance` carries no Department/Cost Center/Project dimension today — Budget vs Actual below the
  Account/Period grain is a Budget-side-only comparison, documented as a known limitation, not silently
  worked around with an invented actual-side dimension.
- Not specially engineered for performance beyond the standard baseline (`performance-standard.md`) — Budget
  vs Actual/Utilization/Variance materialize their own Account/Period grouping in memory over the Version's
  own (bounded, per-Version) Line collection plus a `LedgerBalance` batch fetch, the same "correctness over
  raw query-count efficiency" tradeoff `LedgerBalancePostingService` already documents for itself.

## Dependencies

Chart of Accounts (`Account`, posting-allowed/Active guard), General Ledger (`LedgerBalance` read-only),
Fiscal Year/Fiscal Period (`FiscalYear`/`FiscalPeriod`, Open-at-Create guard reused from
`FiscalPeriodResolution`), Organization (`Department`, `IDepartmentValidationService`), Currency
(validation port, same pattern as Journal/Voucher/AP/AR), Workflow (generic approval), Attachment
(frontend-only), Audit (`IAuditableCommand` on every mutating command), Notification (Budget Owner notified
on Approve/Reject, mirroring every prior approval sprint).

## Risk

- **Actual-side dimension gap** (Constraints) — a Department/Cost Center/Project-level Budget vs Actual
  cannot be fully accurate until `LedgerBalance` (or a successor projection) itself carries those dimensions;
  flagged, not silently worked around.
- **Enum-based Scenario/Category** trades extensibility (no admin-configurable list) for simplicity; if a
  future requirement needs an open-ended, tenant-configurable scenario list, this becomes a breaking schema
  change, not an additive one — accepted for this sprint per the "small fixed vocabulary → enum" precedent
  already set by `Account.AccountGroup`.
- **Frozen-then-Revise cycle depth** is unbounded (a Definition may accumulate arbitrarily many superseded
  Versions over years) — acceptable per `database-standard.md`'s "never hard delete", but a future Reporting
  concern if left unindexed; a `(DefinitionId, VersionNumber)` composite index is included in this sprint's
  own migration to keep that query cheap regardless.

## Acceptance Criteria

- **Given** an Open Fiscal Year in the caller's Company, **when** a Budget Owner creates a Budget Definition,
  **then** Version 1 is created `Draft` with zero lines.
- **Given** a Draft Version with ≥1 valid Line, **when** the Budget Owner submits, **then** a Workflow
  instance starts and both Definition and Version move to `PendingApproval`.
- **Given** a `PendingApproval` Definition, **when** the Workflow instance resolves Approved, **then**
  `BudgetDefinitionWorkflowOutcomeHandler` moves both to `Approved`; **when** it resolves Rejected, **then**
  both move to `Rejected` with `RejectionReason` set and a new Draft Version may be created to retry.
- **Given** an `Approved` Version, **when** a Finance Manager Freezes it, **then** it moves to `Frozen` and
  any further `AddBudgetLine`/`AllocateLines`/line-edit call fails with `BUDGET_VERSION_IS_FROZEN`.
- **Given** a `Frozen` Version, **when** a Finance Manager creates a Revision, **then** the source Version
  becomes `Superseded` (retained, `IsCurrent = false`), a new `Draft` Version is created with lines deep-
  copied from the source and `CreatedFromVersionId` set, and it becomes the Definition's current Version.
- **Given** an `Approved`/`Frozen` Version with Lines against Accounts that also have posted `LedgerBalance`
  rows for the same Fiscal Periods, **when** Budget vs Actual/Utilization/Variance are queried, **then** each
  returns the correct Budget/Actual/derived figure per Account (+ optional Period/Department/Category filter),
  computed from `LedgerBalance` alone — never from raw Journal Entries or a second aggregate.
- **Given** a user from Company B, **when** they attempt to load, edit, submit, freeze, or revise Company A's
  Budget Definition/Version by id, **then** the request is rejected (`BudgetDefinitionCompanyGuard`) —
  verified by a dedicated cross-company IDOR regression test, written in from the start (Rule 12).

## Edge Cases

- Submitting a Version with zero Lines → `BUDGET_VERSION_HAS_NO_LINES`.
- Adding a Line whose `FiscalPeriodId` belongs to a different `FiscalYear` than the Definition's own →
  `FISCAL_PERIOD_NOT_IN_FISCAL_YEAR`.
- Adding a Line against a non-posting-allowed or inactive Account → `ACCOUNT_NOT_POSTING_ALLOWED`/
  `ACCOUNT_NOT_ACTIVE`.
- Freezing a Version that is not `Approved` → `BUDGET_VERSION_NOT_APPROVED`.
- Revising a Version that is not `Frozen` → `BUDGET_VERSION_NOT_FROZEN`.
- Two concurrent requests Freeze and AddLine the same Version → one wins, the other receives a standard
  optimistic-concurrency `409 Conflict` (Rule 13).
- Budget vs Actual queried for an Account/Period with a Budget Line but zero posted `LedgerBalance` activity →
  Actual reported as `0`, Utilization `0%`, Variance `-Budget`/`-100%` — never a null/error.
- Budget vs Actual queried for an Account/Period with posted `LedgerBalance` activity but no Budget Line →
  out of this query's scope (Budget-side-driven grouping, Constraints) — documented, not silently invented as
  a phantom zero-budget row.

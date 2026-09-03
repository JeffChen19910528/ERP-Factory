# General Ledger

## Business Goal

Turn Chart of Accounts (Phase 7's first, purely structural sprint) into an operating double-entry ledger:
a fiscal calendar to post into, configurable rules deciding which Accounts a business event debits/credits,
a balanced Journal Entry mechanism, incrementally-maintained Ledger Balances, a Trial Balance report, and
the first real, automatic Finance postings - driven entirely by events Inventory's own Phase 5.8
"Inventory Finance Readiness" sprint already built specifically to anticipate this. This is Phase 7's second
sprint, proceeding only after the Phase 3.4 Security Hardening gate (Rate Limiting/CORS/Headers, Argon2id,
Account Lockout) closed - Journal Posting is this platform's first real-money feature.

## Actors

- **Finance Manager / Controller** - opens/prepares-to-close Fiscal Years, manages Period status, defines
  Posting Rules, creates/posts/reverses manual Journal Entries, reads the Trial Balance.
- **Inventory module** - the source of the three events this sprint subscribes to (`InventoryTransactionPosted`/
  `InventoryValuePosted`/`InventoryCostAdjusted`), triggering **automatic** Journal Entries - Inventory itself
  never calls Finance, never knows Finance exists, and remains completely unaware this subscription happens
  (Architecture Rule: "Inventory... remain[s] independent of Finance").

## Preconditions

- Chart of Accounts (Phase 7's first sprint) is complete.
- Phase 3.4 Security Hardening (Rate Limiting/CORS/Headers, Argon2id, Account Lockout) is complete - verified
  before starting, per the explicit decision that paused this sprint once already.
- Inventory's Phase 5.8 "Inventory Finance Readiness" (`InventoryTransactionPosted`/`InventoryValuePosted`/
  `InventoryCostAdjusted`) already exists and is the intended trigger surface, per that sprint's own stated
  intent ("no Journal Entry or GL Account created anywhere... this sprint only adds the contract a future
  Finance module will subscribe to").

## Business Rules

1. **Five new aggregates, all inside the existing `ERP.Modules.Finance` module** (`Domain/FiscalYears/`,
   `Domain/PostingRules/`, `Domain/JournalEntries/`, `Domain/LedgerBalances/`), reusing `Account`
   (same-module `IAccountRepository`, no HTTP hop - the first real consumer of Chart of Accounts' own
   `IsPostingAllowed`/`Status` fields, both **enforced for real now**, closing the gap Chart of Accounts'
   own spec explicitly deferred: "the field exists because a future Journal/Voucher feature will need it").
2. **`FiscalYear`** (Company-owned, owns `FiscalPeriod` children - header/owned-lines, mirrors `PickList`'s
   own shape) - `Code`, `StartDate`/`EndDate` (immutable, must not overlap another Fiscal Year in the same
   Company), `Status` (`Open`→`PendingClose`, terminal at `PendingClose` this sprint - see Business Rule 9).
   **Year Opening** = `OpenFiscalYearCommand`: validates no date overlap, generates `PeriodCount` (default
   12, configurable per call) evenly-spaced `FiscalPeriod` children spanning `StartDate`..`EndDate`, each
   `Status = Open`.
3. **`FiscalPeriod`** (owned entity of `FiscalYear`) - `PeriodNumber`, `StartDate`/`EndDate`, `Status`
   (`Open`⇄`Locked`→`Closed`, `Reopen` available from `Locked` or `Closed` back to `Open` - a deliberately
   separate, more sensitive permission than the routine `Close`/`Lock`, since reopening a Closed period for
   correction is a controlled exception, not routine work). **Accounting Period Status** = this three-value
   lifecycle. A `JournalEntry` may post only into a `FiscalPeriod` whose own `Status == Open`
   (`FISCAL_PERIOD_NOT_OPEN`).
4. **`PostingRule`** (Company-owned, flat) - `EventType` (string, e.g. `"InventoryTransactionPosted"` -
   the same plain-string-discriminator convention `WarehouseTask.SourceReferenceType` already established),
   `Direction` (nullable string, e.g. `"In"`/`"Out"` matching Inventory's own `InventoryTransactionDirection`
   - null for event types with no direction concept), `DebitAccountId`/`CreditAccountId` (both validated:
   must exist, belong to the same Company, `IsPostingAllowed == true`, `Status == Active`), `IsActive`. One
   Company may have at most one **Active** rule per `(EventType, Direction)` pair
   (`POSTING_RULE_ALREADY_ACTIVE_FOR_EVENT`). **Posting Rules** = this configurable mapping - "never
   hardcode posting logic" (CLAUDE.md's own Coding Rules) is satisfied structurally: no C# code anywhere
   names a specific Account for a specific event; every automatic posting resolves its two Accounts by
   querying this aggregate at posting time.
5. **`JournalEntry`** (Company-owned, owns `JournalEntryLine` children) - `FiscalPeriodId` (same-module
   reference, validated `Open` per Business Rule 3), `PostingDate`, `Description`, optional
   `SourceReferenceType`/`SourceReferenceId` (polymorphic traceability, same convention as
   `WarehouseTask`/`CrossDockTask` - e.g. `"Inventory.InventoryTransaction"` + its Id for an automatic entry;
   null for a manual entry), `Status` (`Draft`→`Posted`→`Reversed`, or `Draft`→ nothing else - a Draft may
   only be Posted or left as-is, never silently discarded, mirroring "never hard-delete business data").
   **Journal Posting**: `Create` requires **at least 2 Lines**, each Line exactly one of
   `DebitAmount`/`CreditAmount` positive (never both, never neither -
   `JOURNAL_LINE_MUST_BE_DEBIT_OR_CREDIT`), every Line's `AccountId` `IsPostingAllowed == true` and
   `Status == Active` (`ACCOUNT_NOT_POSTING_ALLOWED`/`ACCOUNT_NOT_ACTIVE` - the real enforcement Chart of
   Accounts deferred), and **the entry must balance** (`sum(DebitAmount) == sum(CreditAmount)` across all
   Lines, `JOURNAL_ENTRY_NOT_BALANCED`) - the fundamental double-entry invariant, checked at Create, not
   deferred to Post.
6. **`Post()`** transitions `Draft`→`Posted` and, in the same handler/transaction, updates one `LedgerBalance`
   row per distinct `(AccountId, FiscalPeriodId)` touched by the entry's own Lines (Business Rule 7) - **the
   only place `LedgerBalance` is ever mutated**. Requires `Status == Draft` and the entry's own
   `FiscalPeriod.Status == Open` (re-checked at Post time, not just Create time, in case the period closed in
   between). **`Reverse()`** (only from `Posted`) creates and posts a **new** `JournalEntry` with every
   Line's Debit/Credit swapped, `SourceReferenceType = "Finance.JournalEntry"` pointing back at the original,
   then marks the original `Reversed` - never mutates or deletes the original entry, mirroring "never
   hard-delete business data" exactly.
7. **`LedgerBalance`** (Company-owned, flat, one row per `(AccountId, FiscalPeriodId)`, created on first
   touch) - `OpeningBalance` (signed, in the Account's own natural direction - carried from the prior
   period's `ClosingBalance`, or 0 for an Account's first-ever period), `PeriodDebitTotal`/
   `PeriodCreditTotal` (always non-negative raw sums, never netted before storage - the standard ledger
   convention, so a balance is always reconstructible from its own two raw totals), `ClosingBalance`
   (computed at update time from the posting Account's own `AccountGroup`: `Opening + Debit - Credit` for
   `Asset`/`Expense`; `Opening + Credit - Debit` for `Liability`/`Equity`/`Revenue` - the classic
   normal-balance convention). **Ledger Balance** = this aggregate; it is the *only* materialized read-model
   this feature maintains incrementally rather than computing on demand (a deliberate divergence from this
   platform's own repeated "computed read, never stored state" convention - a General Ledger's own balance
   is exactly the one case in this platform genuinely too expensive to replay from full history on every
   read, per CLAUDE.md's own Performance Rules).
8. **Trial Balance** (`GetTrialBalanceQuery(FiscalPeriodId)`) is a computed read over `LedgerBalance` joined
   with `Account` (`Code`/`Name`/`AccountGroup`) for the given Period - one row per Account with a
   `LedgerBalance` row, plus a footer asserting `sum(all Debit totals) == sum(all Credit totals)` across
   every row (the platform-visible proof the double-entry invariant held across every posting to date, not
   just within one entry).
9. **Year Closing Preparation is a readiness gate only, never the closing itself** -
   `PrepareFiscalYearClosingCommand` validates every one of the Fiscal Year's own `FiscalPeriod`s has
   `Status == Closed` (`FISCAL_YEAR_HAS_OPEN_PERIODS`) and no `JournalEntry` referencing any of those periods
   is still `Draft` (`FISCAL_YEAR_HAS_DRAFT_ENTRIES`); if both pass, `FiscalYear.Status` becomes
   `PendingClose`. **This sprint does not implement actually closing a year** (rolling `ClosingBalance`s
   forward into a new year's `OpeningBalance`, locking it permanently) - that is Phase 7's own separately
   listed, still-future "Financial Closing" feature; conflating the two here would silently expand this
   sprint's own explicit scope.
10. **The first real cross-module event consumption from a Foundation sprint that predates this one by ten
    days** - `InventoryTransactionPosted`/`InventoryValuePosted`/`InventoryCostAdjusted` are today
    Inventory-Domain-local events (`ERP.Modules.Inventory.Domain.Transactions.Events`/`...Costing.Events`),
    **not** shared-BuildingBlocks-hosted like `RfScanCommandDispatched`/`ApprovalOutcomeAnnounced` - a real
    gap `InventoryFinanceReadiness.md`'s own text anticipated but did not close. This sprint closes it the
    **exact same way Put-away's own RF integration closed the identical gap for RF Device Foundation**:
    additive, mirrored notifications hosted in `ERP.BuildingBlocks.Application.Inventory`
    (`InventoryTransactionPosted`/`InventoryValuePosted`/`InventoryCostAdjusted`, same field shapes),
    published by Inventory's own existing Application-layer handlers (`PostReceiptAsync`/`PostIssueAsync`/
    `PostAdjustmentAsync`, the Cost Recalculation handler, `CreateCostAdjustmentCommandHandler`) **alongside**
    their own unchanged internal domain-event raise - no existing Inventory behavior, test, or internal event
    changes. Finance's own `InventoryEventHandlers` (Application layer) reference only the shared
    BuildingBlocks contracts, never `ERP.Modules.Inventory.Domain` - the same "zero project reference to the
    owning module's Domain/Infrastructure" guarantee every prior Foundation-event consumer in this platform
    (Put-away, Picking, Wave, Cross Dock) already holds for RF Device.
11. **Automatic posting resolves its two Accounts via `PostingRule`, never a hardcoded Account** - on each
    shared event, Finance's handler looks up an **Active** `PostingRule` for `(EventType, Direction)` (the
    event's own `Direction` for `InventoryTransactionPosted`; `null` Direction for
    `InventoryValuePosted`/`InventoryCostAdjusted`, which have no direction concept). **No rule configured,
    or no usable monetary amount on the event** (`InventoryTransactionPosted.UnitCost` is null for Issue
    transactions - cost is derived later by Cost Recalculation, a real, already-documented platform gap, not
    invented here) **means the event is silently skipped, logged, never posted with an invented amount** -
    mirrors this platform's own repeated "documented gap, not silently invented" discipline exactly.
    `InventoryValuePosted`/`InventoryCostAdjusted` always carry a usable amount (`AverageCost`×
    `OnHandQuantity`/`Amount` respectively) and are the practical primary posting trigger this sprint, with
    `InventoryTransactionPosted` (Receipts only, where `UnitCost` is populated) as a secondary one.
12. **Purchase and Sales integration is realized transitively through Inventory's own events, never a direct
    link** - satisfying "Inventory, Sales and Purchase remain independent of Finance" for all three modules
    simultaneously: neither Purchase nor Sales gains any new dependency on Finance (they already post
    through Inventory's own `IInventoryPostingService`, unchanged), and Finance never gains a dependency on
    Purchase or Sales either - a Purchase Goods Receipt's or a future Sales Shipment's eventual financial
    effect is realized only because Inventory itself already raises `InventoryTransactionPosted` for the
    stock movement each one causes. This is the structural reading of "Integrate with: Purchase, Sales" -
    integration is real and automatic, but exists entirely one hop removed, through Inventory, never direct.
13. **All postings occur through Finance's own commands, never a bypass** - `CreateJournalEntryCommand`/
    `PostJournalEntryCommand` are the *only* way a `LedgerBalance` row is ever mutated, whether the caller is
    a Finance Manager's manual entry or Finance's own internal event handler creating one automatically -
    the same command path, no second/internal-only posting mechanism exists (mirrors Put-away's/Picking's own
    "manual and automated paths share one command" discipline, applied here to postings instead of RF scans).
14. **No Workflow-module approval routing this sprint** - manual Journal Entry Create/Post/Reverse are
    direct, permission-gated Finance Manager actions; a future Voucher/approval-routed posting flow remains
    out of scope, mirroring every Master-Data-shaped feature's own "no Workflow" precedent in this platform
    (a Journal Entry here is closer to a direct professional action than a multi-party business-approval
    document).

## Constraints

- `FiscalYear.Code`/`StartDate`/`EndDate` immutable after Create; periods are auto-generated only, no manual
  Period Create/Delete command exists.
- `JournalEntry.FiscalPeriodId` and every Line's `AccountId` are immutable after Create - correcting either
  is Reverse-and-recreate, never edit-in-place (mirrors this platform's own "never mutate a posted document"
  convention already established for Purchase Order/Sales Order revisions).
- This sprint introduces **zero** new cross-module HTTP port - `IAccountRepository` is reused same-module
  unchanged; the only new cross-module surface is the three mirrored BuildingBlocks-hosted Inventory
  notifications, consumed entirely in-process via MediatR, never HTTP - identical in kind to every prior
  Foundation-event consumption in this platform.
- Finance never calls `IInventoryPostingService` or any Inventory-shaped port, and never receives one to
  call - Inventory's own Stock Ledger remains completely independent of whether Finance is even installed.

## Dependencies

- Chart of Accounts (`IAccountRepository`, reused unchanged - same module, direct DI; `IsPostingAllowed`/
  `Status`/`AccountGroup` all now genuinely enforced for the first time).
- Inventory Finance Readiness, indirectly, via three new shared `ERP.BuildingBlocks.Application.Inventory.*`
  notifications - **no** project reference to `ERP.Modules.Inventory.*` anywhere in Finance.
- Audit (`IAuditableCommand` on every command).
- Permission module (new `Finance.FiscalYear.*`/`Finance.FiscalPeriod.*`/`Finance.PostingRule.*`/
  `Finance.JournalEntry.*`/`Finance.LedgerBalance.*` permissions).
- Explicitly **not** a dependency: Purchase, Sales (Business Rule 12), Workflow, Voucher/AR/AP (none exist
  yet - this sprint is their future foundation, not their consumer).

## Workflow

```
FiscalYear:  (Open, periods generated) --> Open --PrepareClosing (all periods Closed, no Draft entries)--> PendingClose
FiscalPeriod: Open <-> Locked --Close--> Closed --Reopen--> Open
JournalEntry: (Create, balanced, Account checks pass) --> Draft --Post--> Posted --Reverse--> (unchanged, a new reversing entry is Posted separately)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `Finance.FiscalYear.Create` | Open a Fiscal Year |
| `Finance.FiscalYear.Read` | Read/search Fiscal Years and Periods |
| `Finance.FiscalYear.PrepareClosing` | Run the Year Closing Preparation readiness check |
| `Finance.FiscalPeriod.Close` | Close an Open/Locked Period |
| `Finance.FiscalPeriod.Lock` | Lock an Open Period |
| `Finance.FiscalPeriod.Reopen` | Reopen a Locked/Closed Period (separate, more sensitive permission) |
| `Finance.PostingRule.Create` | Create a Posting Rule |
| `Finance.PostingRule.Read` | Read/search Posting Rules |
| `Finance.PostingRule.Update` | Update a Posting Rule's Accounts |
| `Finance.PostingRule.Deactivate` | Deactivate a Posting Rule |
| `Finance.JournalEntry.Create` | Create a Draft Journal Entry |
| `Finance.JournalEntry.Read` | Read/search Journal Entries |
| `Finance.JournalEntry.Post` | Post a Draft Journal Entry |
| `Finance.JournalEntry.Reverse` | Reverse a Posted Journal Entry |
| `Finance.LedgerBalance.Read` | Read Ledger Balances and the Trial Balance |

Automatic postings triggered by Inventory events reuse `CreateJournalEntryCommand`/`PostJournalEntryCommand`
internally via a system actor - no separate "automatic posting" permission exists, mirroring every prior
"manual and automated share one command" precedent.

## Required Data

FiscalYear: `Id`,`TenantId`,`CompanyId`,`Code`,`StartDate`,`EndDate`,`Status`,audit columns.
FiscalPeriod (owned): `Id`,`PeriodNumber`,`StartDate`,`EndDate`,`Status`.
PostingRule: `Id`,`TenantId`,`CompanyId`,`EventType`,`Direction`(nullable),`DebitAccountId`,`CreditAccountId`,`IsActive`,audit columns.
JournalEntry: `Id`,`TenantId`,`CompanyId`,`FiscalPeriodId`,`PostingDate`,`Description`,`SourceReferenceType`(nullable),`SourceReferenceId`(nullable),`Status`,audit columns.
JournalEntryLine (owned): `Id`,`AccountId`,`DebitAmount`,`CreditAmount`,`CurrencyId`(nullable),`Description`(nullable).
LedgerBalance: `Id`,`TenantId`,`CompanyId`,`AccountId`,`FiscalPeriodId`,`OpeningBalance`,`PeriodDebitTotal`,`PeriodCreditTotal`,`ClosingBalance`.

## API Candidates

- `POST /api/v1/finance/fiscal-years` / `GET .../fiscal-years` / `GET .../fiscal-years/{id}`
- `POST /api/v1/finance/fiscal-years/{id}/prepare-closing`
- `POST /api/v1/finance/fiscal-years/{id}/periods/{periodId}/close|lock|reopen`
- `POST /api/v1/finance/posting-rules` / `GET .../posting-rules` / `GET .../posting-rules/{id}` / `PUT .../posting-rules/{id}` / `POST .../posting-rules/{id}/deactivate`
- `POST /api/v1/finance/journal-entries` / `GET .../journal-entries` / `GET .../journal-entries/{id}` / `POST .../journal-entries/{id}/post` / `POST .../journal-entries/{id}/reverse`
- `GET /api/v1/finance/ledger-balances?accountId=&fiscalPeriodId=`
- `GET /api/v1/finance/trial-balance?fiscalPeriodId=`

## Database Candidates

`finance.FiscalYear`/`finance.FiscalPeriod`/`finance.PostingRule`/`finance.JournalEntry`/
`finance.JournalEntryLine`/`finance.LedgerBalance` - same schema as `Account`, same-module FKs only
(`JournalEntryLine.AccountId`→`Account`, `JournalEntry.FiscalPeriodId`→`FiscalPeriod`,
`LedgerBalance.AccountId`/`FiscalPeriodId`), no cross-module FK.

## Acceptance Criteria

- Given a Fiscal Year Opened with `PeriodCount = 12` over one calendar year, then 12 `FiscalPeriod`s exist,
  each `Status == Open`, spanning the full year with no gaps/overlaps.
- Given a second `OpenFiscalYearCommand` whose date range overlaps an existing Fiscal Year for the same
  Company, then rejected.
- Given a Journal Entry with lines summing Debit 100/Credit 90, when Created, then
  `JOURNAL_ENTRY_NOT_BALANCED` is thrown.
- Given a Journal Entry line referencing an Account with `IsPostingAllowed == false`, when Created, then
  `ACCOUNT_NOT_POSTING_ALLOWED` is thrown.
- Given a Draft Journal Entry, when Posted, then `LedgerBalance` rows exist/are updated for every distinct
  Account+Period the entry touched, and `Status == Posted`.
- Given a Posted Journal Entry, when Reversed, then a new, separate Posted Journal Entry exists with every
  Debit/Credit swapped, and the original's own `Status == Reversed` (unchanged Lines).
- Given a Fiscal Year with one Period still `Open`, when Prepare Closing is called, then
  `FISCAL_YEAR_HAS_OPEN_PERIODS` is thrown.
- Given an `InventoryTransactionPosted` (shared) notification for a Receipt with a populated `UnitCost` and
  an Active `PostingRule` configured for `(InventoryTransactionPosted, In)`, then a balanced, Posted Journal
  Entry is created automatically, traceable via `SourceReferenceType = "Inventory.InventoryTransaction"`.
- Given the same notification with no matching `PostingRule`, then no Journal Entry is created and no
  exception propagates back to Inventory (Inventory must never know or care whether Finance is installed).
- Given a Trial Balance query for a Period with postings, then `sum(Debit totals) == sum(Credit totals)`
  across every returned row.

## Edge Cases

- An `InventoryTransactionPosted` notification whose computed `PostingDate` (event-processing time) falls
  outside every existing `FiscalPeriod` for that Company (e.g. no Fiscal Year opened yet, or a gap between
  years): silently skipped and logged - never auto-creates a Fiscal Year/Period on the fly.
- Multiple Inventory events referencing the same `(AccountId, FiscalPeriodId)` in quick succession: each
  posting independently updates the same `LedgerBalance` row - no batching, no race-prone read-then-write
  outside the posting transaction (the update happens inside `PostJournalEntryCommandHandler`'s own
  `SaveChangesAsync`, relying on `RowVersion` optimistic concurrency like every other aggregate in this
  platform if two postings ever raced, which is not specially engineered against beyond that standard
  guarantee this sprint).
- `InventoryValuePosted`/`InventoryCostAdjusted` for a Product/Warehouse with zero configured `PostingRule`:
  same silent-skip-and-log treatment as `InventoryTransactionPosted`'s own no-rule case.

## Unit Test

- `FiscalYearTests`: Create guards (overlap rejection, period generation correctness), `PrepareClosing`
  guards (open periods, draft entries).
- `FiscalPeriodTests` (via `FiscalYear`'s own public API): Close/Lock/Reopen transitions.
- `PostingRuleTests`: Create guards (Account validation, one-active-per-event-direction uniqueness).
- `JournalEntryTests`: balance guard, Account-posting-allowed/Active guards, Post/Reverse transitions,
  Reverse produces a correctly-swapped new entry.
- `LedgerBalanceTests`: closing-balance computation for each `AccountGroup`'s own normal-balance direction.

## Integration Test

- `FiscalYearRepositoryTests`/`JournalEntryRepositoryTests`/`PostingRuleRepositoryTests`/
  `LedgerBalanceRepositoryTests`: round-trip persistence.
- `GeneralLedgerPermissionTests`: reflection-based, every new permission.
- `GeneralLedgerCompanyGuardTests`: cross-company isolation across all five aggregates.
- `JournalEntryPipelineEndToEndTests`: full Create→Post→Reverse lifecycle; balance/Account guard rejections;
  Trial Balance correctness across multiple entries.
- `InventoryEventAutoPostingIntegrationTests`: publishes a real (shared, mirrored) `InventoryTransactionPosted`/
  `InventoryValuePosted`/`InventoryCostAdjusted` through MediatR and asserts the correct automatic Journal
  Entry was created and posted (or correctly skipped when no rule/period matches).
- A parallel, additive integration test in Inventory's own test suite confirming its existing
  `PostReceiptAsync`/etc. still raise their own original internal domain events unchanged, in addition to
  now also publishing the new shared notification (proving the mirrored-publish is additive, not a
  replacement).

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `FiscalYears/`, `PostingRules/`, `JournalEntries/`, `LedgerBalances/` folders inside the existing
`ERP.Modules.Finance.*` projects, sibling to `Accounts/`. New shared contracts in
`ERP.BuildingBlocks.Application.Inventory`: `InventoryTransactionPosted`, `InventoryValuePosted`,
`InventoryCostAdjusted` (field-for-field mirrors of Inventory's own Domain events), mirroring
`RfDevice.RfScanCommandDispatched`'s own placement rationale exactly. Inventory's existing Application-layer
posting/costing handlers gain one additional `IPublisher.Publish(new SharedXxx(...))` call each, alongside
their own unchanged internal `RaiseDomainEvent` - purely additive, no existing Inventory test assertion
changes.

## Aggregate shapes

`FiscalYear` (header) owns `FiscalPeriod[]` - mirrors `PickList`/`PickListLine`. `JournalEntry` (header) owns
`JournalEntryLine[]` - same shape. `PostingRule`/`LedgerBalance` are flat, Company-owned, no owned children -
same shape as `Bin`/`WarehouseTask`.

## CQRS shape

Commands: `OpenFiscalYearCommand`, `PrepareFiscalYearClosingCommand`, `CloseFiscalPeriodCommand`,
`LockFiscalPeriodCommand`, `ReopenFiscalPeriodCommand`, `CreatePostingRuleCommand`,
`UpdatePostingRuleCommand`, `DeactivatePostingRuleCommand`, `CreateJournalEntryCommand`,
`PostJournalEntryCommand`, `ReverseJournalEntryCommand`. Queries: `GetFiscalYearByIdQuery`,
`SearchFiscalYearsQuery`, `GetPostingRuleByIdQuery`, `SearchPostingRulesQuery`,
`GetJournalEntryByIdQuery`, `SearchJournalEntriesQuery`, `GetLedgerBalancesQuery`, `GetTrialBalanceQuery`.

## Cross-module event subscription

`InventoryTransactionPostedHandler`/`InventoryValuePostedHandler`/`InventoryCostAdjustedHandler`
(`INotificationHandler<DomainEventNotification<Shared...>>`, Application layer, referencing only
`ERP.BuildingBlocks.Application.Inventory`, never `ERP.Modules.Inventory.*`) - each resolves the current Open
`FiscalPeriod` for the event's Company/date, looks up an Active `PostingRule`, and if both resolve plus a
usable amount exists, calls `ISender` with the exact same `CreateJournalEntryCommand`/
`PostJournalEntryCommand` a manual UI action would use (Business Rule 13) - zero duplicated posting logic
between manual and automatic paths.

## Module boundary confirmation

`module-boundary-standard.md`'s "Finance Module" section gains "Fiscal Year/Period, Posting Rule, Journal
Entry, Ledger Balance" under Owns (Account already listed there since Chart of Accounts). Its "May Read"
list gains nothing new (Inventory is consumed via event, not a read call). Zero project reference from
`ERP.Modules.Finance.*` to `ERP.Modules.Inventory.*`, `ERP.Modules.Purchase.*`, or `ERP.Modules.Sales.*`
anywhere - confirmed via direct grep once implemented, mirroring every prior Foundation-event consumer's own
verification step.

## Integration Points (future sprints, not built now)

- Voucher/AR/AP will be the next real consumers of `JournalEntry`/`PostingRule`, posting through the exact
  same `CreateJournalEntryCommand`/`PostJournalEntryCommand` this sprint establishes.
- Financial Closing (Phase 7's own separately-listed future feature) is where a `FiscalYear` actually closes
  - rolling every Account's own final `ClosingBalance` into the next year's `OpeningBalance` and locking the
  year permanently. This sprint's `PrepareFiscalYearClosingCommand` only validates readiness.
- Sales has no Inventory-Issue-triggering Shipment-to-stock-posting path fully wired yet in every case; once
  it is, this sprint's own `InventoryTransactionPosted` subscription already covers it with zero Finance-side
  change, since Finance never distinguishes *which* upstream module caused an Inventory posting (Business
  Rule 12).
- A Product/Warehouse-level (not just EventType/Direction-level) `PostingRule` granularity - e.g. different
  GL accounts per Product Category - is not built this sprint; today's rule keys are coarse (one rule per
  EventType+Direction per Company). A future sprint could add optional `ProductCategoryId`/`WarehouseId`
  scoping to `PostingRule` without changing its own aggregate shape, only adding more specific optional match
  keys evaluated before the coarse fallback.

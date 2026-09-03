# Finance Module

Owns Phase 7's Finance scope. The first sprint delivered **Chart of Accounts** (structural only); the second
delivered **General Ledger** (Journal Entry posting, Fiscal Year/Period, Posting Rule, Ledger Balance); the
third delivered **Journal** (Journal Type classification + Journal Register report); the fourth delivered
**Voucher** (an approvable source document - Payment/Receipt/Contra/Journal - that posts through General
Ledger's own already-complete Journal Entry pipeline once its Workflow approval is Approved); the fifth
delivered **Accounts Payable** (Supplier Invoice with Three-Way Matching, Payment Status/Aging, Credit/Debit
Notes, Vendor Statement); this sixth sprint delivers **Accounts Receivable** (Customer Invoice matched
against Sales' own Invoice Request, Collection Status/Aging, Credit/Debit Notes, Customer Statement - the
structural mirror image of Accounts Payable, on the opposite ledger side, both posting through Voucher's
own existing pipeline, never General Ledger directly); the seventh delivered **Cash Management**; the eighth
delivered **Bank Management**; the ninth delivered **Budget Management**; the tenth delivered
**Fixed Asset Management** (Asset Master/Category lifecycle Draft→Acquired→InService→Disposed/Retired,
Capitalization/Disposal posting exclusively through Voucher's own existing pipeline, never General Ledger
directly); the eleventh delivered **Depreciation Management** (Straight-Line/Declining Balance/
Double Declining Balance/Units of Production calculation, Depreciation Schedule/Run, posting exclusively
through Voucher's own existing pipeline, plus an additive Fixed Asset Disposal netting enhancement); this
twelfth sprint delivers **Financial Closing** (Period/Year Closing orchestration with a Closing Readiness
Checklist and Workflow-backed approval, wrapping the pre-existing `FiscalYear` transitions rather than
duplicating them, plus a Cash/Bank Period Closing enforcement gap closed) -
Exchange Difference, Tax Posting, Financial Dashboard, and Financial Reports (this file's own final section
below) have since all been completed too - **Phase 7 - Finance is now closed in full** (see `PROGRESS.md`/
`CHANGELOG.md`).

Chart of Accounts was a **Foundation** sprint, following the exact "minimal capability shipped standalone,
ahead of its consumers" precedent Phase 3.5 (Attachment Foundation), Phase 4.5 (Inventory Stock Ledger
Foundation), and Phase 6's own Bin / Location Management already established: no Journal Entry, AP/AR, or
posting logic of any kind existed in this module at that point. See
`docs/specifications/usecases/finance/ChartOfAccounts.md` for its full Business Analysis. **General Ledger
(this sprint) is Phase 7's first real-money feature** - see `docs/specifications/usecases/finance/
GeneralLedger.md` and this file's own "General Ledger" section below.

## Why this is a brand-new top-level module

`ERP.Modules.Finance` is scaffolded from scratch (four projects — `.Domain`/`.Application`/`.Infrastructure`/
`.Api` — plus `tests/Finance/ERP.Modules.Finance.{UnitTests,IntegrationTests}`), a new `finance` schema,
registered in `ERP.slnx`, and wired into `src/Host/ERP.WebHost` — mirroring `ERP.Modules.WarehouseManagement`'s
own scaffolding exactly, since it is the most recent prior example of a top-level module built from scratch
in this platform.

## Aggregate

**`Account`** (Company-owned, `finance` schema) — `AccountCode` (unique per Company, immutable)/`AccountName`
(mutable)/`AccountGroup` (Asset/Liability/Equity/Revenue/Expense, immutable — the five classic double-entry
classifications)/`AccountCategory` (a finer classification, mutable but validated consistent with its own
`AccountGroup` — `ACCOUNT_CATEGORY_GROUP_MISMATCH` otherwise; renamed from the original `AccountType` per the
2026-07-25 Amendment)/`AccountType` (a new, even more granular classification one tier below
`AccountCategory`, mutable but validated consistent with its own `AccountCategory` —
`ACCOUNT_TYPE_CATEGORY_MISMATCH` otherwise)/`ParentAccountId` (nullable self-reference, mutable
only via a dedicated `Reparent` command, never `Update`)/`IsPostingAllowed` (declared-only this sprint, not
yet enforced by anything)/`CurrencyId` (optional, validated when set)/`Status`
(`Active`⇄`Inactive`→`Closed`, the last terminal)/`EffectiveDate`/`ClosingDate` (set only by `Close`)/
`Remark`.

### Self-referencing hierarchy — reused, not reinvented

`Account`'s multi-level tree reuses Organization's own `Department` hierarchy pattern exactly (nullable
`ParentDepartmentId`/`ParentAccountId`, no materialized path or closure table, unlimited depth, a dedicated
`Reparent` command separate from `Update`, a `CANNOT_BE_OWN_PARENT` guard) — this platform's only prior
precedent for a self-referencing business hierarchy, and the first time it has been reused by a second
module.

### Real domain validation, not two independent enums

A child Account's `AccountGroup` must equal its parent's own `AccountGroup`
(`ACCOUNT_GROUP_MUST_MATCH_PARENT`), checked at both Create (when a `ParentAccountId` is supplied) and
Reparent — an Asset-group Account can never be nested under a Liability-group parent. `AccountCategory` must
belong to exactly one `AccountGroup` (e.g. `CurrentAsset`/`FixedAsset`/`OtherAsset` → `Asset`;
`CurrentLiability`/`LongTermLiability` → `Liability`; `OwnerEquity`/`RetainedEarnings` → `Equity`;
`OperatingRevenue`/`OtherRevenue` → `Revenue`; `CostOfGoodsSold`/`OperatingExpense`/`OtherExpense` →
`Expense`). `AccountType`, in turn, must belong to exactly one `AccountCategory` (e.g.
`Cash`/`Bank`/`AccountsReceivable`/`Inventory`/`PrepaidExpense`/`OtherCurrentAsset` → `CurrentAsset`; see
`docs/specifications/usecases/finance/ChartOfAccounts.md`'s Amendment for the full mapping) — the true
three-tier hierarchy `AccountGroup` → `AccountCategory` → `AccountType` a commercial Chart of Accounts needs,
all three stored explicitly on the aggregate (never derived-only at read time).

### Structural, not transactional

`IsPostingAllowed` is stored and returned by every read, but nothing in this sprint enforces it — no Journal
Entry exists to check it against. This is the honest reading of the sprint's own "No posting logic"
architecture rule: the field exists because a future Journal/Voucher feature will need it, not because this
sprint pretends to use it already.

### Closing Account is a distinct, permanent lifecycle state

`Active` ⇄ `Inactive` is a reversible toggle (`Activate`/`Deactivate`); `Close` is a separate, one-way,
terminal transition (`ClosingDate` set) — deliberately not a third value of the same reversible switch. A
`Closed` Account is fully immutable to every other command (`ACCOUNT_CLOSED_IMMUTABLE`).

## Cross-module validation

One new local port (this module's own copy, per the established no-shared-library convention —
`module-boundary-standard.md`), backed by an HTTP call to the owning module's own public REST API:

- `ICurrencyValidationService` → `GET /api/v1/master/currencies/{id}` (MasterData Currency module) — an
  identical shape to Purchase's/Sales'/Inventory's own existing copies.

**No new Organization/Company port** — Company integration is purely structural via
`CompanyOwnedAggregateRoot<Guid>`/`ICurrentUserContext.CompanyId`, exactly like every other Company-owned
aggregate in this platform (`Bin`, `WarehouseTask`, `PickList`, etc.), none of which re-validates its own
ambient `CompanyId` against Organization's API either.

## Multi-level Account Tree

`GetAccountTreeQuery` is a computed read — loads every Account for the caller's Company (flat), then
assembles the parent/child tree in memory, returning a nested DTO rooted at every Account with no parent (or
a caller-supplied starting `AccountId`). No materialized/cached tree state is persisted — mirrors this
platform's own repeated "computed read, never stored state" convention (Wave Picking's own Consolidated Pick
View/Zone Picking/Route Optimization).

## Permissions

`Finance.Account.Create` / `.Read` / `.Update` / `.Reparent` / `.Activate` / `.Deactivate` / `.Close` —
owning-module-named, no central registry (reflection-based permission tests, the same convention every
other module uses).

## Database

`finance.Account` — new schema, new module. `UX_Account_Company_Code` (unique per Company, not globally),
plus indexes on `TenantId`/`CompanyId`/`ParentAccountId`/`AccountGroup`/`Status`. No physical FK to
MasterData's Currency table — `CurrencyId` is a loosely-validated `Guid?` checked at write time via
`ICurrencyValidationService`, per `module-boundary-standard.md`. Migration `AddAccountCategory`
(2026-07-25) renamed the original `AccountType` column to `AccountCategory` and added a new, granular
`AccountType` column — no data loss, every existing row's original `AccountType` value became its
`AccountCategory` value unchanged.

## API

`POST /api/v1/finance/accounts`, `GET .../accounts`, `GET .../accounts/{id}`, `GET .../accounts/tree`,
`PUT .../accounts/{id}`, `POST .../accounts/{id}/reparent|activate|deactivate|close`.

## Frontend

`frontend/src/modules/finance/accounts/` — `AccountListView.vue` (search, Create/Edit/Reparent dialogs,
inline Activate/Deactivate/Close actions) and `AccountTreeView.vue` (a read-only tree browser using
PrimeVue's `Tree` component — this platform's first hierarchical-tree UI). Mounted at `/finance/accounts`
and `/finance/accounts/tree`.

## Tests

20 unit tests (`AccountTests` — Create guards, Group/Category and Category/Type consistency, Group/Parent
consistency, self-parent rejection, Status transitions, Closed-immutability guards) + 23 integration tests
(`AccountRepositoryTests`, `AccountPermissionTests`, `AccountCompanyGuardTests`, `AccountPipelineEndToEndTests`
— full lifecycle, duplicate-Code rejection scoped per Company, Group/Category, Category/Type and Group/Parent
mismatch rejection, Closed-immutability across every mutating command, Account Tree assembly across a
multi-level hierarchy).

## Known gap - closed as of the General Ledger sprint

Phase 3.4's own Security Hardening (MFA, OIDC federation, Argon2id password hashing, rate limiting, CORS
allow-listing, security headers, account lockout) was incomplete when Chart of Accounts shipped, despite
being a documented Phase 7 prerequisite — Chart of Accounts itself is structural master data with no
monetary transaction surface, so that sprint proceeded anyway. **Rate Limiting/CORS/Security Headers,
Argon2id password hashing, and Account Lockout have since all shipped** (three separate Security Hardening
sprints, 2026-07-26/27) — General Ledger (this sprint), Phase 7's first real-money feature, proceeded only
after that gate closed. MFA and OIDC external IdP federation remain separate, larger, not-started sprints,
but are not required before Journal/Voucher/AP/AR either, per the explicit decision that triggered the
Account Lockout sprint.

## Integration Points (future sprints, not built now)

- Voucher/AR/AP will be the next real consumers of `JournalEntry`/`PostingRule` (General Ledger, this
  sprint, is the first real consumer of `IsPostingAllowed`/`AccountGroup` - see its own section below).
- A Company-level "functional/base currency" field does not exist on Organization's `Company` aggregate —
  Account's own "unset `CurrencyId` = functional currency" convention is honest but unresolved.
- Deeper cycle detection on `Reparent` (beyond direct self-parent) remains an accepted, documented gap,
  mirroring `Department`'s own identical limitation.

---

## General Ledger (Phase 7, 2026-07-27)

Second Phase 7 sprint, and this platform's first real-money Finance feature. Five new aggregates, all inside
this same module (`Domain/FiscalYears/`, `Domain/PostingRules/`, `Domain/JournalEntries/`,
`Domain/LedgerBalances/`), reusing `Account`/`IAccountRepository` same-module, no HTTP hop.

### Aggregates

**`FiscalYear`** (Company-owned, owns `FiscalPeriod[]` - this module's second header/owned-lines shape after
`Account`... actually `Account` is flat; this is the module's first) - `Code`/`StartDate`/`EndDate`
(immutable, rejects overlap with another Fiscal Year in the same Company), `Status` (`Open`→`PendingClose`).
**Year Opening** generates a configurable count of periods (default 12) at Create. **`FiscalPeriod`** (owned)
- `PeriodNumber`/`StartDate`/`EndDate`, `Status` (`Open`⇄`Locked`→`Closed`, `Reopen` gated by its own,
separate, more sensitive permission). A `JournalEntry` may post only into an `Open` Period.

**`PostingRule`** (Company-owned, flat) - `EventType`/`Direction` (nullable) → `DebitAccountId`/
`CreditAccountId` (both validated `IsPostingAllowed`/`Active`/same-Company). At most one Active rule per
`(EventType, Direction)` per Company - this is the *only* place any Account is ever named for automatic
posting; nothing in code hardcodes one.

**`JournalEntry`** (Company-owned, owns `JournalEntryLine[]`) - `FiscalPeriodId`/`PostingDate`/`Description`/
optional `SourceReferenceType`/`SourceReferenceId` (polymorphic traceability, same convention as
`WarehouseTask`), `Status` (`Draft`→`Posted`→`Reversed`). `Create` requires ≥2 Lines, each exactly Debit-or-
Credit, the whole entry balanced, and every Line's Account `IsPostingAllowed`/`Active` - **the real
enforcement Chart of Accounts' own spec explicitly deferred to "a future Journal/Voucher feature," now
closed**. `Post` (re-checks the Period is still `Open`) updates `LedgerBalance`. `Reverse` creates a new,
separate Posted entry with every Line's Debit/Credit swapped - the original is marked `Reversed`, never
mutated or deleted.

**`LedgerBalance`** (Company-owned, flat, one row per `(AccountId, FiscalPeriodId)`) - the one aggregate in
this feature maintaining incrementally-updated state rather than a computed read (a deliberate divergence
from this platform's own repeated "computed read, never stored state" convention - a General Ledger balance
is genuinely too expensive to replay from full posting history on every read). `ClosingBalance` computed
from the posting Account's own `AccountGroup` normal-balance direction; `OpeningBalance` carried forward from
the prior period's own `ClosingBalance` (0 for an Account's first period). **Trial Balance**
(`GetTrialBalanceQuery`) is a computed read over this, asserting `sum(Debit) == sum(Credit)` across every
row for one Period.

### Year Closing Preparation is a readiness gate only

`PrepareFiscalYearClosingCommand` validates every Period is `Closed` and no Draft `JournalEntry` remains,
then marks the year `PendingClose` - it never rolls balances forward or locks the year permanently. That
remains Phase 7's own separately-listed, still-future **Financial Closing** feature, deliberately not
conflated with this one.

### Automatic posting from Inventory's own pre-existing events - the one architecture decision worth flagging

Inventory's Phase 5.8 "Inventory Finance Readiness" sprint built `InventoryTransactionPosted`/
`InventoryValuePosted`/`InventoryCostAdjusted` specifically anticipating a future Finance consumer - but they
were Inventory-Domain-local events, not shared-BuildingBlocks-hosted like `RfScanCommandDispatched`, a real
gap that sprint's own text anticipated but did not close. This sprint closes it the **exact same way
Put-away's own RF integration closed the identical gap for RF Device Foundation**: three new, additive,
field-mirrored notifications in `src/Shared/ERP.BuildingBlocks.Application/Inventory/`, published by
Inventory's own existing Application-layer handlers/services **alongside** their unchanged internal domain
events (via an optional, DI-resolved `IPublisher` parameter, so every pre-existing Inventory test call site
that constructs these types manually keeps compiling unchanged - production DI still resolves the real
`IPublisher` normally). Enum fields on the shared contracts became plain strings, since
`ERP.BuildingBlocks.Application` cannot reference Inventory's own Domain enum types.

Finance's own `InventoryTransactionPostedHandler`/`InventoryValuePostedHandler`/`InventoryCostAdjustedHandler`
(referencing only `ERP.BuildingBlocks.Application.Inventory`, never `ERP.Modules.Inventory.*`) resolve the
current Open `FiscalPeriod` and an Active `PostingRule` via a shared `AutomaticPostingResolver`, then post
through the **exact same** `CreateJournalEntryCommand`/`PostJournalEntryCommand` a manual UI action would
use. **No amount is ever invented** - a missing `PostingRule`, an unresolvable `FiscalPeriod`, or an Issue
transaction's null `UnitCost` (cost not yet derived by Cost Recalculation) is silently skipped and logged;
any exception the posting pipeline itself raises is caught and logged too, **never propagated back to
Inventory**, which must never know or care whether Finance is even installed.

### Purchase and Sales integration is transitive only

Neither Purchase nor Sales gains any new dependency on Finance (both already post through Inventory's own
`IInventoryPostingService`, unchanged), and Finance gains no dependency on either - satisfying "Inventory,
Sales and Purchase remain independent of Finance" for all three simultaneously. Confirmed via direct grep:
zero project references from `ERP.Modules.Finance.*` to `ERP.Modules.Inventory.*`/`ERP.Modules.Purchase.*`/
`ERP.Modules.Sales.*` anywhere.

### No Workflow-module approval routing

Manual Journal Entry Create/Post/Reverse are direct, permission-gated Finance Manager actions, mirroring the
Master-Data-shaped precedent rather than the transactional-document-with-approval one.

### Permissions

`Finance.FiscalYear.Create/Read/PrepareClosing`, `Finance.FiscalPeriod.Close/Lock/Reopen`,
`Finance.PostingRule.Create/Read/Update/Deactivate`, `Finance.JournalEntry.Create/Read/Post/Reverse`,
`Finance.LedgerBalance.Read` (15 total).

### API

`POST/GET /api/v1/finance/fiscal-years`, `GET /{id}`, `POST /{id}/prepare-closing`,
`POST /{id}/periods/{periodId}/close|lock|reopen`; `POST/GET .../posting-rules`, `GET/PUT /{id}`,
`POST /{id}/deactivate`; `POST/GET .../journal-entries`, `GET /{id}`, `POST /{id}/post|reverse`;
`GET .../ledger-balances`, `GET .../trial-balance`.

### Frontend

`frontend/src/modules/finance/{fiscal-years,posting-rules,journal-entries,ledger-balances}/` - Fiscal Year
list (Create, Prepare Closing) and detail (Period table with inline Close/Lock/Reopen), a flat Posting Rule
list, Journal Entry list (dynamic Lines editor with a running Debit/Credit total) and detail (Post/Reverse),
and a Trial Balance view (Period picker, a client-side Debit=Credit check) - mounted under `/finance/*`.

### Migration

`AddGeneralLedger` - adds `FiscalYear`/`FiscalPeriod`/`PostingRule`/`JournalEntry`/`JournalEntryLine`/
`LedgerBalance` to the existing `finance` schema; no existing table altered.

### Tests

50 new unit tests (`FiscalYearTests`/`PostingRuleTests`/`JournalEntryTests`/`LedgerBalanceTests`) + 74 new
integration tests (round-trip persistence for all four new repositories, reflection-based permission tests,
cross-Company isolation, a full Create→Post→Reverse pipeline, and a real MediatR-driven automatic-posting
test asserting correct posting or correct skip). One additive Inventory-side test confirms the mirrored
publish happens alongside Inventory's own unchanged internal event. A dedicated security review of the
Create/Post handlers, cross-Company reference validation, and the automatic-posting resolver's fail-safe
behavior found no findings. Zero regressions across the full solution (1975 tests, 51 assemblies) -
including Inventory's own full pre-existing suite (179 unit + 206 integration), confirmed unchanged.

## Journal (Phase 7, 2026-08-01)

Third Phase 7 sprint - classification and reporting layered on top of General Ledger's own already-complete
`JournalEntry` Create/Post/Reverse, not a rebuild of it. See
`docs/specifications/usecases/finance/Journal.md`.

### JournalEntryType

One new enum (`General`/`Adjustment`/`Opening`/`Closing`/`Reversal`) and one new immutable-after-Create
property, `JournalEntry.JournalType` - orthogonal to `Status`. Manual `Create` defaults to `General` when
omitted (matches every pre-existing automatic-posting call site, zero change needed there);
`Reversal` is system-reserved (`JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED` if a caller supplies it) - only
`CreateReversal` produces it, regardless of the original entry's own Type.

### Journal Register

`GetJournalRegisterQuery`/`IJournalRegisterReadStore` - a second, total-bearing read-model over the same
`JournalEntry`/`JournalEntryLine` tables `SearchJournalEntries` already reads. Filterable by Fiscal Period,
`PostingDate` range, `JournalType`, `Status`, and/or Account (matches if any Line references it); returns
rows plus Debit/Credit/Count totals across the **entire** filtered set, not one page - the one capability
`SearchJournalEntries` does not provide. Reuses the pre-existing `Finance.JournalEntry.Read` permission - no
new permission for a read-only view over an aggregate already gated by it.

### Migration

`AddJournalType` - adds `JournalEntry.JournalType` (`int NOT NULL DEFAULT 0`) plus its own index to the
existing `finance` schema; every pre-existing row defaults to `General`, no data loss, no other table
touched.

### API

`GET /api/v1/finance/journal-entries` gains an optional `journalType` filter; `POST .../journal-entries`
gains an optional `journalType` field; new `GET .../journal-entries/register`.

### Frontend

Journal Entry list/create dialog gained a Journal Type filter/selector; Journal Entry detail displays it;
new `frontend/src/modules/finance/journal-entries/views/JournalRegisterView.vue` mounted at
`/finance/journal-register` - filterable register table with a Debit/Credit/Count totals footer, mirroring
`TrialBalanceView`'s own footer pattern.

### Tests

New unit tests in `JournalEntryTests` (default-to-General, Reversal-rejection, and reversal-always-produces-
Reversal across every original Type) + new integration tests in `JournalRegisterQueryTests` (Type/Account
filtering, footer-totals correctness, inverted-date-range empty result) and an extended
`GeneralLedgerPermissionTests` (the new Register endpoint) - Finance module total confirmed live via a full
`dotnet test ERP.slnx` run: 60 unit + 78 integration tests, zero regressions anywhere in the solution.
Frontend `npm run type-check`/`npm run build` both 0 errors.

## Voucher (Phase 7, 2026-08-02)

Fourth Phase 7 sprint. See `docs/specifications/usecases/finance/Voucher.md`. **Voucher owns the accounting
document and its approval; Journal owns the accounting entry; Ledger owns the balance - Voucher never
updates a balance directly.** This is Finance's first sprint integrating with Workflow (approval) and
Attachment (supporting documents), both reused entirely unchanged via the exact same patterns Purchase
Order/Sales Order already established platform-wide.

### Aggregate

**`Voucher`** (Company-owned, owns `VoucherLine[]` - identical shape to `JournalEntry`/`JournalEntryLine`) -
`VoucherNumber` (unique per Company, caller-supplied, immutable)/`VoucherType`
(`Payment`/`Receipt`/`Contra`/`Journal`, immutable)/`FiscalPeriodId` (must be `Open` at Create, reuses
`FiscalPeriodResolution.RequireOpenAsync`)/`PostingDate`/`Description`/`Status`
(`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed`)/`SourceReferenceType`/`SourceReferenceId`
(polymorphic, same convention as `JournalEntry`'s own pair - populated by Reverse)/`WorkflowInstanceId`
(nullable)/`JournalEntryId` (nullable, set only once `Posted` - the *only* place a Voucher ever touches a
balance-affecting object, and even then only by reference)/`RejectionReason` (nullable). `Create` requires
≥2 balanced Lines (`VOUCHER_NOT_BALANCED`), each exactly Debit-or-Credit
(`VOUCHER_LINE_MUST_BE_DEBIT_OR_CREDIT`) - identical invariant shape to `JournalEntry`.

### Workflow integration - the only path to Posted/Rejected

`Submit` (`Draft`→`PendingApproval`) starts an approval instance via a **Finance-local**
`IWorkflowService`/`HttpWorkflowService` (own copy, HTTP call to Workflow's own
`POST /api/v1/core/workflow`, named HttpClient `"Finance.IWorkflowService"` to avoid
`AddHttpClient<TClient,TImpl>`'s type-name-only collision with Purchase's/Sales'/Inventory's own copies) -
byte-for-byte the same pattern `SubmitPurchaseOrderCommandHandler` already uses. **There is no Finance-side
approve/reject endpoint** - `VoucherWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`
(the pre-existing, shared `ERP.BuildingBlocks.Application.Workflow` notification) is the *only* place
`Voucher.Post()`/`Reject()` are called, mirroring `PurchaseOrderWorkflowOutcomeHandler` exactly. On a final
Approval, it delegates to `VoucherPostingService`, which builds `JournalEntryLineRequest[]` straight from the
Voucher's own Lines and posts through the *exact same* `CreateJournalEntryCommand`/`PostJournalEntryCommand`
a manual Journal Entry or an automatic Inventory posting already use (`SourceReferenceType = "Finance.Voucher"`
for traceability), then calls `voucher.Post(journalEntryId, actorId)` - a `Guid` reference only, never a
balance mutation itself. Approve/Reject actions are performed by the frontend calling Workflow's own generic
`PATCH /api/v1/core/workflow/{id}/approve|reject` directly, gated by Workflow's own pre-existing
`Workflow.Approve`/`Workflow.Reject` policies - no Finance-specific approve/reject permission exists.

### Reverse

Mirrors `JournalEntry.Reverse` exactly: `Voucher.CreateReversal` builds a new Voucher (`Draft`, every Line's
Debit/Credit swapped, `VoucherNumber = "REV-" + original`); `ReverseVoucherCommandHandler` then reverses the
*original's own* `JournalEntryId` through the pre-existing `ReverseJournalEntryCommand` (General Ledger's own
reversal mechanism, completely unchanged), Posts the reversal directly (skipping approval - a
system-generated correction of an already-approved original needs no second approval, the same reasoning
`JournalEntry.Reverse` already applies), then marks the original `Reversed`. `Voucher.Post` deliberately
accepts two predecessor states (`PendingApproval` for the normal path, `Draft` for this reversal path).

### Attachment integration - frontend-only

No backend dependency at all - `AttachmentFile` is entity-agnostic by design. The Voucher detail page embeds
the pre-existing, generic `AttachmentPanel.vue` with `entity-type="Finance.Voucher"`, identical to Purchase
Order's own embed.

### Permissions

`Finance.Voucher.Create/Read/Submit/Reverse` (4 total) - no Finance-specific approve/reject permission
(Workflow's own `Workflow.Approve`/`Workflow.Reject` gate that action, per the Purchase Order precedent).

### API

`POST/GET /api/v1/finance/vouchers`, `GET /{id}`, `POST /{id}/submit`, `POST /{id}/reverse`. Approve/Reject:
Workflow's own pre-existing `PATCH /api/v1/core/workflow/{workflowInstanceId}/approve|reject`, called
directly by the frontend using the Voucher's own `workflowInstanceId`.

### Frontend

`frontend/src/modules/finance/vouchers/` - a list view (Voucher Type/Status/Fiscal Period filters, a
dynamic Lines editor with a running Debit/Credit total in the Create dialog) and a detail view
(Submit/Approve/Reject/Reverse actions, an embedded `AttachmentPanel`) - mounted under `/finance/vouchers*`,
wired into the existing "Finance" nav section; `npm run type-check`/`npm run build` both 0 errors.

### Migration

`AddVoucher` - adds `Voucher`/`VoucherLine` to the existing `finance` schema (including a unique
`(CompanyId, VoucherNumber)` index); no existing table altered.

### Tests

18 new Finance unit tests (`VoucherTests` - Create guards, Submit/AttachWorkflowInstance/Post-from-both-
predecessor-states/Reject transitions, CreateReversal/MarkReversed) + 14 new Finance integration tests
(`VoucherRepositoryTests`, `VoucherPermissionTests`, `VoucherCompanyGuardTests`,
`VoucherPipelineEndToEndTests` - a real MediatR-container-driven Create→Submit→
`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipeline asserting a real, Posted JournalEntry/
LedgerBalance; a Reject path asserting zero JournalEntry created; a Reverse path asserting the reversal
Voucher/JournalEntry/LedgerBalance triple). Finance module total confirmed live via a full
`dotnet test ERP.slnx` run: 78 unit + 92 integration tests, zero regressions anywhere in the solution
(2028 total across 51 assemblies). A dedicated security review confirmed: zero project reference from
`ERP.Modules.Finance.*` to `ERP.Modules.Workflow.*`/`ERP.Modules.Attachment.*` anywhere; `LedgerBalance` is
never referenced anywhere under `Vouchers/`; company isolation (`EnsureBelongsToCompany`) is applied on
every caller-suppliable-id load path.

## Accounts Payable (Phase 7, 2026-08-02)

Fifth Phase 7 sprint. See `docs/specifications/usecases/finance/AccountsPayable.md`. **AP owns supplier
liabilities; AP creates accounting vouchers through Finance's own existing services (`CreateVoucherCommand`/
`VoucherPostingService`); AP never updates General Ledger directly; Journal Posting remains entirely inside
Finance.** First AP sprint - no rebuild of Chart of Accounts/General Ledger/Journal/Voucher.

### Aggregates

**`SupplierInvoice`** (Company-owned, owns `SupplierInvoiceLine[]`) - `InvoiceNumber` (unique per Company)/
`SupplierId` (validated exists/Active via a new Finance-local `ISupplierValidationService`)/`PurchaseOrderId`/
`GoodsReceiptId` (both nullable)/`PayableAccountId` (the AP control Account each Invoice credits)/
`FiscalPeriodId`/`InvoiceDate`/`DueDate`/`Status`
(`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→`Cancelled`)/`MatchStatus`
(`NotMatched`/`Matched`/`Variance`)/`WorkflowInstanceId`/`VoucherId` (the *only* balance-affecting reference
this aggregate ever stores)/`PaidAmount`. Unlike `JournalEntry`/`VoucherLine`, a Line carries no Debit/Credit
split - every Line is implicitly the Debit side, with `PayableAccountId` always the Credit side.
**`SupplierNote`** (Company-owned, owns `SupplierNoteLine[]`) - one aggregate with a `NoteType`
(`Credit`/`Debit`) discriminator, mirroring `Voucher`'s own "one aggregate + Type enum" shape; must
reference an `Approved` `SupplierInvoice`.

### Three-Way Matching (header-total level)

`ThreeWayMatchingService`, run once at Submit: compares the Invoice against its linked Purchase Order/Goods
Receipt via a new Finance-local `IPurchaseDocumentValidationService` (HTTP, mirrors
`ICurrencyValidationService`'s own pattern - zero project reference to `ERP.Modules.Purchase.*`).
`Matched` requires the Purchase Order `Approved`, same Supplier, total within `0.01` tolerance, and (if
linked) the Goods Receipt `Received` for the same Purchase Order; any mismatch or unreachable reference
degrades to `Variance` - never blocks Submit, a flag for the human Approver. No Purchase Order linked at
all is `NotMatched` (a legitimate standalone-invoice case). Line-level Product/Quantity reconciliation is a
deliberately deferred future enhancement (`GoodsReceiptLine` carries no pricing at all - only
`PurchaseOrderLine` does).

### Workflow integration - reused entirely unchanged from the Voucher sprint

`Submit` starts an approval instance via Finance's own **pre-existing** `IWorkflowService` (no new
Workflow-integration code this sprint) with `documentType = "SupplierInvoiceApproval"`/
`"SupplierNoteApproval"`. New `SupplierInvoiceWorkflowOutcomeHandler`/`SupplierNoteWorkflowOutcomeHandler`
(both `INotificationHandler<ApprovalOutcomeAnnounced>`, the pre-existing shared notification) are the
*only* place `Approve()`/`Reject()` are ever called - identical shape to `VoucherWorkflowOutcomeHandler`.
On a final Approval, both delegate to a new `AccountsPayablePostingService`, which builds
`VoucherLineRequest[]`, calls the **pre-existing** `CreateVoucherCommand` (`VoucherType.Journal`,
`VoucherNumber = "AP-" + InvoiceNumber` / `"SN-" + NoteNumber`), then the **pre-existing**
`VoucherPostingService.PostAsync` directly - posting the Voucher immediately from `Draft`, skipping
Voucher's own Submit/Workflow-approval step entirely, since the Invoice's/Note's own approval already
authorized it (`Voucher.Post` already accepts both `PendingApproval` and `Draft` predecessors, the same
allowance its own system-generated Reverse already relies on). **AP never calls
`CreateJournalEntryCommand`/`PostJournalEntryCommand` or touches `LedgerBalance` anywhere** - confirmed via
direct grep, zero references under `AccountsPayable/`.

### Credit Note / Debit Note posting shapes - structural mirror images

Credit Note: Debit `PayableAccountId` (reduces the liability) / Credit each Note Line (reverses the
original expense). Debit Note: Debit each Note Line / Credit `PayableAccountId` (increases the liability) -
identically shaped to a fresh Invoice posting. `AccountsPayablePostingService.BuildDebitShapedLines`/
`BuildCreditShapedLines` implement the two shapes once, shared by Invoice and both Note types.

### Payment Status / Aging / Vendor Statement

`RecordPayment(amount)` tracks `PaidAmount` only (`AP_PAYMENT_EXCEEDS_OUTSTANDING` guard) -
`PaymentStatus` (`Unpaid`/`PartiallyPaid`/`Paid`) is computed, never stored. It does **not** create a
Payment Voucher/move cash this sprint - a documented, deliberately deferred Integration Point (Cash/Bank
remain Backlog). **Aging** (`GetAccountsPayableAgingQuery`) and **Vendor Statement**
(`GetVendorStatementQuery`) are both computed reads, never stored state - Aging nets in every Approved
Credit/Debit Note against its own Invoice before bucketing by `DueDate`; Vendor Statement lists every
Approved Invoice/Note for one Supplier chronologically with a running balance.

### Attachment integration - frontend-only, identical to Voucher's own precedent

`AttachmentPanel.vue` embedded with `entity-type="Finance.SupplierInvoice"`/`"Finance.SupplierNote"` - zero
backend Attachment dependency.

### Permissions

`Finance.SupplierInvoice.Create/Read/Submit/RecordPayment/Cancel`,
`Finance.SupplierNote.Create/Read/Submit`, `Finance.AccountsPayable.Read` (9 total) - no AP-side
approve/reject permission (Workflow's own `Workflow.Approve`/`Workflow.Reject` gate that action, per the
Voucher precedent).

### API

`POST/GET /api/v1/finance/supplier-invoices`, `GET /{id}`, `POST /{id}/submit`,
`POST /{id}/record-payment`, `POST /{id}/cancel`; `POST/GET .../supplier-notes`, `GET /{id}`,
`POST /{id}/submit`; `GET .../accounts-payable/aging?asOfDate=`,
`GET .../accounts-payable/vendor-statement?supplierId=&dateFrom=&dateTo=`.

### Frontend

`frontend/src/modules/finance/{supplier-invoices,supplier-notes,accounts-payable}/` - Supplier Invoice list
(Type/Status/Payment-Status filters, a dynamic Lines editor) and detail (Submit/Approve/Reject/Record
Payment/Cancel actions, an embedded `AttachmentPanel`); Supplier Note list/detail (same Submit/Approve/
Reject shape); an Aging report (As-Of-Date picker, per-Supplier bucket table with a Total footer); a Vendor
Statement report (Supplier/date-range filters, running-balance table) - all mounted under
`/finance/supplier-invoices*`/`/finance/supplier-notes*`/`/finance/accounts-payable/*`, wired into the
existing "Finance" nav section; `npm run type-check`/`npm run build` both 0 errors.

### Migration

`AddAccountsPayable` - adds `SupplierInvoice`/`SupplierInvoiceLine`/`SupplierNote`/`SupplierNoteLine` to the
existing `finance` schema (including unique `(CompanyId, InvoiceNumber)`/`(CompanyId, NoteNumber)` indexes);
no existing table altered.

### Tests

24 new Finance unit tests (`SupplierInvoiceTests`, `SupplierNoteTests` - Create guards, Submit/Approve/
Reject/Cancel/RecordPayment transitions and guards, `PaymentStatus` computation) and 38 new Finance
integration tests (`SupplierInvoiceRepositoryTests`, `AccountsPayablePermissionTests` - reflection-based,
every new permission; `AccountsPayableCompanyGuardTests`; `ThreeWayMatchingServiceTests` - Matched/Variance/
NotMatched against a mocked `IPurchaseDocumentValidationService`; `SupplierInvoicePipelineEndToEndTests` - a
real MediatR-container-driven Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Approved pipeline
asserting a real Voucher/JournalEntry/LedgerBalance, a Reject path creating no Voucher, RecordPayment, and a
Credit Note pipeline asserting its own reversing Voucher; `AccountsPayableAgingQueryTests`/
`VendorStatementQueryTests` - bucket/running-balance correctness and empty-result cases). One additive fix
to the pre-existing `VoucherPipelineEndToEndTests`' own test DI container (registering the new AP services
so MediatR can construct every `INotificationHandler<ApprovalOutcomeAnnounced>` when that test publishes
the shared notification - each new AP handler still correctly no-ops on `TargetModule` mismatch). Finance
module total confirmed live via a full `dotnet test ERP.slnx` run: 102 unit + 130 integration tests, zero
regressions anywhere in the solution (2090 total across 51 assemblies). A dedicated security review
confirmed: zero project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Purchase.*`/
`ERP.Modules.Supplier.*` anywhere; `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are
never referenced anywhere under `AccountsPayable/`; company isolation applied on every
caller-suppliable-id load path.

## Accounts Receivable (Phase 7, 2026-08-02)

Sixth Phase 7 sprint - the structural mirror image of Accounts Payable, on the opposite ledger side. See
`docs/specifications/usecases/finance/AccountsReceivable.md`. **AR owns customer receivables; AR creates
accounting vouchers through Finance's own existing services (`CreateVoucherCommand`/`VoucherPostingService`);
AR never updates General Ledger directly; Journal Posting remains entirely inside Finance.**

### Aggregates

**`CustomerInvoice`** (Company-owned, owns `CustomerInvoiceLine[]` - mirrors `SupplierInvoice`'s own shape)
- `InvoiceNumber` (unique per Company)/`CustomerId` (validated exists/Active via a new Finance-local
`ICustomerValidationService`)/`InvoiceRequestId` (nullable)/`ReceivableAccountId` (the AR control Account
each Invoice debits)/`Status` (`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→
`Cancelled`)/`MatchStatus` (`NotMatched`/`Matched`/`Variance`)/`VoucherId` (the only balance-affecting
reference ever stored)/`ReceivedAmount` (drives a computed `CollectionStatus`). Unlike `JournalEntry`/
`VoucherLine`, a Line carries no Debit/Credit split - every Line is implicitly the **Credit** (Revenue)
side, with `ReceivableAccountId` always the **Debit** side - the exact structural mirror of
`SupplierInvoiceLine` (Debit lines/Credit `PayableAccountId`), since Receivable is an Asset (normal Debit
balance) where Payable is a Liability (normal Credit balance). **`CustomerNote`** - one aggregate with a
`NoteType` (`Credit`/`Debit`) discriminator, mirroring `SupplierNote`'s own shape; must reference an
`Approved` `CustomerInvoice`.

### Invoice Request Matching - not a three-way match

`InvoiceRequestMatchingService`, run once at Submit: compares the Invoice against its linked `InvoiceRequest`
via a new Finance-local `ISalesDocumentValidationService` (HTTP, mirrors
`IPurchaseDocumentValidationService`'s own pattern - zero project reference to `ERP.Modules.Sales.*`).
**Not a three-way match like Accounts Payable's own PurchaseOrder+GoodsReceipt pattern** - Sales' own
`InvoiceRequest` (discovered already carrying a class-doc comment explicitly naming it "the source document
Finance's future Accounts Receivable will consume") is already a purpose-built, single AR source document
combining `SalesOrderId`+`ShipmentId`+`CustomerId` at its own `Approved` gate - the direct Sales-side
equivalent of Purchase Order's own "Approved = ready to invoice against". `Matched` requires the Invoice
Request `Approved`, same Customer, and total within `0.01` tolerance of its own `RequestedAmount`; any
mismatch degrades to `Variance` - never blocks Submit. No Invoice Request linked at all is `NotMatched` (a
legitimate standalone-invoice scenario).

### Workflow integration reused entirely unchanged from the Voucher sprint

Identical shape to Accounts Payable: new `CustomerInvoiceWorkflowOutcomeHandler`/
`CustomerNoteWorkflowOutcomeHandler` (both `INotificationHandler<ApprovalOutcomeAnnounced>`) are the only
place `Approve()`/`Reject()` are ever called; on final Approval both delegate to a new
`AccountsReceivablePostingService`, which calls the pre-existing `CreateVoucherCommand`
(`VoucherType.Journal`, `VoucherNumber = "AR-" + InvoiceNumber` / `"CN-" + NoteNumber`) then the pre-existing
`VoucherPostingService.PostAsync` directly - posting immediately from `Draft`, skipping Voucher's own
Submit/Workflow-approval step (the Invoice's/Note's own approval already authorized it).

### Credit Note / Debit Note posting shapes - the mirror image of Accounts Payable's own shapes

Credit Note: Credit `ReceivableAccountId` (reduces the asset) / Debit each Note Line (reverses the original
revenue). Debit Note: Debit `ReceivableAccountId` (increases the asset) / Credit each Note Line - identically
shaped to a fresh Invoice posting. `AccountsReceivablePostingService.BuildDebitShapedLines`/
`BuildCreditShapedLines` implement the two shapes once, shared by Invoice+Debit Note and Credit Note
respectively.

### Collection Status / Aging / Customer Statement

`RecordCollection(amount)` tracks `ReceivedAmount`/computed `CollectionStatus`
(`Uncollected`/`PartiallyCollected`/`Collected`) only (`AR_COLLECTION_EXCEEDS_OUTSTANDING` guard) - does
**not** create a Receipt Voucher/move cash this sprint, the identical scope boundary Accounts Payable's own
`RecordPayment` already established. **Aging** (`GetAccountsReceivableAgingQuery`) and **Customer Statement**
(`GetCustomerStatementQuery`) are both computed reads, never stored state - mirror `AccountsPayableAgingReadStore`/
`VendorStatementReadStore` exactly, on the receivable side.

### Attachment integration - frontend-only, identical to Voucher's/AP's own precedent

`AttachmentPanel.vue` embedded with `entity-type="Finance.CustomerInvoice"`/`"Finance.CustomerNote"` - zero
backend Attachment dependency.

### Permissions

`Finance.CustomerInvoice.Create/Read/Submit/RecordCollection/Cancel`,
`Finance.CustomerNote.Create/Read/Submit`, `Finance.AccountsReceivable.Read` (9 total) - no AR-side
approve/reject permission (Workflow's own `Workflow.Approve`/`Workflow.Reject` gate that action).

### API

`POST/GET /api/v1/finance/customer-invoices`, `GET /{id}`, `POST /{id}/submit`,
`POST /{id}/record-collection`, `POST /{id}/cancel`; `POST/GET .../customer-notes`, `GET /{id}`,
`POST /{id}/submit`; `GET .../accounts-receivable/aging?asOfDate=`,
`GET .../accounts-receivable/customer-statement?customerId=&dateFrom=&dateTo=`.

### Frontend

`frontend/src/modules/finance/{customer-invoices,customer-notes,accounts-receivable}/` - list/detail views
for both documents (mirroring the Supplier Invoice/Note pages exactly), an Aging report, a Customer
Statement report, mounted under `/finance/customer-invoices*`/`/finance/customer-notes*`/
`/finance/accounts-receivable/*`, wired into the existing "Finance" nav section; `npm run type-check`/
`npm run build` both 0 errors.

### Migration

`AddAccountsReceivable` - adds `CustomerInvoice`/`CustomerInvoiceLine`/`CustomerNote`/`CustomerNoteLine` to
the existing `finance` schema (including unique `(CompanyId, InvoiceNumber)`/`(CompanyId, NoteNumber)`
indexes); no existing table altered.

### Tests

24 new Finance unit tests (`CustomerInvoiceTests`, `CustomerNoteTests`) and 38 new Finance integration tests
(`CustomerInvoiceRepositoryTests`, `AccountsReceivablePermissionTests`, `AccountsReceivableCompanyGuardTests`,
`InvoiceRequestMatchingServiceTests`, `CustomerInvoicePipelineEndToEndTests` - a real
MediatR-container-driven Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Approved pipeline
asserting a real Voucher/JournalEntry/LedgerBalance, a Reject path, RecordCollection, a Cancel path, and a
Credit Note pipeline; `AccountsReceivableAgingQueryTests`/`CustomerStatementQueryTests`). Two additive fixes
to the pre-existing `VoucherPipelineEndToEndTests`'/`SupplierInvoicePipelineEndToEndTests`' own test DI
containers (registering the new AR services so MediatR can construct every
`INotificationHandler<ApprovalOutcomeAnnounced>` when those tests publish the shared notification - each new
AR handler still correctly no-ops on `TargetModule` mismatch). Finance module total confirmed live via a
full `dotnet test ERP.slnx` run: 126 unit + 168 integration tests, zero regressions anywhere in the solution
(2152 total across 51 assemblies). A dedicated security review confirmed: zero project reference from
`ERP.Modules.Finance.*` to `ERP.Modules.Sales.*`/`ERP.Modules.Customer.*` anywhere;
`LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced anywhere under
`AccountsReceivable/`; company isolation applied on every caller-suppliable-id load path.

## Cash Management (Phase 7, 2026-08-02)

Seventh Phase 7 sprint. See `docs/specifications/usecases/finance/CashManagement.md`. **Cash owns Cash
Accounts and Cash Transactions only - Cash never updates General Ledger directly, Journal Posting remains
entirely inside Finance**, via Voucher's own already-complete Create/Post pipeline - the same architecture
AP/AR already established for their own postings.

### Aggregates

**`CashAccount`** (Company-owned, flat) - `AccountCode`(unique per Company)/`AccountName`/`CashAccountType`
(`Cash`/`Bank`/`PettyCash`)/`LinkedGlAccountId` (a Chart of Accounts Account, validated
`IsPostingAllowed`/`Active`)/`CurrencyId`/`Custodian` (plain string, meaningful only for `PettyCash` - no HR
module exists yet to reference)/`OpeningBalance`/`Status` (`Active`⇄`Inactive`→`Closed`). **`CashTransaction`**
(Company-owned, flat) - `TransactionNumber`(unique per Company)/`CashAccountId`/`TransactionType`
(`Receipt`/`Payment`/`TransferOut`/`TransferIn`/`Adjustment`)/`Amount`/`CounterpartAccountId`/`IsIncrease`
(implied for Receipt/Payment/Transfer, caller-supplied for Adjustment)/`Status`
(`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed` - identical shape to `VoucherStatus`)/
`VoucherId` (the only balance-affecting reference ever stored, mirroring `Voucher.JournalEntryId`).

### Manual approval vs. immediate posting

Manual Receipt/Payment/Adjustment go through Cash's own Submit/Workflow approval, byte-for-byte the same
pattern Voucher established: `CashTransactionWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`
is the only place `Post()`/`Reject()` are called from that path, delegating to `CashPostingService` (builds a
2-line Voucher via the pre-existing `CreateVoucherCommand`/`VoucherPostingService.PostAsync`). **A Cash
Transfer posts immediately through exactly one shared Voucher, skipping Submit/Workflow entirely** - a
Transfer only ever moves money between this Company's own Cash Accounts, never externally, and a two-sided
document has no single natural Workflow approver the way a one-sided Receipt/Payment does; both the
`TransferOut` and `TransferIn` sides Post with the same `VoucherId`. **AP Payment creates Cash Payment, AR
Collection creates Cash Receipt**: `RecordSupplierInvoicePaymentCommand`/`RecordCustomerInvoiceCollectionCommand`
each gained a required `CashAccountId`/date parameter and now call the new
`CashTransactionAutoPostingService.PostAsync`, Posting immediately - the Invoice's own approval already
authorized the payment/collection, the same reasoning AP/AR's own Voucher postings already apply.

### Reverse

Mirrors `Voucher.CreateReversal` exactly - flips `IsIncrease`, prefixes `TransactionNumber` with `REV-`,
reverses the original's own Voucher through the pre-existing `ReverseVoucherCommand`. **A Transfer's linked
pair is reversed together in one call** - `ReverseCashTransactionCommandHandler` finds the pair via
`GetTransferPairAsync` and reverses both with the same reversal `VoucherId`, since both sides shared one
Voucher at Post time.

### Cash Reconciliation and Cash Closing

**`CashReconciliation`** (owns `CashReconciliationLine[]`, mirrors `Voucher`/`VoucherLine`'s own shape) -
`Create` builds one uncleared Line per Posted, not-yet-reconciled Cash Transaction as of the Statement Date;
`ToggleLine` flips a Line's own cleared flag; `Complete` asserts `ClearedBalance == StatementBalance` within
a `0.01` tolerance (the same tolerance AP/AR's own matching services use), then marks every cleared Line's
own Cash Transaction Reconciled. **`CashPeriodClosing`** ("Cash Closing") is a readiness-gate-only record,
one per `(CashAccountId, FiscalPeriodId)`, mirroring `PrepareFiscalYearClosingCommand`'s own pattern -
requires a Completed Reconciliation covering the Period's own End Date and no remaining open Cash
Transactions; never rolls a balance forward itself.

### Permissions

`Finance.CashAccount.Create/Read/Update/Activate/Deactivate/Close` (6),
`Finance.CashTransaction.Create/Read/Submit/Reverse` (4), `Finance.CashReconciliation.Create/Read/Update/Complete`
(4), `Finance.CashClosing.Create` (1) - 15 total. No Finance-specific approve/reject permission (Workflow's
own policies gate that, per the Voucher precedent).

## Bank Management (Phase 7, 2026-08-23)

Eighth Phase 7 sprint. See `docs/specifications/usecases/finance/BankManagement.md`. **Bank Management owns
Bank Accounts, Bank Transactions, Bank Statements, and Bank Reconciliations only - Bank never updates General
Ledger directly, Journal Posting remains entirely inside Finance**, via Voucher's own already-complete
Create/Post pipeline. Bank is Cash Management's structural sibling (same lifecycle/posting/reversal shape),
not a rebuild under a new name - it introduces two capabilities Cash never needed (idempotent CSV Bank
Statement Import, statement-driven Reconciliation Matching) and carries zero compile-time coupling to `Cash/`.

### Aggregates

**`BankAccount`** (Company-owned, flat) - `AccountCode`(unique per Company)/`AccountName`/`BankName`/
`BranchName`/`AccountNumber` (masked `****`+last4 in every list/search DTO)/`Iban`/`SwiftCode`/
`LinkedGlAccountId` (a Chart of Accounts Account, validated `IsPostingAllowed`/`Active`)/`CurrencyId`/
`OpeningBalance`/`OpeningBalanceDate`/`Status` (`Active`⇄`Inactive`→`Closed`). **`BankTransaction`**
(Company-owned, flat) - `TransactionNumber`(unique per Company)/`BankAccountId`/`TransactionType`
(`Deposit`/`Withdrawal`/`TransferOut`/`TransferIn`/`Fee`/`Interest` - two more than `CashTransactionType`,
since bank statements routinely carry bank-initiated Fee/Interest lines)/`Amount`/`CounterpartAccountId`/
`IsIncrease` (always resolved from Type - unlike Cash's own `Adjustment`, every Bank Transaction Type carries
an inherent direction)/`Status` (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed` -
identical shape to `CashTransactionStatus`)/`VoucherId` (the only balance-affecting reference ever stored)/
`BankStatementLineId` (set only once matched).

### Manual approval vs. immediate posting

Manual Deposit/Withdrawal/Fee/Interest go through Bank's own Submit/Workflow approval, byte-for-byte the same
pattern Cash established: `BankTransactionWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`
is the only place `Post()`/`Reject()` are called from that path, delegating to `BankPostingService` (a sibling
of `CashPostingService`, not shared code - builds a 2-line Voucher via the pre-existing
`CreateVoucherCommand`/`VoucherPostingService.PostAsync`). **A Bank Transfer posts immediately through
exactly one shared Voucher, skipping Submit/Workflow entirely** - identical rationale to Cash Transfer; both
the `TransferOut` and `TransferIn` sides Post with the same `VoucherId`.

### Reverse

Mirrors `CashTransaction.CreateReversal` exactly - flips `IsIncrease`, prefixes `TransactionNumber` with
`REV-`, reverses the original's own Voucher through the pre-existing `ReverseVoucherCommand`. A Transfer's
linked pair is reversed together in one call, identical mechanism to Cash.

### Bank Statement Import

**`BankStatement`** (owns `BankStatementLine[]`, immutable/append-only once Imported) - import is idempotent
by construction: `ImportSourceHash = SHA256(BankAccountId, PeriodStartDate, PeriodEndDate, file bytes)` under
a unique `(CompanyId, BankAccountId, ImportSourceHash)` index makes a byte-identical re-upload a no-op
returning the existing Statement; each Line's own
`LineHash = SHA256(BankAccountId, LineDate, Amount, ExternalReference, Description)` is deduplicated per Bank
Account across every prior Statement under a `(CompanyId, BankAccountId, LineHash)` unique index. CSV only
this sprint (columns: Date, Description, Amount, Reference).

### Bank Reconciliation and Bank Closing

**`BankReconciliation`** (owns `BankReconciliationLine[]`) - richer than `CashReconciliation`'s own
caller-typed-balance toggle: `Create` **auto-matches** the Statement's own unmatched Lines against this Bank
Account's Posted, not-yet-reconciled Bank Transactions (amount + date within ±3 days + reference, or a
unique amount+date candidate; ambiguous matches are left `Unmatched`, never guessed). `MatchLine` (manual
match) and `CreateReconciliationAdjustment` (posts a real Fee/Interest Bank Transaction through
`BankPostingService` for a Line with no plausible match, e.g. an undocumented bank fee) resolve the
remainder. `Complete` asserts `ClearedBalance == StatementBalance` within the same `0.01` tolerance
Cash/AP/AR use, then marks every matched Line's own Bank Transaction Reconciled. **`BankPeriodClosing`**
("Bank Closing") is a readiness-gate-only record, one per `(BankAccountId, FiscalPeriodId)`, mirroring
`CashPeriodClosing`'s own pattern exactly.

### Permissions

`Finance.BankAccount.Create/Read/Update/Activate/Deactivate/Close` (6),
`Finance.BankTransaction.Create/Read/Submit/Reverse` (4), `Finance.BankStatement.Import/Read` (2),
`Finance.BankReconciliation.Create/Read/Match/Adjust/Complete` (5), `Finance.BankClosing.Create` (1) - 18
total. No Finance-specific approve/reject permission (Workflow's own policies gate that, per the Cash/Voucher
precedent).

### Deferred (documented, out of scope this sprint)

Bank<->Cash Account transfers (both remain same-kind-only); OFX/MT940/direct bank-API statement fetch (CSV
only); enforcing `BankPeriodClosing` as a hard gate against new Bank Transaction Create (readiness record
only, same gap `CashPeriodClosing` carries); multi-currency FX revaluation; configurable auto-match
tolerance (hardcoded ±3 days/exact amount).

### API

`POST/GET /api/v1/finance/cash-accounts`, `GET /{id}`, `GET /{id}/balance`, `PUT /{id}`,
`POST /{id}/activate|deactivate|close`; `POST /api/v1/finance/cash-transactions/receipts|payments|transfers|adjustments`,
`GET .../cash-transactions`, `GET /{id}`, `GET .../register`, `POST /{id}/submit`, `POST /{id}/reverse`;
`POST/GET /api/v1/finance/cash-reconciliations`, `GET /{id}`, `POST /{id}/lines/{cashTransactionId}/toggle`,
`POST /{id}/complete`; `POST /api/v1/finance/cash-closings`.

### Frontend

`frontend/src/modules/finance/{cash-accounts,cash-transactions,cash-reconciliation}/` - a Cash Account list
(Create/Activate/Deactivate/Close) and detail view (with a live Cash Balance), a Cash Transaction list (one
Create dialog per kind - Receipt/Payment/Transfer/Adjustment) and detail view (Submit/Approve/Reject/Reverse),
and a Cash Reconciliation page (start a Reconciliation, toggle cleared Lines, Complete, then Close the Cash
Period) - mounted under `/finance/cash-accounts*`/`/finance/cash-transactions*`/`/finance/cash-reconciliation*`,
wired into the existing "Finance" nav section; `npm run type-check`/`npm run build` both 0 errors.

### Migration

`AddCashManagement` - adds `CashAccount`/`CashTransaction`/`CashReconciliation`/`CashReconciliationLine`/
`CashPeriodClosing` to the existing `finance` schema (including unique `(CompanyId, AccountCode)`/
`(CompanyId, TransactionNumber)`/`(CompanyId, CashAccountId, FiscalPeriodId)` indexes); no existing table
altered.

### Tests

41 new Finance unit tests (`CashAccountTests`, `CashTransactionTests`, `CashReconciliationTests`,
`CashPeriodClosingTests`) and 44 new Finance integration tests (`CashAccountRepositoryTests`,
`CashTransactionRepositoryTests`, `CashPermissionTests`, `CashCompanyGuardTests`, `CashPipelineEndToEndTests`
- a real MediatR-container-driven Receipt Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted
pipeline asserting a real Voucher/JournalEntry/LedgerBalance, a Reject path, a Transfer pipeline asserting
one shared Voucher and a joint Reverse, an Adjustment pipeline, and a Reconciliation→Complete pipeline).
Additive fixes to the pre-existing `VoucherPipelineEndToEndTests`'/`SupplierInvoicePipelineEndToEndTests`'/
`CustomerInvoicePipelineEndToEndTests`' own test DI containers (registering the new Cash services so MediatR
can construct `CashTransactionWorkflowOutcomeHandler` when those tests publish the shared
`ApprovalOutcomeAnnounced` notification - it still correctly no-ops on `TargetModule` mismatch), plus
`RecordPayment`/`RecordCollection` assertions extended to confirm a Posted Cash Payment/Receipt is also
created. Finance module total confirmed live via a full `dotnet test ERP.slnx` run: 167 unit + 212
integration tests, zero regressions anywhere in the solution (2237 total across 51 assemblies). A dedicated
security review confirmed: zero reference to `LedgerBalance`/`CreateJournalEntryCommand`/
`PostJournalEntryCommand` anywhere under the new `Cash/` folders; company isolation applied on every
caller-suppliable-id load path.

## Budget Management (Phase 7, 2026-08-27)

Ninth Phase 7 sprint. See `docs/specifications/usecases/finance/BudgetManagement.md`. **Budget owns planning
and control data only - Actual amounts are always derived, read-only, from the pre-existing `LedgerBalance`
projection; Budget never writes to General Ledger, Journal, or Voucher, and never creates a Journal Entry**,
the same "owns the document, never the balance" boundary Voucher's own spec established for itself relative
to Journal/Ledger.

### Aggregates

**`BudgetDefinition`** (Company-owned aggregate root) - `Name`/`FiscalYearId`(immutable)/`Scenario`
(`Baseline`/`Optimistic`/`Pessimistic`/`Revised` - a classification enum, not a master-data aggregate,
mirroring `Account.AccountGroup`'s own precedent)/`Status`
(`Draft`→`PendingApproval`→`Approved`/`Rejected`; `Approved`→`Frozen`; `Frozen`→`Revising`)/`Description`/
`WorkflowInstanceId`/`RejectionReason`. Owns `BudgetVersion[]`. **`BudgetVersion`** (owned entity) -
`VersionNumber`(monotonic)/`Status`(`Draft`/`PendingApproval`/`Approved`/`Rejected`/`Frozen`/`Superseded`)/
`IsCurrent`(exactly one non-`Superseded` Version current per Definition)/`CreatedFromVersionId`(set on
Revision)/`RowVersion`. Every prior Version is retained forever, never deleted, once superseded. Owns
`BudgetLine[]`. **`BudgetLine`** (owned entity) - `AccountId`(posting-allowed/Active guard)/`FiscalPeriodId`
(must belong to the Definition's own `FiscalYearId`)/`DepartmentId`(nullable, validated via
`IDepartmentValidationService`, Purchase's own pattern reused)/`CostCenter`/`Project`(both plain nullable
strings - **no dedicated Cost Center or Project master-data module exists anywhere in this platform**;
Purchase Request's own `CostCenter` header field already set this precedent)/`CurrencyId`(nullable, unset =
functional currency)/`Amount`(> 0)/`Category`(`OperatingExpense`/`CapitalExpenditure`/`Revenue`/`Other`).

### Submit/Approve/Reject, Freeze, Revision

Submit starts a real Workflow approval instance, byte-for-byte Voucher's own Submit pattern -
`BudgetDefinitionWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` is the only place
Approve/Reject are ever applied; **no Finance-side Approve/Reject permission exists**, Workflow's own generic
policies are the only approval path. Freeze moves an `Approved` Version to `Frozen` - no further `BudgetLine`
add/change/remove is permitted. Revision (`Frozen` Versions only) is Application-layer supersede-and-replay,
mirroring RFQ's own Revision mechanism exactly: the source Version is marked `Superseded`/`IsCurrent = false`
(retained forever), a new `Draft` Version is created with `BudgetLine`s deep-copied from the source and
`CreatedFromVersionId` set.

### Budget vs Actual, Utilization, Variance

Group a Version's `BudgetLine`s by Account (+ optional Fiscal Period/Department/Category filter) and join
each group's summed Amount against `LedgerBalance` rows for the same Account/Fiscal Period/Company via
`BudgetActualResolver` - Actual is `LedgerBalance`'s own posted net movement, never a second aggregation of
raw Journal Entries. Utilization is `Actual / Budget`; Variance is `Actual - Budget` (absolute and %) - both
pure projections over the same two numbers, no new persisted state. **Known limitation**: `LedgerBalance`
carries no Department/Cost Center/Project dimension today, so those filters narrow the Budget side of Budget
vs Actual only, not the Actual side.

### Permissions

`Finance.Budget.Create/Read/Submit/Freeze/Revise` (5 total) - no Approve/Reject permission (Workflow's own
policies gate that, per the Cash/Bank/Voucher precedent).

### Deferred (documented, out of scope this sprint)

Actual-side Department/Cost Center/Project dimension (Budget-side filter only, see above); FX translation
across `BudgetLine.CurrencyId` in the comparison queries (single-currency this sprint); Budget-side-driven
grouping means an Account/Period with posted activity but no Budget Line produces no row, by design; Cost
Center/Project remain free-text fields until a real master-data module for either exists.

### API

`POST/GET /api/v1/finance/budget-definitions`, `GET /{id}`, `POST /{id}/lines`, `POST /{id}/lines/allocate`,
`POST /{id}/submit`, `POST /{id}/freeze`, `POST /{id}/revise`, `GET /{id}/budget-vs-actual`,
`GET /{id}/utilization`, `GET /{id}/variance`.

### Frontend

`frontend/src/modules/finance/budgets/` - a Budget List (search/filter by Fiscal Year/Scenario/Status),
Create page, Detail page (current Version/Status, generic Workflow Approve/Reject widget, Submit/Freeze/
Revise gated by permission and Status, `AttachmentPanel` for `Finance.BudgetDefinition`, Add-Line dialog and
Bulk-Allocate editor, version-history table), and three sibling Budget vs Actual/Utilization/Variance routes
(no Tab component exists anywhere in this codebase; Utilization uses PrimeVue's own `ProgressBar`, since no
charting library exists in `package.json`) - wired into the existing "Finance" nav section; `npm run
type-check`/`npm run build` both 0 errors.

### Migration

`AddBudgetManagement` - adds `BudgetDefinition`/`BudgetVersion`/`BudgetLine` (3 tables) to the existing
`finance` schema, including a composite `(DefinitionId, VersionNumber)` index; no existing table altered.

### Tests

70 new tests (24 unit + 46 integration - `BudgetDefinitionTests`, `BudgetDefinitionRepositoryTests`,
`BudgetCompanyGuardTests` (cross-company IDOR regression), `BudgetPermissionTests`,
`BudgetPipelineEndToEndTests` (Create→AddLine→Submit→Approve, Reject-then-retry, Freeze→Revise→re-Submit),
`BudgetVsActualQueryTests` (against real `LedgerBalance` fixture data)). Finance module total confirmed live
via a full `dotnet test ERP.slnx` run: 253 unit + 321 integration tests, zero regressions anywhere in the
solution (2432 total across 51 assemblies). A dedicated security review confirmed: zero reference to
`LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `Budget/`
folders; company isolation applied on every caller-suppliable-id load path from the start.

## Fixed Asset Management (Phase 7, 2026-08-28)

Tenth Phase 7 sprint. See `docs/specifications/usecases/finance/FixedAssetManagement.md`. **Fixed Asset owns
the asset master and its lifecycle only - it never updates General Ledger directly**, via Voucher's own
already-complete Create/Post pipeline, the same architecture every prior Phase 7 sprint already established.

### Aggregates

**`AssetCategory`** (Company-owned, flat) - `CategoryCode`(unique per Company)/`CategoryName`/`AssetClass`
(`Land`/`Building`/`Machinery`/`Vehicle`/`FurnitureAndFixture`/`ComputerAndIT`/`Intangible`/`Other`)/
`AssetAccountId` (validated `Active`/`IsPostingAllowed`/`AccountGroup = Asset`)/
`AccumulatedDepreciationAccountId`/`DepreciationExpenseAccountId` (both declared-only extension points for
the future Depreciation sprint)/`DefaultUsefulLifeMonths` (declared-only)/`Status` (`Active`⇄`Inactive`).
**`FixedAsset`** (Company-owned, header + three append-only owned history collections) -
`AssetNumber` (system-generated, `FA-{Year}-{Sequence:D6}`, via a new `IAssetNumberGenerator` mirroring
RFQ's own Serializable-isolation sequence generator)/`AssetName`/`AssetCategoryId`/`AcquisitionDate`/
`AcquisitionCost`/`AdditionalCost`/computed `CapitalizedCost`/`SupplierId`/`SupplierInvoiceId` (loose
reference)/`WarehouseLocationId`/`LocationDescription`/`DepartmentId`/`CustodianName` (plain string - no
HR/Employee module exists yet, the same documented limitation Cash Management's own `Custodian` already
accepted)/`CurrencyId`/`Status` (`Draft`→`Acquired`→`InService`→`Disposed`/`Retired`)/`WorkflowInstanceId`/
`CapitalizationVoucherId`/`DisposalVoucherId`. Owns `AssetTransferHistory[]`/`AssetValuationHistory[]`/
`AssetStatusHistory[]` - one row appended per Transfer/Revaluation/lifecycle transition, never edited or
deleted.

### Lifecycle and posting

`SubmitForCapitalization` starts a Workflow approval (`documentType = "Finance.FixedAssetCapitalization"`);
`FixedAssetCapitalizationWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` is the only
place `Capitalize`/`RejectCapitalization` are called, mirroring `SupplierInvoiceWorkflowOutcomeHandler`
exactly. `SubmitForDisposal` (`DisposalKind.Sale`/`Retirement`) works identically via
`FixedAssetDisposalWorkflowOutcomeHandler` and `Dispose`/`Retire`/`RejectDisposal`. `Transfer`/`Revalue`
(InService only) append their own history rows with **no accounting impact** - Revaluation records a fact,
not a posting, an explicit documented scope decision (the correct Equity/Reserve treatment depends on the
not-yet-built Depreciation feature). `FixedAssetPostingService.PostCapitalizationAsync`/`PostDisposalAsync`
build `VoucherLineRequest[]` and call the pre-existing `CreateVoucherCommand`/`VoucherPostingService.PostAsync`
directly - Fixed Asset never calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` or writes to
`LedgerBalance` anywhere, confirmed by direct grep. Disposal's Gain/Loss computation nets `DisposalProceeds`
against full `CapitalizedCost` (Accumulated Depreciation is not tracked this sprint - a documented
simplification for the future Depreciation sprint to revisit). Terminal-state immutability
(`FIXED_ASSET_TERMINAL_STATE_IMMUTABLE`) is enforced in the Domain aggregate on every mutating method once
`Disposed`/`Retired`.

### Permissions

`Finance.AssetCategory.Create/Read/Update/Activate/Deactivate` (5),
`Finance.FixedAsset.Create/Read/Update/Acquire/Capitalize/Transfer/Revalue/Dispose` (8) - 13 total, no
Fixed-Asset-side Approve/Reject permission (Workflow's own generic policies gate that, per the established
Voucher/AP/AR/Budget precedent).

### API

`POST/GET /api/v1/finance/asset-categories`, `GET/PUT /{id}`, `POST /{id}/activate|deactivate`;
`POST/GET /api/v1/finance/fixed-assets`, `GET/PUT /{id}`,
`POST /{id}/acquire|add-additional-cost|submit-capitalization|transfer|revalue|submit-disposal`,
`GET /{id}/history`.

### Frontend

`frontend/src/modules/finance/{asset-categories,fixed-assets}/` - a flat Asset Category list (Create/Edit
dialog, inline Activate/Deactivate, mirroring Chart of Accounts) and a Fixed Asset list (Category/Status/
Department filters, a Create dialog for Draft-only fields) plus detail view (a visual lifecycle indicator,
Status-gated action buttons each opening its own dialog, an embedded `AttachmentPanel` for
`Finance.FixedAsset`, and a History section rendering all three append-only collections) - mounted under
`/finance/asset-categories` and `/finance/fixed-assets*`, wired into the existing "Finance" nav section.

### Migration

`AddFixedAsset` - adds `AssetCategory`/`FixedAsset`/`AssetTransferHistory`/`AssetValuationHistory`/
`AssetStatusHistory`/`FixedAssetNumberSequence` (6 tables) to the existing `finance` schema; no existing
table altered.

### Tests

95 new unit tests (`AssetCategoryTests`, `FixedAssetTests` - including a `[Theory]`/`[MemberData]`
terminal-state-immutability sweep across all 13 mutating methods × Disposed/Retired) + 54 new integration
tests (`AssetCategoryRepositoryTests`, `FixedAssetRepositoryTests`, `FixedAssetPermissionTests` -
reflection-based, `FixedAssetCompanyGuardTests` - the IDOR regression,
`FixedAssetCapitalizationPipelineEndToEndTests`/`FixedAssetDisposalPipelineEndToEndTests` - real
MediatR-container-driven Create→Acquire→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipelines
asserting a real Voucher/JournalEntry/LedgerBalance, Rejected-outcome paths, and all three Disposal Gain/Loss
cases). Finance module total confirmed live via a full `dotnet test ERP.slnx` run: solution total 2581 tests
across 51 assemblies (2432 → 2581), zero regressions anywhere. A dedicated security review found and fixed
two Low-severity findings same-sprint (a missing cross-Company check when trusting a linked Supplier
Invoice's Payable Account at Capitalization; the Disposal Gain/Loss Account not restricted to
`AccountGroup ∈ {Revenue, Expense}`) and confirmed: zero reference to
`LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `FixedAssets/`
folders; company isolation applied on every caller-suppliable-id load path; every controller action
permission-gated; every mutating command auditable. One EF Core owned-collection Guid-key tracking bug
(the same class Budget's own `BudgetVersion`/`BudgetLine` and Identity's `UserSession`/`UserRole`/
`UserCompany` already hit) was found by QA and fixed with `ValueGeneratedNever()` before merge.

## Depreciation Management (Phase 7, 2026-08-28)

Eleventh Phase 7 sprint, immediately following Fixed Asset Management. See
`docs/specifications/usecases/finance/DepreciationManagement.md`. **Depreciation owns the calculation,
schedule, and posting-history of an asset's cost consumption only - it never updates General Ledger
directly**, via Voucher's own already-complete Create/Post pipeline.

### Aggregates

**`DepreciationSchedule`** (Company-owned, header + owned `DepreciationSchedulePeriod[]`) - one Active
Schedule per `FixedAsset`, `Method`(`StraightLine`/`DecliningBalance`/`DoubleDecliningBalance`/
`UnitsOfProduction`)/`DepreciableBase`(snapshotted from `CapitalizedCostAsPosted`)/`ResidualValue`/
`UsefulLifeMonths`/`DepreciationRate`/`TotalProductionUnits`/`DepreciationStartDate`/`DepreciationEndDate`/
`Frequency`/`Status`(`Active`→`FullyDepreciated`/`Superseded`/`Suspended`). Computed (never stored)
`AccumulatedDepreciation`/`NetBookValue`, re-summed from owned Periods on every read. **`DepreciationRun`**
(Company-owned, header + owned `DepreciationRunLine[]`) - `RunNumber`(system-generated,
`DEP-{Year}-{Sequence:D6}`)/`Scope`/`Status`(`Draft`(Preview)→`PendingApproval`→`Posted`/`Rejected`→
`Reversed`). Post creates **one consolidated multi-Asset Voucher per Run** - one Debit line per distinct
Depreciation Expense Account and one Credit line per distinct Accumulated Depreciation Account, summed
across every eligible Asset sharing that Account.

### Calculation Engine

**`DepreciationCalculationService`** - a pure, deterministic, zero-I/O function per Method, hosted in the
**Domain** layer (not Application, since `ERP.Modules.Finance.Domain` has no reference to `Application` and
`DepreciationSchedule.Create` must call it directly - a narrowly-scoped Domain Service, still zero MediatR/
EF/repository dependency). Declining Balance/Double Declining Balance cap at a terminal-period plug so the
schedule always terminates exactly at Residual Value; rounding is `MidpointRounding.AwayFromZero` to 2
decimal places with the final period absorbing any remainder.

### Fixed Asset Disposal netting - the gap Fixed Asset Management's own Risk section flagged, now closed

`FixedAssetPostingService.PostDisposalAsync` is additively enhanced (a new `IAccumulatedDepreciationQuery`
port, Company-scoped) to net Accumulated Depreciation out of Disposal book value and add a third Voucher
line removing it from the books - an Asset never configured for Depreciation queries `0`, falling back to
the exact pre-Depreciation-sprint behavior, fully backward compatible with every already-shipped Fixed
Asset Disposal test. `FixedAssetDisposalWorkflowOutcomeHandler` is additively enhanced to Suspend an Asset's
own Active Schedule immediately after a successful Dispose/Retire.

### Permissions

`Finance.DepreciationSchedule.Create/Read/Suspend/Adjust` (4),
`Finance.DepreciationRun.Create/Read/Preview/Submit/Reverse` (5), `Finance.DepreciationMethod.Read` (1) -
10 total.

### API

`POST/GET /api/v1/finance/depreciation-schedules`, `GET {id}`, `POST {id}/suspend`,
`POST {id}/adjustments`, `POST {id}/periods/{periodId}/reverse`; `POST .../depreciation-runs/preview`,
`POST/GET .../depreciation-runs`, `GET {id}`, `POST {id}/submit`; `GET .../depreciation-methods`,
`GET .../fixed-assets/{id}/depreciation-history`.

### Frontend

`frontend/src/modules/finance/depreciation/` - a Methods reference page, Schedule create/detail (Period
table with running Accumulated Depreciation/Net Book Value, inline Reverse, Suspend, Add Adjustment), a Run
Preview page (dry-run before Submit), Run list/detail - plus a small additive "Depreciation" summary section
on `FixedAssetDetailView.vue` - mounted under `/finance/depreciation-*`.

### Migration

`AddDepreciation` - adds `DepreciationSchedule`/`DepreciationSchedulePeriod`/`DepreciationRun`/
`DepreciationRunLine`/`DepreciationRunNumberSequence` (5 tables); no `FixedAsset`/`AssetCategory` table
altered.

### Security

A Critical bug was found by this sprint's own QA pass and fixed before merge: `DepreciationRunWorkflowOutcomeHandler`
originally posted a real Voucher **before** checking whether the targeted Period was still `Scheduled`,
letting a second independent Run double-post before its own guard fired - fixed by moving the Status check
ahead of any Voucher-line construction. A dedicated security review then found and fixed three further
issues: a misleading EF index comment claiming a DB-level uniqueness guarantee that the actual index never
enforced (replaced with a real filtered unique index); closed-period rejection checked only the Run's own
header FiscalPeriod, not each targeted Period's own FiscalPeriod (fixed with a per-Line re-check); and
`IAccumulatedDepreciationQuery` had no Company scoping (fixed). **One limitation remains documented, not
fixed**: a fully concurrent pair of Runs across separate transactions could still each post before the new
unique index rejects the second Period update - closing this fully would require restructuring the shared
Voucher-posting transaction boundary every other Phase 7 posting sprint depends on identically, out of
proportion for this sprint alone - see `DepreciationManagement.md`'s own "Known Limitations" section.

### Tests

111 new unit tests (`DepreciationCalculationServiceTests`, `DepreciationScheduleTests`,
`DepreciationRunTests`) + 58 new integration tests (`DepreciationScheduleRepositoryTests`,
`DepreciationRunRepositoryTests`, `DepreciationPermissionTests`, `DepreciationCompanyGuardTests`,
`DepreciationRunPipelineEndToEndTests`, `DepreciationIdempotencyTests` - the two-independent-Runs proof,
`DepreciationReversalTests`, `FixedAssetDisposalDepreciationIntegrationTests`). Finance module total
confirmed live via a full `dotnet test ERP.slnx` run: solution total 2750 tests across 51 assemblies
(2581 → 2750), zero regressions anywhere, including every pre-existing Fixed Asset test.

## Financial Closing (Phase 7, 2026-08-28)

Twelfth Phase 7 sprint, immediately following Depreciation Management. See
`docs/specifications/usecases/finance/FinancialClosing.md`. **Financial Closing is a control/orchestration
capability, never a second accounting engine** - it orchestrates the pre-existing `FiscalYear.CloseFiscalPeriod`/
`LockFiscalPeriod`/`ReopenFiscalPeriod`/`PrepareClosing` transitions rather than duplicating them, and never
creates a Journal Entry, touches `LedgerBalance`, or calls `CreateVoucherCommand`/`VoucherPostingService`. The
most cross-cutting Finance sprint to date - it additively touches 12 already-shipped Cash/Bank command
handlers and extends the already-shipped `FiscalYear` aggregate.

### Aggregates

**`PeriodClosing`** (Company-owned, header + owned `ClosingChecklistItem[]`) - one row per *attempt* to Close
or Reopen a `FiscalPeriodId` (never a single mutable record - full history preserved across repeated Close/
Reopen cycles). `ClosingType`(`PeriodClose`/`PeriodReopen`)/`Status`(`Draft`→`PendingApproval`→`Approved`/
`Rejected`→`Executed`)/`Reason`/computed `HasExceptions`. The owned Checklist is a frozen snapshot computed
once at Draft time, never recomputed after `PendingApproval`. **`YearEndClosing`** (Company-owned, flat) -
the structural mirror for `FiscalYearId`, whose own readiness is a single derived check (every Period already
`Executed` its own `PeriodClose`) rather than a second Checklist collection.

### Closing Checklist - a fixed, documented set

`ClosingReadinessService` checks a fixed enum table (`NoDraftJournalEntries`/`NoDraftOrPendingVouchers`/
`NoPendingSupplierInvoices`/`NoPendingCustomerInvoices`/`CashPeriodClosingComplete`/
`BankPeriodClosingComplete`/`NoPendingDepreciationRuns`/`NoPendingFixedAssetTransactions`, with
`ExchangeDifferencePosted`/`TaxPostingComplete`/`RequiredAdjustmentsPosted` always `NotApplicable` this
sprint) against each already-shipped Finance sub-feature's own same-module repository - never an invented
rule engine. A `Failed` item blocks Submit unless explicitly overridden with a justification
(`PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS`).

### FiscalYear extended - the terminal state General Ledger's own spec deferred

`FiscalYearStatus` gains a terminal `Closed` value; `FiscalYear.CompleteYearEndClosing`
(`PendingClose`→`Closed`) and `ReopenYear` (`PendingClose`/`Closed`→`Open`, **never touches any owned
FiscalPeriod's own Status** - a Year-level Reopen never silently reopens every one of its own Periods) are
additive aggregate methods, called only by `YearEndClosingWorkflowOutcomeHandler`.

### Cash/Bank Period Closing enforcement - the documented gap this sprint closes

`CreateCashPayment`/`Receipt`/`Transfer`/`Adjustment`/`ReverseCashTransaction` and their six Bank equivalents
each gain one additive guard clause after their pre-existing `FiscalPeriodResolution.RequireOpenAsync` call:
reject with `CASH_PERIOD_ALREADY_CLOSED`/`BANK_PERIOD_ALREADY_CLOSED` if a `CashPeriodClosing`/
`BankPeriodClosing` row already exists for that (Account, Period) pair - Cash Management's own spec had
explicitly deferred this. Transfer variants check both accounts.

### Permissions

`Finance.PeriodClosing.Create/Read/Submit/SubmitReopen` (4), `Finance.YearEndClosing.Create/Read/Submit/
SubmitReopen` (4), `Finance.ClosingReadiness.Read` (1) - 9 total. Reopen deliberately uses a **different,
stricter** permission than Close (a security-review fix - see below), mirroring `FiscalPeriod.Reopen`'s own
already-established precedent; no Finance-side Approve/Reject permission exists (Workflow's own generic
policies gate that).

### API

`POST/GET /api/v1/finance/period-closings`, `GET {id}`, `POST {id}/submit-close`, `POST {id}/submit-reopen`,
`GET .../fiscal-periods/{id}/closing-readiness`; `POST/GET .../year-end-closings`, `GET {id}`,
`POST {id}/submit-close`, `POST {id}/submit-reopen`, `GET .../fiscal-years/{id}/closing-readiness`.

### Frontend

`frontend/src/modules/finance/closing/` - a Closing Dashboard, a Readiness/Checklist preview screen, Period/
Year Closing detail views (frozen Checklist, Submit, embedded generic Workflow Approve/Reject widget), and a
Closing History search - plus small additive entry points on the existing Fiscal Year detail page (its own
direct Close/Lock/Reopen buttons untouched) - mounted under `/finance/closing*`.

### Migrations

`AddFinancialClosing` (new `PeriodClosing`/`ClosingChecklistItem`/`YearEndClosing` tables, no existing table
altered); `FixDepreciationSchedulePeriodUniqueIndex` (a corrective migration closing an unrelated
Depreciation-sprint migration/model drift discovered while preparing this sprint's own migration);
`AddClosingConcurrencyUniqueIndexes` (the real database-level backstop for Business Rule 2/9).

### Security

Two real concurrency/authorization gaps were found and fixed this sprint. First, a Critical double-posting-
class bug (found by QA): `PERIOD_CLOSING_ALREADY_PENDING`/`YEAR_END_CLOSING_ALREADY_PENDING` was enforced
only by an application-layer pre-check with no database backstop - fixed with a real filtered unique index
on `(FiscalPeriodId/FiscalYearId, Status=PendingApproval)`, the same pattern Depreciation's own security
review already applied to `DepreciationSchedulePeriod`. Second (found by a dedicated security review):
Reopen originally shared the exact same permission/Workflow documentType as Close, carrying no distinct
authorization strength - fixed by splitting Submit into `.../submit-close`/`.../submit-reopen` with distinct
permissions, a Handler-level `CLOSING_TYPE_ENDPOINT_MISMATCH` guard, and a per-ClosingType Workflow
documentType. A third, unrelated pre-existing gap was also discovered and fixed while preparing this
sprint's own migration: the Depreciation sprint's own EF-configuration fix for
`DepreciationSchedulePeriod`'s unique index had never actually been captured in a migration - closed with a
new corrective migration. One limitation remains documented, not fixed: the new unique indexes are a
single-database guarantee (the "no inconsistent final state" requirement is fully satisfied), but
`FinanceUnitOfWork` still does not translate the resulting raw exception into a clean 409 for the losing
caller - a pre-existing, module-wide gap, not introduced here.

### Tests

New Finance unit tests (`PeriodClosingTests`, `YearEndClosingTests`, plus `FiscalYearTests` additions) and
new Finance integration tests (`ClosingIntegrationTestBase`, repository/permission/company-guard tests,
`ClosingReadinessServiceTests`, `PeriodClosingPipelineEndToEndTests`/`YearEndClosingPipelineEndToEndTests` -
real Close and Reopen pipelines against real Workflow approval, `CashBankPeriodClosingEnforcementTests`,
`ClosedPeriodPostingRegressionTests` - proving every existing posting command still correctly rejects a
Closed Period unchanged). Finance module total confirmed live via a full `dotnet test ERP.slnx` run:
solution total 2887 tests across 51 assemblies, zero regressions anywhere, including every pre-existing
Cash/Bank/Fixed Asset/Depreciation test.

## Exchange Difference Management (Phase 7, 2026-08-29)

Thirteenth Phase 7 sprint, immediately following Financial Closing, and the last remaining *transactional*
Finance capability before Tax posting, the Financial Dashboard and Financial Reports. See
`docs/specifications/usecases/finance/ExchangeDifferenceManagement.md`. **Same boundary as every prior Phase 7
sprint**: Exchange Difference owns the revaluation document and its approval; Voucher owns the accounting
document; Journal owns the accounting entry; Ledger owns the balance. Never creates a Journal Entry, never
mutates `LedgerBalance`, never defines a second Voucher engine - posts exclusively through the pre-existing
`CreateVoucherCommand`/`VoucherPostingService.PostAsync`, reverses exclusively through the pre-existing
`ReverseVoucherCommand`. Defines no exchange-rate master data - every rate is read-only, over HTTP, from the
existing Currency module.

### Aggregates

**`RevaluationRun`** (Company-owned, header + owned `RevaluationResult[]`) - one execution of Foreign Currency
Revaluation (`ExchangeDifferenceType.Unrealized`) or settlement-driven recognition (`Realized`).
`DifferenceType`/`FiscalPeriodId`/`RevaluationDate`/`ScopeType`(`AllForeignCurrencyAccounts`/`Currency`/
`ExplicitAccounts`/`ExplicitSettlements`) are immutable after Create. `Status`(`Draft`→`PendingApproval`→
`Posted`/`Rejected`→`Reversed`) mirrors `DepreciationRun`'s approvable-document shape exactly, including the
identical `ScopeAccountIdsCsv` comma-joined-string deviation `DepreciationRun.ScopeAssetIdsCsv` already
established. **`RevaluationResult`** (owned entity, append-only, immutable once `Posted`) - one row per
Account (Unrealized) or per settlement (Realized) the Run's scope touched, including every `Skipped`
candidate with its reason, so the history is a complete record of what was considered.

### Calculation Engine

`ExchangeDifferenceCalculationService` (hosted in Domain - the identical documented deviation
`DepreciationCalculationService` already established) is a pure, deterministic, zero-infrastructure function
set: `ConvertToFunctional` (rate must be strictly positive), `ExchangeDifference` (`Revalued − Carrying`, the
single formula behind both Unrealized and Realized), `ClassifyOutcome` (Gain/Loss by `AccountGroup`'s natural
side, never by sign alone), and `BuildPostingDirection` (an always-balanced four-amount Debit/Credit pair).
`RevaluationPreviewService` is the single shared eligibility-and-calculation scan behind Preview, Create, and
the Foreign Currency Balance query, so the three can never disagree - it resolves the "previously-carried"
rate deterministically (the last Posted, not-Reversed revaluation's own rate, else the Fiscal Period's opening
rate) and never defaults a missing rate to 1.0.

### Realized settlement recognition

`ExplicitSettlements` scope reads posted Cash/Bank transactions on a `CurrencyId`-bearing Account (via its own
`LinkedGlAccountId`), computing the difference between a caller-supplied booking-rate date and the
settlement's own date. AP/AR invoices carry no currency in this platform (verified by reading
`AccountsPayable.md`/`AccountsReceivable.md`), so this is an explicit, permissioned, audited command rather
than an automatic AP/AR event handler - see the spec's own "Known Limitations".

### Workflow-driven posting - the double-posting lesson applied again

`RevaluationRunWorkflowOutcomeHandler` reacts to `ApprovalOutcomeAnnounced`. On final approval, it
re-validates every result's eligibility (Account still Active/posting-allowed, that result's own
`FiscalPeriodId` still Open, Exchange Gain/Loss Accounts still valid, idempotency key not already claimed)
**before** any Voucher is created - the exact ordering the Depreciation sprint's own Critical double-posting
bug taught this platform to enforce - marks a non-surviving result `Failed` without aborting the Run, and
builds **one consolidated Voucher for the whole Run** via `ExchangeDifferencePostingService` (net per Account,
plus aggregated Exchange Gain/Loss lines). A Run with nothing surviving is `Rejected` with no Voucher created.

### Idempotency - a real database guarantee

`RevaluationResult.PostedIdempotencyKey` (NULL unless Posted, cleared only by an explicit Reversal) is backed
by a filtered unique index, `UX_RevaluationResult_Company_PostedIdempotencyKey` on
`(CompanyId, PostedIdempotencyKey) WHERE PostedIdempotencyKey IS NOT NULL` - at most one Posted, not-Reversed
result per (Company, Account, Fiscal Period) for Unrealized, and per (Company, settlement reference) for
Realized. The single-column key design degrades correctly on SQLite (which drops `HasFilter` but treats NULLs
as distinct) instead of colliding, unlike a composite index would.

### Permissions

`Finance.RevaluationRun.Preview/Create/Read/Submit/Reverse` (5), `Finance.ForeignCurrencyBalance.Read` (1),
`Finance.ExchangeGainLoss.Read` (1) - 7 total. Reverse is deliberately a **different, stricter** permission
than Submit, the same lesson Financial Closing's own security review already applied; no Finance-side
Approve/Reject permission exists (Workflow's own generic policies gate that).

### API

`POST /api/v1/finance/revaluation-runs/preview`, `POST /revaluation-runs`, `GET /revaluation-runs` (paged
history, filter by status/period/differenceType), `GET /revaluation-runs/{id}`,
`POST /revaluation-runs/{id}/submit`, `POST /revaluation-runs/{id}/reverse`, `GET /revaluation-status`,
`GET /foreign-currency-balances`, `GET /exchange-gain-loss`. No update, delete, approve or reject endpoint
anywhere.

### Frontend

`frontend/src/modules/finance/exchange-difference/` - an Exchange Difference Dashboard, a Foreign Currency
Balance view, a Revaluation Preview (scope selection, live preview table, Create Draft), a Revaluation Run
History/Detail view (every result row, Submit, Voucher link), an Exchange Gain/Loss view, and a Revaluation
Reversal form - mounted under `/finance/revaluation-runs*`, `/finance/foreign-currency-balances`,
`/finance/exchange-gain-loss`, `/finance/exchange-difference`. Every action is permission-gated
component-side, mirroring the real (verified, not assumed) Depreciation/Financial Closing convention of
hardcoded English strings and `hasPermission(...)` checks rather than router-meta guards or i18n keys.

### Migration

`AddExchangeDifference` (new `RevaluationRun`/`RevaluationResult` tables plus the
`RevaluationRunNumberSequence`, no existing table altered), verified to include the filtered unique index
correctly.

### Security

A dedicated security review covered company isolation, authorization, the idempotency/double-posting guard
ordering, input validation, error-shape leakage, audit coverage, the Currency-module HTTP boundary,
concurrency, and the no-direct-GL-mutation rule (independently re-verified by grep across all four layers).
**No Critical, High, or Medium findings.** One Low informational note - the read-only Preview query has no
FluentValidation validator of its own - assessed as not exploitable since every downstream read stays
strictly Company-scoped regardless, left as a backlog item. One documented, accepted limitation, identical in
kind to every prior Phase 7 posting-through-Voucher sprint: a fully concurrent pair of Runs across separate
database transactions could each create a Voucher before the unique index rejects the second
`SaveChangesAsync` - not introduced here, not fixable within one feature's scope.

### Tests

New Finance unit tests (`ExchangeDifferenceCalculationServiceTests` - 41 tests covering conversion,
away-from-zero rounding, all 5 `AccountGroup` gain/loss classifications, zero-difference, negative
foreign-currency balances, and an always-balanced posting direction; `RevaluationRunTests` - 20 lifecycle
tests) and new Finance integration tests (`RevaluationRunPipelineEndToEndTests` - Preview persists nothing, a
full Create→Submit→Approve pipeline posts exactly one Voucher, Rejection posts nothing, Reverse creates a new
reversing Voucher and clears idempotency keys; `RevaluationRunGuardTests` - double-posting protection,
closed-period rejection, company isolation). Nine pre-existing shared integration-test containers received
additive DI-registration fixes so MediatR can construct the new workflow-outcome handler when those
pre-existing tests publish `ApprovalOutcomeAnnounced`. Solution total confirmed live via a full
`dotnet test ERP.slnx` run: 2887 → 2955 tests across 51 assemblies, zero regressions anywhere, including every
pre-existing Finance test.

## Tax Posting (Phase 7, 2026-09-02)

See `docs/specifications/usecases/finance/TaxPosting.md` for the full spec. Built entirely on top of the
existing Tax module's master data (`TaxProfile`/`TaxRate`, consumed read-only via a new `ITaxProfileService`
HTTP port mirroring Sales' own copy) and this module's own existing Voucher/Journal/General Ledger/Financial
Closing pipeline - never a duplicate Tax master-data system, never a second posting engine.

Four new pieces in `.../TaxPosting`: `TaxAccountMapping` (Finance-owned config mapping a Tax Profile +
Input/Output direction to a GL Account - the routing decision Tax master data deliberately does not carry),
`TaxPosting` (the core posting per source transaction, `Draft`→`Posted`/`Skipped`/`Reversed`, snapshotted Rate/
Amount/Account), `TaxSettlement` (periodic net settlement of accumulated Input vs Output Tax, posting one
consolidated clearing Voucher), and `TaxPostingCalculationService` (pure Domain-hosted calc, mirrors
`ExchangeDifferenceCalculationService`'s own hosting deviation exactly).

AP/AR integration closes a real pre-existing gap: `SupplierInvoiceLine`/`CustomerInvoiceLine` gained an
additive, optional `TaxProfileId` (mirrors `SalesOrderLine`'s own pattern), and two new
`INotificationHandler<DomainEventNotification<...InvoiceApproved>>` handlers automatically Post an Input/
Output Tax Posting per taxed Line the moment an Invoice is Approved - `SourceReferenceId` is the Line's own
Id, so multiple taxed Lines on one Invoice each get an independent, idempotent posting. The contra account is
deliberately the Line's own Expense/Revenue Account (reclassifying tax out of that already-posted,
tax-inclusive Amount), never the Invoice's own Payable/Receivable Account. Idempotency backed by a real
filtered unique index (`UX_TaxPosting_Company_PostedIdempotencyKey`), identical in shape to
`UX_RevaluationResult_Company_PostedIdempotencyKey`. "Tax Period" is not a new concept - every Fiscal Period
reference here IS the existing Financial Closing `FiscalPeriod`.

### API

`TaxAccountMappingsController` (`/api/v1/finance/tax-account-mappings`), `TaxPostingsController`
(`/api/v1/finance/tax-postings`, plus `/api/v1/finance/tax-period-status`), `TaxSettlementsController`
(`/api/v1/finance/tax-settlements`, plus `/api/v1/finance/tax-settlement-status`). 14 new permissions
(`Finance.TaxAccountMapping.*`, `Finance.TaxPosting.*`, `Finance.TaxPeriodStatus.Read`,
`Finance.TaxSettlement.*`) with company-ownership guards surfacing a cross-Company mismatch as 404 (no IDOR).

### Frontend

`frontend/src/modules/finance/tax-posting/` - a Tax Posting Dashboard, a Tax Posting Preview, a Tax Posting
History, a Tax Adjustment form, a Tax Posting Reversal form, a Tax Period Status view, a Tax Settlement Status
view (preview → create → settle), and a Tax Account Mapping management view - mounted under
`/finance/tax-posting*`, `/finance/tax-postings*`, `/finance/tax-period-status`,
`/finance/tax-settlement-status`, `/finance/tax-account-mappings`.

### Migration

`AddTaxPosting` (new `TaxAccountMapping`/`TaxPosting`/`TaxSettlement` tables plus their number sequences, and
the additive nullable `TaxProfileId` column on `SupplierInvoiceLine`/`CustomerInvoiceLine` - no existing
column altered), verified to include the filtered unique index correctly.

### Security

Every mutating command implements the shared audit-pipeline marker interface; every by-id load path
re-validates company ownership; every endpoint carries a distinct permission policy; closed-period protection
is re-checked at create/adjust/settle time. Idempotency is a real database-level guarantee, re-verified with a
dedicated concurrency test. One documented, accepted limitation identical in kind to every prior Phase 7
posting-through-Voucher sprint: no Application-layer translated retry on the rare concurrent-duplicate-Post
race (the losing `SaveChangesAsync` surfaces a raw database exception) - the persisted state is never
inconsistent, only the losing caller's error message is unrefined. Tax Settlement's single clearing-account
design is flagged for product sign-off, not a security issue.

### Tests

New Finance unit tests (`TaxPostingCalculationServiceTests` - 9, `TaxPostingTests` - 20, `TaxAccountMappingTests`
- 6, `TaxSettlementTests` - 8) and new Finance integration tests (`TaxPostingPipelineEndToEndTests` -
Post/Adjust/Reverse/Settle through the real Voucher/Journal/GL pipeline verifying balance and account routing;
`TaxPostingGuardTests` - closed-period, company isolation, missing-mapping rejection, concurrent-duplicate-Post
race; `TaxPostingInvoiceIntegrationTests` - AP/AR Approval automatically Posts Tax entirely through the
domain-event handler wiring). Finance module test suite: 618 unit (577 pre-existing + 41 new) and 533
integration (520 pre-existing + 13 new), all passing, zero regressions.

## Financial Dashboard (Phase 7, 2026-09-03)

See `docs/specifications/usecases/finance/FinancialDashboard.md` for the full spec. A read/analytics feature
built entirely on the pre-existing Phase 3.2 Core Dashboard Framework (`src/Modules/Core/Dashboard`) and
Reporting Engine (`src/Modules/Core/Reporting`) - neither was modified. Finance registers eleven new
`IReportDataProvider` implementations from its own module; the framework resolves, evaluates, and renders
them exactly as it already does for Reporting's own demonstration provider. **No second dashboard framework,
reporting engine, or accounting engine was created.**

Five providers (`Finance.AccountsReceivableAging`, `Finance.AccountsPayableAging`, `Finance.BudgetVsActual`,
`Finance.ExchangeGainLoss`, `Finance.RecentActivity`) call an already-authoritative existing Finance query
verbatim. The other six needed one new thin query each, all in `.../Application/Dashboard/{Queries,Providers}`:

- `GetIncomeStatementSummaryQuery` - the one genuinely new authoritative capability, a Revenue/Expense summary
  modeled directly on the pre-existing `GetTrialBalanceQuery`, grouping already-posted `LedgerBalance` rows by
  `Account.AccountGroup` rather than reimplementing any GL logic. Exposed on the existing
  `LedgerBalancesController`.
- `GetCashBalanceSummaryQuery`/`GetBankBalanceSummaryQuery` - sum the existing per-account balance queries
  across every active account (no balance math reimplemented).
- `GetFixedAssetSummaryQuery` - sums Acquisition Cost across active assets and calls the existing
  `IAccumulatedDepreciationQuery` per asset for Net Book Value.
- `GetBudgetRollupQuery`/`GetTaxPositionSummaryQuery` - sum the existing per-definition/per-profile queries
  across all of a company's active Budget Definitions / Tax Profiles.
- `GetCurrentFiscalPeriodStatusQuery` - the company's currently Open Fiscal Period; deliberately skips
  `ClosingReadinessService`'s full checklist (disproportionate to a status widget - documented in code).

**Company isolation**: every provider and query resolves scope exclusively from
`ICurrentUserContext.RequireCompanyId()`, never from the framework's own `tenantId` parameter (a distinct
concept from Finance's Company) and never from a client-suppliable widget parameter.

**Defense-in-depth permissions**: since providers call query handlers directly via MediatR, bypassing the
controller `[Authorize]` layer Finance queries otherwise rely on exclusively, every provider independently
re-checks its own correct underlying Finance read permission before dispatching. The new `Finance.Dashboard.Read`
permission separately gates only the dashboard shell itself.

### API

No new Finance API surface - runtime rendering reuses the framework's existing
`GET /api/v1/core/dashboards/{id}/data` and `.../widgets/{widgetId}/drilldown`. The only new Finance endpoint
is the Income Statement Summary GET on `LedgerBalancesController`.

### Frontend

`frontend/src/modules/finance/dashboard/` - a thin consumer of the framework's own `DashboardRenderer.vue`.
Finds or (permission-gated) one-time-creates a `"Finance.Overview"` Dashboard Definition with eleven
pre-defined widgets; a "Reconfigure Period" action updates period-scoped widgets via the framework's own
`UpdateDashboardWidgetCommand` (the runtime query takes no per-request parameters); per-widget "View Details"
links are a static, presentation-only ProviderKey-to-route map (the framework's `DrillDownTargetType` only
supports Report/Dashboard targets, not arbitrary screens).

### Migration

None - query/read-layer additions only, no new database tables.

### Security

A dedicated security review found no Critical/High findings. Company isolation and defense-in-depth
permission checks confirmed clean across all 11 providers and 7 new queries; the Application-layer literal
permission-string duplication this sprint required (Application cannot reference the Api project's
`FinancePermissions.cs`) was verified character-for-character against the Api layer - no drift found. Two
Low/Informational, not-fixed notes: rollup queries rely on downstream repositories' own Company filters
rather than an explicit up-front guard on a client-supplied `FiscalPeriodId` (currently safe, verified in
every case checked); a malformed widget parameter surfaces as a generic HTTP 500 rather than 400 (no data
exposure either way).

### Tests

New Finance unit tests covering the Income Statement query, all six rollup queries, and all eleven providers
(permission-denied/granted paths, correct ProviderKey/DisplayName, cross-company isolation per provider
category), plus a new integration test (`FinanceDashboardProvidersIntegrationTests`) exercising all eleven
providers against a real EF Core/MediatR pipeline. Finance module test suite: 688 unit (up from 618) and 538
integration (up from 533), all passing, zero regressions. Full solution-wide `dotnet test ERP.slnx`: 0
failures across every test assembly.

## Financial Reports (Phase 7, 2026-09-03)

Fourteenth and **final** Phase 7 Finance sprint - a read/export capability only, closing Financial Dashboard's
own "Financial Reports remains the only not-started Phase 7 Finance feature" note. See
`docs/specifications/usecases/finance/FinancialReports.md` for the full Business Analysis.

### Report Catalog

Six reports, only three genuinely new queries: `GetTrialBalanceQuery`/`GetIncomeStatementSummaryQuery`/
`GetJournalRegisterQuery` are reused unchanged; `GetBalanceSheetQuery` (new - Asset/Liability/Equity
as-of-Period snapshot, `TotalAssets == TotalLiabilities + TotalEquity` footer), `GetCashFlowStatementQuery`
(new - Indirect Method only, fixed `AccountCategory` → Operating/Investing/Financing mapping, reconciled
against actual Cash/Bank movement), and `GetGeneralLedgerDetailQuery` (new - one Account's own posted-line
detail across one Period with a running balance) are added. A new shared `FiscalPeriodAsOfResolver`
(`LedgerBalances/Services/`) backs both Balance Sheet's and Cash Flow Statement's own "as of Period"
resolution via `ILedgerBalanceRepository.GetLatestExistingAsync`, the same lookup `LedgerBalancePostingService`
already established for `OpeningBalance` carry-forward.

### Architecture refinement - Income Statement needs no new provider

`ReportDefinition` (Reporting Engine) references a bare `ProviderKey` and is independent of `DashboardWidget`
- the same registered `IReportDataProvider` backs both a Dashboard widget and a standalone Report. Income
Statement reuses Financial Dashboard's own `IncomeStatementSummaryReportDataProvider`
(`Finance.IncomeStatementSummary`) verbatim - zero new provider code. Five new providers
(`Reports/Providers/`): `TrialBalanceReportDataProvider`, `BalanceSheetReportDataProvider`,
`CashFlowStatementReportDataProvider`, `GeneralLedgerDetailReportDataProvider`,
`JournalRegisterReportDataProvider` - registered into the same shared `IReportDataProviderRegistry`.

### API

Three new `GET` endpoints - `balance-sheet`/`cash-flow-statement` on the existing `LedgerBalancesController`,
`general-ledger-detail` on the existing `JournalEntriesController`. Journal Register already had a REST
endpoint (Journal sprint), reused unchanged. One new Domain repository method,
`IJournalEntryRepository.GetByFiscalPeriodAsync` (Company+Period-scoped).

### Frontend

**Correction caught during implementation**: the generic Reporting Engine admin UI has no parameter-input
capability (`ReportDefinitionDetailView.vue`'s "Run Now" calls `run(id, {}, 'Csv')` - a hardcoded empty
parameter object), so it cannot run any of these six reports (all require at least `fiscalPeriodId`).
Financial Reports instead follows Trial Balance's own already-verified precedent: dedicated Finance API
endpoints plus dedicated views - `BalanceSheetView.vue`/`CashFlowStatementView.vue`
(`frontend/src/modules/finance/ledger-balances/views/`) and `GeneralLedgerDetailView.vue`
(`frontend/src/modules/finance/journal-entries/views/`), each mirroring `TrialBalanceView.vue`'s own exact
shape. The five new/reused providers remain additive for Reporting Engine's own separate export/scheduling
capability - a second, complementary access path.

### Migration

None - query/read-layer additions only, no new database tables.

### Security

A dedicated security review found no Critical/High findings, but did find and fix one issue before merge: an
initially-added `Finance.Report.Read` permission, meant to mirror `Finance.Dashboard.Read`, was found to be
entirely unwired to anything - unlike `DashboardDefinition`, `ReportDefinition` has no `RequiredPermission`
field to hang such a gate off; removed as dead/misleading permission surface. IDOR verified:
`GetGeneralLedgerDetailQuery`'s `AccountId` is checked via `EnsureBelongsToCompany` before any data is read;
every Fiscal Period is resolved only among the caller's own Company (`EntityNotFoundException` otherwise,
fails closed). One Low/Informational, not-fixed note (the identical gap Financial Dashboard's own review
already found): a malformed/missing required parameter surfaces as a generic HTTP 500 rather than 400 (no
data exposure either way).

### Tests

New Finance unit tests for all three new queries (carry-forward balance, Balance Sheet footer assertion,
Retained-Earnings/Revenue/Expense exclusion, Cash Flow reconciliation, running-balance-matches-
`LedgerBalance.ClosingBalance`, cross-Company IDOR) and one test class per new provider, plus a new
integration test (`GetGeneralLedgerDetailQueryIntegrationTests`) proving the report's own computed running
balance matches a real, independently-maintained `LedgerBalance.ClosingBalance` across a real Create→Post
pipeline. Finance module test suite: 714 unit (up from 688) and 540 integration (up from 538), all passing,
zero regressions. Full solution-wide `dotnet test ERP.slnx`: 0 failures; frontend `npm run type-check`/
`npm run build`: 0 errors.

**This closes Phase 7 - Finance in full.**

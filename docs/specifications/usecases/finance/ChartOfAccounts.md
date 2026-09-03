# Chart of Accounts

## Business Goal

Establish the structural foundation every later Finance feature (Journal, Voucher, General Ledger, AR, AP,
Fixed Asset, Financial Closing, Financial Reports) will post against or report on: a multi-level, Company-
scoped, multi-currency-aware Chart of Accounts. This is the **first Phase 7 sprint** and, per this platform's
own repeated "Foundation first" precedent (Phase 3.5 Attachment, Phase 4.5 Inventory Stock Ledger, Phase 6's
own Bin/Warehouse Task sequencing), it is scoped **structurally**, not transactionally - no Journal Entry, no
AP/AR, no posting logic exists yet, and none is invented to make this sprint feel more complete than it is.

## Actors

- **Finance Manager / Controller** - designs and maintains the Chart of Accounts: creates Account Groups/
  Types/Codes, builds the multi-level tree, decides which Accounts allow posting, activates/deactivates/
  closes Accounts.
- **Future Finance features** (Journal, Voucher, General Ledger, AR, AP - not built this sprint) - the
  intended future consumers of `IsPostingAllowed`/`Status`/`AccountGroup`/`CurrencyId`, read-only from this
  aggregate's own public API once they exist.

## Preconditions

- Sales, Purchase, Inventory, and Warehouse Management (all four milestone prerequisites) are complete -
  verified before starting.
- Currency (MasterData) and Organization (Core) both already exist and expose public REST APIs this sprint
  reads from.

## Input

- **Create**: `AccountCode` (unique per Company), `AccountName`, `AccountGroup` (Asset/Liability/Equity/
  Revenue/Expense), `AccountType` (a finer classification, validated consistent with `AccountGroup` -
  Business Rule 4), optional `ParentAccountId`, `IsPostingAllowed`, optional `CurrencyId`, `EffectiveDate`,
  optional `Remark`.
- **Update**: `AccountName`, `AccountType`, `IsPostingAllowed`, optional `CurrencyId`, optional `Remark` -
  everything else immutable (Constraints).
- **Reparent**: a new `ParentAccountId` (nullable, to detach to root).
- **Activate** / **Deactivate** / **Close**: no payload beyond the Account's own Id.

## Business Rules

1. **`Account` is a Company-owned aggregate** (`ERP.Modules.Finance.Domain/Accounts/`, this platform's first
   Finance module aggregate, new `finance` schema). Self-referencing multi-level tree via nullable
   `ParentAccountId` - the exact same pattern Organization's own `Department` hierarchy already established
   (`Guid? ParentDepartmentId`, no materialized path/closure table, unlimited depth) - reused, not
   reinvented, since it is this platform's only prior precedent for a self-referencing business hierarchy.
2. **`AccountCode` is unique per Company** (case-insensitive, trimmed/upper-cased at Create, mirrors `Bin.Code`'s
   own per-Warehouse uniqueness convention scaled to per-Company) and **immutable after Create** - a code
   correction is Close-and-recreate, mirroring `Bin`'s own Code immutability and every prior module's
   "structural identity fields never change" convention.
3. **`AccountGroup` is immutable after Create** (Asset/Liability/Equity/Revenue/Expense - the five classic
   double-entry classifications every later Journal/GL feature will rely on to know which side of the
   accounting equation an Account sits on) - changing an Account's fundamental classification after Ledger
   activity could exist (even though none does yet) is never safe, so this platform closes the door on it
   structurally from day one rather than leaving it open and hoping a future sprint remembers to guard it.
4. **`AccountType` must be consistent with its own `AccountGroup`**, validated at Create and Update
   (`ACCOUNT_TYPE_GROUP_MISMATCH` otherwise) - each `AccountType` value belongs to exactly one `AccountGroup`
   (e.g. `CurrentAsset`/`FixedAsset`/`OtherAsset` → `Asset`; `CurrentLiability`/`LongTermLiability` →
   `Liability`; `OwnerEquity`/`RetainedEarnings` → `Equity`; `OperatingRevenue`/`OtherRevenue` → `Revenue`;
   `CostOfGoodsSold`/`OperatingExpense`/`OtherExpense` → `Expense`) - a small, real domain validation, not
   just two independent free-standing enums a caller could mismatch.
5. **Parent/Child `AccountGroup` consistency**: a child Account's `AccountGroup` must equal its parent's own
   `AccountGroup` (`ACCOUNT_GROUP_MUST_MATCH_PARENT`) - an Asset-group Account can never be nested under a
   Liability-group parent. Checked at both Create (when `ParentAccountId` is supplied) and Reparent.
6. **No self-parent, no cycles beyond direct self-reference this sprint** - mirrors `Department.Reparent`'s
   own guard exactly (`ACCOUNT_CANNOT_BE_OWN_PARENT` when `newParentAccountId == Id`); deeper cycle detection
   (an ancestor being reparented under its own descendant) is the same **documented, not solved** gap
   `Department`'s own hierarchy already carries in this platform - not a regression introduced here.
7. **Posting Allowed is declared-only metadata this sprint** - `IsPostingAllowed` is stored and returned by
   every read, but **nothing in this sprint enforces it** (no Journal Entry exists to check it against). This
   is the honest, structural reading of "No posting logic" - the field exists because Journal/Voucher will
   need it, not because this sprint pretends to use it.
8. **Currency is optional** - an Account may declare a specific `CurrencyId` (validated via
   `ICurrencyValidationService`, must exist and be `Active`) for foreign-currency-denominated Accounts (e.g.
   a USD bank account inside a company whose functional currency is different), or leave it unset to mean
   "functional currency" - this platform has no Company-level "functional/base currency" field yet
   (Organization's `Company` aggregate does not carry one), so "unset = functional currency" is a documented
   convention, not a resolved concrete default.
9. **Status lifecycle**: `Active` (default at Create) ⇄ `Inactive` (reversible, explicit
   `Activate`/`Deactivate` commands) → `Closed` (terminal, one-way, explicit `Close` command, sets
   `ClosingDate`). A `Closed` Account can never be Activated/Deactivated/Updated/Reparented again
   (`ACCOUNT_CLOSED_IMMUTABLE`) - "Closing Account" is deliberately modeled as a distinct, permanent lifecycle
   state from the reversible Active/Inactive toggle, not a third value of the same switch.
10. **Company integration is structural, not a new cross-module port.** `Account` is
    `CompanyOwnedAggregateRoot<Guid>` - every command derives its own `CompanyId` from
    `ICurrentUserContext.CompanyId`, exactly like every other Company-owned aggregate in this platform (`Bin`,
    `WarehouseTask`, `PickList`, etc.) - none of which re-validates its own ambient `CompanyId` against
    Organization's API either. "Integrate with Organization/Company" is satisfied by this existing, proven
    platform convention, not a new HTTP port this sprint invents.
11. **Multi-level Account Tree** (`GetAccountTreeQuery`) is a computed read - loads every Account for the
    caller's Company (flat), then assembles the parent/child tree in memory, returning a nested DTO rooted at
    every Account with no parent (or, if a caller supplies a starting `AccountId`, rooted there instead). No
    materialized/cached tree state is persisted - mirrors this platform's own repeated "computed read, never
    stored state" convention (Wave's own Consolidated Pick View, Zone Picking, Route Optimization).
12. **No Workflow-module approval routing** - mirrors the Master Data precedent (Warehouse, Product, Customer,
    Supplier are all direct, permission-gated CRUD, no approval chain) rather than the transactional-document
    precedent (Purchase Order, Sales Order) - a Chart of Accounts is structural master data, not a
    transaction.

## Constraints

- `AccountCode`/`AccountGroup` are immutable after Create.
- `ParentAccountId` may change only via the dedicated `Reparent` command (mirrors `Department`'s own
  separation of `Update` from `Reparent`), never through `Update`.
- A `Closed` Account is fully immutable (Constraint mirrors Business Rule 9) - no command except reading it
  succeeds.
- **This sprint introduces no Journal Entry, no AP/AR, no posting logic of any kind** - `IsPostingAllowed` is
  the only surface area a future posting feature will consume, and it is declared-only (Business Rule 7).
- **Known platform gap, not closed by this sprint**: Phase 3.4's own "Security Hardening" (MFA, OIDC
  federation, Argon2id, rate limiting, CORS allow-listing, security headers) remains incomplete
  (`docs/PROGRESS.md`'s own Phase 3.4 section) despite being listed as a Phase 7 prerequisite. Chart of
  Accounts itself is structural master data with no monetary transaction surface, so this sprint proceeds -
  but Journal/Voucher/AP/AR (real money movement) must not be built until Security Hardening is closed,
  consistent with CLAUDE.md's own Security Rules. This is flagged here explicitly, not silently ignored.

## Dependencies

- Currency (MasterData) - new `ICurrencyValidationService` (Finance's own module-local copy, identical shape
  to Purchase's/Sales'/Inventory's own existing copies, backed by `GET /api/v1/master/currencies/{id}`).
- Organization (Core) - no new cross-module port; satisfied structurally via `CompanyOwnedAggregateRoot`
  (Business Rule 10).
- Audit (`IAuditableCommand` on every command).
- Permission module (new `Finance.Account.*` permissions).
- Explicitly **not** a dependency this sprint: Journal, Voucher, General Ledger, AR, AP (none exist yet -
  this sprint is their future foundation, not their consumer).

## Workflow

```
(Create) --> Active
Active --Deactivate--> Inactive
Inactive --Activate--> Active
Active/Inactive --Close--> Closed (terminal, ClosingDate set)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `Finance.Account.Create` | Create an Account |
| `Finance.Account.Read` | Read/search Accounts and the Account Tree |
| `Finance.Account.Update` | Update Name/Type/Currency/PostingAllowed/Remark |
| `Finance.Account.Reparent` | Change an Account's Parent |
| `Finance.Account.Activate` | Reactivate an Inactive Account |
| `Finance.Account.Deactivate` | Deactivate an Active Account |
| `Finance.Account.Close` | Permanently close an Account |

## Required Data

Account: `Id`, `TenantId`, `CompanyId`, `AccountCode`, `AccountName`, `AccountGroup`, `AccountType`,
`ParentAccountId` (nullable), `IsPostingAllowed`, `CurrencyId` (nullable), `Status`, `EffectiveDate`,
`ClosingDate` (nullable), `Remark` (nullable), `CreatedAt`/`By`, `UpdatedAt`/`By`, `RowVersion`.

## API Candidates

- `POST /api/v1/finance/accounts`
- `GET /api/v1/finance/accounts`
- `GET /api/v1/finance/accounts/{id}`
- `GET /api/v1/finance/accounts/tree`
- `PUT /api/v1/finance/accounts/{id}`
- `POST /api/v1/finance/accounts/{id}/reparent`
- `POST /api/v1/finance/accounts/{id}/activate`
- `POST /api/v1/finance/accounts/{id}/deactivate`
- `POST /api/v1/finance/accounts/{id}/close`

## Database Candidates

`finance.Account` - new schema, new module. `UX_Account_Company_Code` (unique per Company), plus indexes on
`TenantId`/`CompanyId`/`ParentAccountId`/`AccountGroup`/`Status`. No physical FK to MasterData's Currency
table - `CurrencyId` is a loosely-validated `Guid?` checked at write time via `ICurrencyValidationService`,
per `module-boundary-standard.md`.

## Acceptance Criteria

- Given a unique `AccountCode` within the Company, when Created, then the Account exists with `Status ==
  Active`.
- Given an existing `AccountCode` within the same Company, when Created again, then
  `ACCOUNT_CODE_ALREADY_EXISTS` is thrown.
- Given `AccountGroup = Asset` and `AccountType = CurrentLiability`, when Created, then
  `ACCOUNT_TYPE_GROUP_MISMATCH` is thrown.
- Given a parent Account with `AccountGroup = Asset`, when a child is Created with `AccountGroup = Liability`,
  then `ACCOUNT_GROUP_MUST_MATCH_PARENT` is thrown.
- Given an Account, when Reparent is called with its own Id, then `ACCOUNT_CANNOT_BE_OWN_PARENT` is thrown.
- Given a `Closed` Account, when Update/Reparent/Activate/Deactivate is called, then
  `ACCOUNT_CLOSED_IMMUTABLE` is thrown.
- Given three Accounts forming a two-level tree under one root, when the Account Tree is queried, then the
  root's own children collection contains exactly the two direct children, correctly nested.
- Given an `Account` belonging to another Company, when read/updated/closed by a caller in a different
  Company, then `EntityNotFoundException` is thrown.

## Edge Cases

- An Account with `ParentAccountId` pointing to an Account that does not exist or belongs to another Company:
  rejected at Create/Reparent (`EntityNotFoundException`) - never silently orphaned.
- Reparenting an Account that has its own children: children are **not** cascaded/re-validated against the
  new parent's `AccountGroup` this sprint (only the directly-reparented Account's own `AccountGroup` is
  checked against its new parent) - a documented, narrow scope; since `AccountGroup` is immutable and every
  child already shares its own parent's `AccountGroup` transitively by Business Rule 5's own construction at
  each level, moving a subtree only needs the reparented node's own single-level check to remain consistent.
- Deleting an Account is **not supported this sprint** - Close is the only terminal action, deliberately
  narrower than `Bin`'s own Delete-if-Inactive precedent, since a Chart of Accounts entry (even unused) is
  audit-relevant reference data future Journal Entries may eventually cite, never truly disposable.

## Unit Test

- `AccountTests`: Create guards (Code required, Group/Type consistency, Group/Parent consistency, self-parent
  rejection via Reparent), Status transitions (Activate/Deactivate/Close), Closed-immutability guard on every
  mutating method, Update guards.

## Integration Test

- `AccountRepositoryTests`: round-trip persistence.
- `AccountPermissionTests`: reflection-based, all 7 permissions.
- `AccountCompanyGuardTests`: cross-company isolation.
- `AccountPipelineEndToEndTests`: Create → Update → Reparent → Deactivate → Activate → Close full lifecycle;
  duplicate-Code rejection scoped per Company; Group/Type mismatch rejection; Group/Parent mismatch
  rejection; Closed-immutability across every mutating command; Account Tree assembly across a 3-level
  hierarchy.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

**New top-level module** `ERP.Modules.Finance` (sibling to `Sales`/`Purchase`/`Inventory`/
`WarehouseManagement`/`MasterData`), scaffolded exactly like `WarehouseManagement` was: four projects
(`ERP.Modules.Finance.Domain`/`.Application`/`.Infrastructure`/`.Api`) plus two test projects
(`tests/Finance/ERP.Modules.Finance.{UnitTests,IntegrationTests}`), registered in `ERP.slnx`, wired into
`src/Host/ERP.WebHost/Program.cs` (`AddApplicationPart` + `AddFinanceModule(configuration)`) exactly like
every prior module's own Host registration.

## Aggregate shape

| Account (`CompanyOwnedAggregateRoot<Guid>`, `finance` schema) | |
|---|---|
| AccountCode | string, unique per Company, immutable |
| AccountName | string, mutable |
| AccountGroup | `AccountGroup`: Asset=0/Liability=1/Equity=2/Revenue=3/Expense=4 - immutable |
| AccountType | `AccountType`: a finer enum, mutable but must stay consistent with AccountGroup |
| ParentAccountId | Guid?, same-module self-reference, mutable only via `Reparent` |
| IsPostingAllowed | bool, mutable |
| CurrencyId | Guid?, mutable, validated when set |
| Status | `AccountStatus`: Active=0/Inactive=1/Closed=2 |
| EffectiveDate | DateOnly (or DateTimeOffset, matching this platform's own date-field convention), immutable |
| ClosingDate | DateTimeOffset?, set only by `Close` |
| Remark | string? |

No owned child entities - flat, same shape discipline as `Bin`/`Department`.

## CQRS shape

Commands: `CreateAccountCommand`, `UpdateAccountCommand`, `ReparentAccountCommand`, `ActivateAccountCommand`,
`DeactivateAccountCommand`, `CloseAccountCommand`. Queries: `GetAccountByIdQuery`, `SearchAccountsQuery`,
`GetAccountTreeQuery`.

## Module boundary confirmation

`docs/standards/module-boundary-standard.md` already has a "Finance Module" section (Owns: General Ledger,
Journal, Voucher, **Account**, AR, AP, Payment, Receipt, Cost Center, Asset Posting; May Read: Sales,
Purchase, Inventory, Project; Never Updates: Sales, Purchase, Inventory) - `Account` was already anticipated
there before this sprint; no edit needed to that section itself, only confirmation that this sprint's own
scope (`Account` only, no GL/Journal/Voucher/AR/AP) stays inside it.

## Integration Points (future sprints, not built now)

- Journal/Voucher/General Ledger will be the first real consumers of `IsPostingAllowed`/`AccountGroup`/
  `CurrencyId` - none of that enforcement exists yet.
- A Company-level "functional/base currency" field does not exist on Organization's `Company` aggregate -
  Account's own "unset `CurrencyId` = functional currency" convention (Business Rule 8) is honest but
  unresolved; a future Organization sprint could add one.
- Deeper cycle detection on `Reparent` (beyond direct self-parent) remains an accepted, documented gap,
  mirroring `Department`'s own identical limitation - not introduced by this sprint, not solved by it either.
- Security Hardening (Phase 3.4) remains incomplete - must close before any real-money Finance feature
  (Journal/Voucher/AP/AR) is built on top of this foundation (Constraints).

## Amendment (2026-07-25) — Account Category (three-tier classification)

A follow-up instruction on this same sprint added **Account Category** as a named requirement distinct from
both Account Group and Account Type. Reviewing the original design: what this document originally called
`AccountType` (`CurrentAsset`/`FixedAsset`/`CurrentLiability`/... - a mid-tier grouping under `AccountGroup`)
is exactly what "Account Category" means in standard CoA design. This amendment therefore **renames** that
original enum to `AccountCategory` (same values, same `IsConsistentWith(AccountGroup)` validation, same
`ACCOUNT_TYPE_GROUP_MISMATCH`-shaped guard, now `ACCOUNT_CATEGORY_GROUP_MISMATCH`) and introduces a **new,
more granular** `AccountType` beneath it - the true three-tier hierarchy `AccountGroup` → `AccountCategory` →
`AccountType` a commercial Chart of Accounts needs:

- `CurrentAsset` → `Cash`/`Bank`/`AccountsReceivable`/`Inventory`/`PrepaidExpense`/`OtherCurrentAsset`
- `FixedAsset` → `Land`/`Building`/`MachineryEquipment`/`Vehicle`/`AccumulatedDepreciation`/`OtherFixedAsset`
- `OtherAsset` → `IntangibleAsset`/`OtherNonCurrentAsset`
- `CurrentLiability` → `AccountsPayable`/`AccruedLiability`/`ShortTermLoan`/`TaxPayable`/
  `OtherCurrentLiability`
- `LongTermLiability` → `LongTermLoan`/`BondsPayable`/`OtherLongTermLiability`
- `OwnerEquity` → `ShareCapital`/`AdditionalPaidInCapital`/`OwnerDrawings`
- `RetainedEarnings` → `RetainedEarnings`/`CurrentYearEarnings`
- `OperatingRevenue` → `SalesRevenue`/`ServiceRevenue`
- `OtherRevenue` → `InterestIncome`/`OtherIncome`
- `CostOfGoodsSold` → `CostOfGoodsSold`
- `OperatingExpense` → `SalaryExpense`/`RentExpense`/`UtilitiesExpense`/`DepreciationExpense`/
  `OtherOperatingExpense`
- `OtherExpense` → `InterestExpense`/`OtherExpense`

**Business Rules (additive)**:

16. `AccountType` must be consistent with its own `AccountCategory` (`ACCOUNT_TYPE_CATEGORY_MISMATCH`
    otherwise), checked at Create and Update - the identical validation shape Business Rule 4 already
    established one level up (`AccountCategory` consistent with `AccountGroup`). Both checks compose: an
    Account's `AccountType` transitively determines its `AccountCategory`, which transitively determines its
    `AccountGroup` - all three are stored explicitly on the aggregate (never derived-only at read time), so
    every future Journal/GL consumer can filter/report on any of the three tiers directly without a join or
    a lookup table.
17. `AccountType` is **mutable** (like `AccountCategory` was already), independent of `AccountCode`/
    `AccountGroup`'s own immutability - a Finance Manager refining an Account's classification after Create
    (e.g. moving `Bank` → `Cash` within the same `CurrentAsset` Category) does not require Close-and-recreate,
    since neither the Account's identity (`AccountCode`) nor its fundamental accounting-equation side
    (`AccountGroup`) changes.

**Required Data (additive)**: `Account` gains `AccountCategory` (renamed from the original `AccountType`
column) and a new `AccountType` (`Guid`-free, plain enum) column.

**API/Database**: no new endpoints - `CreateAccountRequest`/`UpdateAccountRequest`/`AccountDto`/
`SearchAccountsQuery` all gain `AccountCategory`/`AccountType` fields in place of the original single
`AccountType` field. Migration `AddAccountCategory` renames the existing `AccountType` column to
`AccountCategory` and adds a new `AccountType` column (both non-nullable `int`, same `finance.Account`
table) - no data loss, since every existing row's original `AccountType` value becomes its
`AccountCategory` value unchanged, and a real production system would require a one-time data-migration
default for the new `AccountType` column (not needed here - JSONL is the only pre-existing "data").

**Acceptance Criteria (additive)**: Given `AccountCategory = CurrentLiability` and `AccountType = Cash`, when
Created, then `ACCOUNT_TYPE_CATEGORY_MISMATCH` is thrown. Given `AccountCategory = CurrentAsset` and
`AccountType = Bank`, when Created, then the Account exists with all three tiers stored.

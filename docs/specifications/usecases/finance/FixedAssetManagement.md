# Fixed Asset Management

Ninth Phase 7 Finance sprint. **Fixed Asset owns the asset master and its lifecycle only — it never updates
General Ledger directly.** Acquisition/Capitalization/Disposal/Retirement accounting is created exclusively
through Finance's own pre-existing `CreateVoucherCommand`/`VoucherPostingService` pipeline — the identical
"owns the document, never the balance" boundary Voucher established and every subsequent Phase 7 sprint
(AP, AR, Cash, Bank, Budget) has reused unchanged. Depreciation calculation, Financial Closing, Exchange
Difference, Tax Posting, Financial Dashboard, and Financial Reports remain separate, not-started, later
Phase 7 sprints — this spec defines extension points for Depreciation only, it does not implement it.

## Business Goal

Give Finance a single, auditable system of record for every capital asset a Company owns — from the moment
it is acquired through capitalization, in-service use, inter-location/inter-custodian transfer, and eventual
disposal or retirement — so that:

- Asset cost and location/custodian history are traceable at any point in time (audit, insurance, physical
  verification).
- Acquisition and disposal accounting is posted through the same controlled Voucher/Journal pipeline as
  every other Finance transaction, never as an ad hoc manual Journal Entry.
- Asset Cost and Accumulated Depreciation (once a future Depreciation sprint exists) remain reconcilable
  against General Ledger's own `LedgerBalance`, because Fixed Asset never mutates a balance itself — it only
  ever references the `Voucher`/`JournalEntry` that did.
- Future Depreciation, Financial Closing, and Financial Reports sprints have a stable, already-integrated
  Asset Master to build on, instead of retrofitting one under time pressure.

## Actors

- **Finance Manager / Fixed Asset Officer** — creates Asset Categories, registers Asset Masters, records
  Acquisition/Capitalization/Additional Cost/Revaluation, initiates Transfer and Disposal/Retirement.
- **Approver** (Workflow-module role, configurable) — approves Capitalization and Disposal/Retirement via
  the existing Workflow module, mirroring Voucher/AP/AR/Budget's own approval pattern.
- **Asset Custodian** — the Employee/Department/User a Transfer moves an asset to; recorded as plain
  reference data (no HR module exists yet, the same documented limitation Cash Management's own `Custodian`
  field already accepted).
- **Auditor** — reads Asset History, Asset Attachment, and Asset Valuation/Revaluation trail; never mutates.
- **System** — `AutomaticPostingResolver`/`VoucherPostingService` (reused, not rebuilt) create the
  accounting Voucher once Capitalization or Disposal/Retirement is approved.

## Preconditions

- Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Cash, Bank, and Budget are already
  complete (confirmed live in the repository — see `src/Modules/Finance/README.md`).
- A Company has at least one Fiscal Year/`FiscalPeriod` `Open` before any Voucher-posting Fixed Asset command
  (Capitalize, Dispose/Retire, Revalue) can run — reuses `FiscalPeriodResolution.RequireOpenAsync` unchanged.
- Asset acquisition/capitalization/disposal Accounts (Fixed Asset control account, Accumulated Depreciation
  control account — declared only, not posted to by this sprint —, Accounts Payable/Cash/Bank control
  account, Gain/Loss on Disposal account) must already exist in Chart of Accounts with `IsPostingAllowed` and
  `AccountGroup = Asset` (or `Revenue`/`Expense` for the Gain/Loss account), the same precondition every
  prior posting-capable Finance feature already assumes of its own control accounts (AP's `PayableAccountId`,
  AR's `ReceivableAccountId`, Cash's/Bank's `LinkedGlAccountId`).
- Organization's Company/Department master data exists for Asset Location's/Custodian's Department reference.
- Attachment Foundation, Workflow, and Audit are already complete platform capabilities, reused unchanged.

## Domain Model — Aggregates

Mirrors this module's own established shapes: a flat Company-owned master-data aggregate for classification
(`AssetCategory`, the `Account`/`CashAccount`/`BankAccount` shape), and a header aggregate with append-only
owned history collections for the asset itself (the `Voucher`/`SupplierInvoice` shape, minus a Lines
collection — an Asset Master has no debit/credit lines of its own; its accounting is expressed through
`VoucherLineRequest[]` built by a posting service, exactly like AP/AR/Cash/Bank/Budget already do).

### `AssetCategory` (Company-owned, flat)

Classification master data — this sprint's structural equivalent of `Account`, not a rebuild of Chart of
Accounts itself.

- `CategoryCode` (unique per Company, immutable)
- `CategoryName` (mutable)
- `AssetClass` (enum: `Land` / `Building` / `Machinery` / `Vehicle` / `FurnitureAndFixture` /
  `ComputerAndIT` / `Intangible` / `Other` — the "Asset Class" requirement; a coarser classification than
  `AssetCategory` itself, one field on this same aggregate rather than a fourth aggregate, mirroring how
  Chart of Accounts folded `AccountCategory` and `AccountType` onto one `Account` row rather than three
  separate tables)
- `AssetAccountId` (the Fixed Asset control Account this Category's Assets capitalize into — validated
  `IsPostingAllowed`/`Active`/`AccountGroup = Asset`, same-module reuse of `IAccountRepository`, no HTTP hop)
- `AccumulatedDepreciationAccountId` (declared only this sprint — validated the same way, but never posted
  to; the explicit extension point for the future Depreciation sprint)
- `DepreciationExpenseAccountId` (declared only, same reasoning)
- `DefaultUsefulLifeMonths` (nullable int — declared only, consumed by the future Depreciation sprint, never
  read by anything in this sprint; documented, not implemented, matching CLAUDE.md's explicit "do not
  implement Depreciation calculation" instruction)
- `Status` (`Active` ⇄ `Inactive`)

Business rules: `CategoryCode` unique per Company (`ASSET_CATEGORY_CODE_DUPLICATE`); `AssetAccountId` must
reference an `Active`, `IsPostingAllowed`, `AccountGroup = Asset` Account
(`ASSET_CATEGORY_ACCOUNT_NOT_POSTING_ALLOWED` / `ASSET_CATEGORY_ACCOUNT_NOT_ASSET_GROUP`) — the same
validation shape `CashAccount`/`BankAccount` already apply to `LinkedGlAccountId`.

### `FixedAsset` (Company-owned, header + owned collections)

- `AssetNumber` (unique per Company, generated by a new in-module `IAssetNumberGenerator` — no shared
  Document Number module exists in this platform, per the same documented decision RFQ's own numbering
  already made; format `FA-{Year}-{Sequence}`)
- `AssetName`
- `AssetCategoryId` (validated `Active`, same-module read)
- `AcquisitionDate`
- `AcquisitionCost` (the original purchase cost — immutable once set at Acquire)
- `AdditionalCost` (running total of capitalized post-acquisition costs — see `AddAdditionalCost` below)
- `CapitalizedCost` (computed: `AcquisitionCost + AdditionalCost`; the amount actually posted to the Fixed
  Asset control Account at Capitalize — frozen at the moment of Capitalization, not recomputed afterward, so
  a later `AddAdditionalCost` while `InService` is tracked but does not retroactively change what was
  already posted; matches the "Asset Cost and Accumulated Depreciation must remain reconcilable with Finance
  accounting records" instruction — the posted amount and the aggregate's own record of what was posted must
  always agree)
- `SupplierId` (nullable, validated via a new Finance-local `ISupplierValidationService` — reuses the exact
  port shape Accounts Payable already built, a second, independent Finance-local copy per
  `module-boundary-standard.md`'s no-shared-library convention, not a shared reference)
- `SupplierInvoiceId` (nullable — a documented, loose same-Company reference to AP's own `SupplierInvoice`,
  never a foreign key; acquisition may originate from a Supplier Invoice or be recorded standalone)
- `WarehouseLocationId` / plain `LocationDescription` (Asset Location — reuses Warehouse/Organization
  reference data where the asset's physical location is a warehouse; a plain string fallback for locations
  outside Warehouse's own model, e.g. an office floor or a vehicle)
- `DepartmentId` (Asset Custodian at the Department level, validated via a new Finance-local
  `IDepartmentValidationService` — reuses the exact port shape Purchase Request's own `PurchaseRequest`
  already built)
- `CustodianName` (plain string — the individual holder of the asset; no HR/Employee module exists yet,
  documented the same way Cash Management's own `Custodian` field already is)
- `CurrencyId` (validated via the existing `ICurrencyValidationService`, same-module reuse)
- `Status` (`Draft` → `Acquired` → `Capitalized` → `InService` → `Disposed` / `Retired`; `InService` →
  `InService` after `Transfer` — see Lifecycle below)
- `WorkflowInstanceId` (nullable — set by Capitalize's Submit and by Dispose/Retire's Submit; a new
  `WorkflowInstanceId` each time, mirroring `SupplierInvoice`'s single-field reuse across its own lifecycle)
- `CapitalizationVoucherId` (nullable — the only balance-affecting reference this aggregate stores for
  Capitalization)
- `DisposalVoucherId` (nullable — the only balance-affecting reference this aggregate stores for
  Disposal/Retirement)
- `DisposalDate` / `DisposalProceeds` / `DisposalReason` (nullable, set only by Dispose)
- `RetirementDate` / `RetirementReason` (nullable, set only by Retire — Retirement is a Disposal without
  proceeds, see Lifecycle below)
- `RemarksRemark` (free text)

Owned collections (append-only, never edited or deleted — the "preserve asset history and auditability"
instruction):

- `AssetTransferHistory[]` — one row per `Transfer`: `TransferDate`, `FromLocation`/`ToLocation`,
  `FromDepartmentId`/`ToDepartmentId`, `FromCustodianName`/`ToCustodianName`, `Reason`, `PerformedByUserId`.
- `AssetValuationHistory[]` — one row per `Revalue`: `ValuationDate`, `PreviousValue`, `NewValue`,
  `RevaluationReason`, `AppraisedBy` (plain string), `PerformedByUserId`. Distinct from `AdditionalCost` —
  Revaluation records an independent fair-value assessment (up or down), Additional Cost records a further
  capitalized spend; both are visible on the same Asset History timeline but never conflated into one number.
- `AssetStatusHistory[]` — one row per lifecycle transition: `FromStatus`, `ToStatus`, `ChangedAtUtc`,
  `ChangedByUserId`, optional `Reason` — the canonical **Asset History** requirement, a superset of what the
  Transfer/Valuation collections already narrate for their own transition types.

`FixedAsset` raises one domain event per transition (`FixedAssetAcquired`, `FixedAssetCapitalizationSubmitted`,
`FixedAssetCapitalized`, `FixedAssetCapitalizationRejected`, `FixedAssetAdditionalCostAdded`,
`FixedAssetTransferred`, `FixedAssetRevalued`, `FixedAssetDisposalSubmitted`, `FixedAssetDisposed`,
`FixedAssetRetired`, `FixedAssetDisposalRejected`) — mirrors every other Finance aggregate's own
one-event-per-transition convention, consumed by Audit unchanged (no bespoke Fixed Asset audit code) and
available for the future Financial Dashboard/Reports sprints without requiring any change to this aggregate.

Note: **Asset Attachment** is a requirement, delivered the same way Voucher/AP/AR/Cash/Bank/Budget already
deliver it — frontend-only, `AttachmentPanel.vue` with `entity-type="Finance.FixedAsset"`, zero backend
Attachment dependency, zero new aggregate.

## Lifecycle

```
Draft → Acquired → Capitalized → InService → Disposed
                                      │           ↑ (mutually exclusive terminal states)
                                      │
                                      └────────→ Retired

InService → InService  (Transfer — does not change Status)
InService → InService  (Revalue — does not change Status)
InService → InService  (AddAdditionalCost while InService — does not change Status)
Capitalized → InService  (automatic, see below)
```

- **Draft** — `Create`: header recorded (Category, Name, expected Location/Department), no cost yet, no
  accounting impact. Fully mutable, same "Draft is freely editable" convention every other Finance document
  uses.
- **Acquired** — `Acquire`: `AcquisitionDate`/`AcquisitionCost`/`SupplierId`/`SupplierInvoiceId`/`CurrencyId`
  recorded. Still no accounting impact — acquisition record-keeping is separate from the moment cost is
  actually posted to the books, matching the "Support: Acquisition, Capitalization" as two distinct
  requirements rather than one combined step. `AddAdditionalCost` is also permitted from `Acquired` (a
  pre-capitalization cost addition, e.g. import duty invoiced before the asset goes into service).
- **Capitalized** — `SubmitForCapitalization` (`Acquired` → pending; starts a Workflow approval instance,
  `documentType = "FixedAssetCapitalizationApproval"`) → on final Approval,
  `FixedAssetCapitalizationWorkflowOutcomeHandler` calls `FixedAssetPostingService.PostCapitalizationAsync`
  (Debit `AssetCategory.AssetAccountId` for `CapitalizedCost`, Credit either `SupplierInvoice`'s own
  `PayableAccountId` — if `SupplierInvoiceId` is set, via a Finance-local read of that Invoice's Payable
  Account — or a caller-supplied `OffsetAccountId` for a standalone/cash acquisition) through the
  pre-existing `CreateVoucherCommand`(`VoucherType.Journal`, `VoucherNumber = "FA-CAP-" + AssetNumber`) then
  `VoucherPostingService.PostAsync` directly — posted immediately from `Draft`, the same "the Invoice's own
  approval already authorized it" reasoning AP/AR already apply, since Capitalization's own approval is the
  authorization here. A Rejected outcome returns the Asset to `Acquired` (`FixedAssetCapitalizationRejected`),
  never destructive.
- **InService** — set automatically, the same instant `Capitalized` is reached (posting succeeds ⇒ status is
  `InService`; `Capitalized` itself is not a separately-observable persisted state, it is the transition
  moment) — matches the sprint's own required lifecycle string while keeping "posted and ready for use" as
  one atomic outcome, avoiding an artificial pause between "capitalized" and "in service" that nothing in
  the business rules distinguishes. `Transfer`, `Revalue`, and `AddAdditionalCost` are permitted only while
  `InService`.
- **Disposed** / **Retired** — `SubmitForDisposal` (`InService` → pending; starts a Workflow approval
  instance, `documentType = "FixedAssetDisposalApproval"`, caller declares intended outcome —
  `DisposalKind.Sale` (proceeds > 0) or `DisposalKind.Retirement` (no proceeds, asset scrapped/written off) —
  at Submit time) → on final Approval, `FixedAssetDisposalWorkflowOutcomeHandler` calls
  `FixedAssetPostingService.PostDisposalAsync`: Credit `AssetCategory.AssetAccountId` for the full
  `CapitalizedCost` (removing the asset from the books), Debit `OffsetAccountId` (Cash/Bank/Receivable, for
  `DisposalKind.Sale`'s `DisposalProceeds`) and Debit/Credit a Gain-or-Loss account for the difference between
  proceeds and `CapitalizedCost` (Debit Loss if proceeds < cost, Credit Gain if proceeds > cost — since
  Accumulated Depreciation is not tracked this sprint, book value is treated as `CapitalizedCost` in full;
  a documented simplification the future Depreciation sprint will refine to use net book value instead), via
  the same `CreateVoucherCommand`(`VoucherNumber = "FA-DISP-" + AssetNumber`)/`VoucherPostingService.PostAsync`
  pipeline. `DisposalKind.Retirement` posts the identical Credit-the-Asset-Account leg with `DisposalProceeds
  = 0` and the full `CapitalizedCost` as Loss — Retirement is structurally a Disposal with zero proceeds, not
  a separate posting shape, which is why both terminal states share one Submit/one posting service and differ
  only by which terminal `Status` the outcome handler sets (`Disposed` vs `Retired`) and which reason field
  it stamps. A Rejected outcome returns the Asset to `InService` (`FixedAssetDisposalRejected`).

No lifecycle state beyond what CLAUDE.md specifies is introduced. `Draft`/`Acquired` remain reversible via
plain field edits (`Update`, permitted only in `Draft`/`Acquired`, mirroring `SupplierInvoice`'s own
"editable only pre-approval" rule); every state from `Capitalized` onward is change-only-through-a-named-
transition, never a raw field edit — the same "no direct mutation once transactional" rule Voucher/AP/AR
already enforce on their own `Posted`/`Approved` states.

## Business Rules

1. `AssetNumber` is unique per Company (`FIXED_ASSET_NUMBER_DUPLICATE`), generated in-module by
   `IAssetNumberGenerator`, never caller-supplied — matches Voucher's own caller-supplied-but-immutable
   convention is deliberately *not* reused here; this sprint follows RFQ's/Purchase Request's own
   system-generated-number precedent instead, since "Asset Number" is an explicit named requirement in its
   own right, not an ordinary document number.
2. `Acquire` requires `Status = Draft`; `AcquisitionCost > 0` (`FIXED_ASSET_ACQUISITION_COST_INVALID`).
3. `AddAdditionalCost` requires `Status ∈ {Acquired, InService}`; `Amount > 0`
   (`FIXED_ASSET_ADDITIONAL_COST_INVALID`); appends to `AdditionalCost`, never replaces it.
4. `SubmitForCapitalization` requires `Status = Acquired`; the resolved `FiscalPeriod` for the capitalization
   `PostingDate` must be `Open` (`FiscalPeriodResolution.RequireOpenAsync`, reused unchanged).
5. Capitalization posting requires `AssetCategory.AssetAccountId` to still be `Active`/`IsPostingAllowed` at
   posting time (re-checked, not just at Category-Create time — the same re-validation `VoucherPostingService`
   already performs on every Voucher Line's own Account).
6. `Transfer` requires `Status = InService`; at least one of `ToLocation`/`ToDepartmentId`/`ToCustodianName`
   must differ from the current value (`FIXED_ASSET_TRANSFER_NO_CHANGE`) — a no-op Transfer is rejected, not
   silently accepted, so Asset History never records a vacuous entry.
7. `Revalue` requires `Status = InService`; `NewValue >= 0` (`FIXED_ASSET_REVALUATION_VALUE_INVALID`).
   Revaluation is recorded on `AssetValuationHistory` only — **it does not, by itself, post a Journal Entry**
   this sprint (an explicit, documented scope decision: revaluation accounting — Revaluation Reserve/Equity
   posting — is deferred exactly the way `LedgerBalance` update was deferred for AP/AR's own
   RecordPayment/RecordCollection; recording the valuation fact is in scope, automatically posting its
   accounting consequence is not, since the correct treatment depends on the not-yet-built Depreciation
   feature's own net-book-value calculation). This closes CLAUDE.md's "Asset Revaluation where supported by
   existing product requirements" instruction honestly — supported as a recorded fact and audit trail, not as
   a second, premature posting pipeline.
8. `SubmitForDisposal` requires `Status = InService`; `DisposalKind.Sale` requires `DisposalProceeds >= 0`
   (`FIXED_ASSET_DISPOSAL_PROCEEDS_INVALID`); the resolved `FiscalPeriod` for the disposal `PostingDate` must
   be `Open`.
9. A `Disposed`/`Retired` Asset is fully immutable to every other command
   (`FIXED_ASSET_TERMINAL_STATE_IMMUTABLE`) — the same terminal-immutability convention `Account.Close`/
   `Voucher.Post` already establish.
10. Fixed Asset **never** calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` or writes to
    `LedgerBalance` directly anywhere — only ever `CreateVoucherCommand`/`VoucherPostingService.PostAsync`,
    verified the same way every prior Phase 7 sprint's own security review verified it (direct grep, zero
    references, reported in this sprint's own review too).
11. Company isolation (`EnsureBelongsToCompany`) is applied on every caller-suppliable-id load path
    (`AssetId`, `AssetCategoryId`) — the same IDOR guard every prior Finance aggregate applies.
12. Depreciation is explicitly **not** calculated, scheduled, or posted by any command in this sprint —
    `AccumulatedDepreciationAccountId`/`DepreciationExpenseAccountId`/`DefaultUsefulLifeMonths` are declared
    fields only, read by nothing.

## Constraints

- No new shared library/project reference — Fixed Asset is a new sibling area inside the existing
  `ERP.Modules.Finance.*` projects (`Domain/FixedAssets/`, mirroring `Domain/Bank/`'s own placement), reusing
  `Account`/`IAccountRepository`/`CreateVoucherCommand`/`VoucherPostingService`/`FiscalPeriodResolution`
  same-module with no HTTP hop, exactly like every prior Finance sub-feature.
- Supplier/Department validation are two new, independent Finance-local ports
  (`ISupplierValidationService` mirrors AP's own copy exactly; `IDepartmentValidationService` mirrors
  Purchase Request's own copy exactly) — per `module-boundary-standard.md`, never a shared reference to
  `ERP.Modules.Supplier.*`/`ERP.Modules.Organization.*`.
- No Depreciation calculation, no Financial Closing interaction, no Exchange Difference/Tax Posting, no
  Fixed-Asset-specific Dashboard/Report page — all explicitly out of scope for this sprint per CLAUDE.md.
- No hard delete anywhere — every Fixed Asset row this sprint creates is either immutable-once-posted or
  append-only history; no `Delete` command exists on `FixedAsset` at all (a `Draft` Asset created in error is
  left as an orphaned Draft, the same accepted limitation `PurchaseRequest`'s own Draft state has — no
  business rule requires deleting it, and DDL-level soft-delete columns per CLAUDE.md's Database Rules are
  still present on the table for the platform-wide convention).

## Dependencies

- Chart of Accounts (`Account`, same-module) — Capitalization/Disposal control accounts.
- General Ledger / Journal / Voucher (same-module) — `CreateVoucherCommand`/`VoucherPostingService`/
  `FiscalPeriodResolution`, the exclusive posting path.
- Accounts Payable (same-module, loose reference) — `SupplierInvoiceId`/its `PayableAccountId`, read only.
- Cash / Bank (same-module, loose reference via `OffsetAccountId`) — no new Cash/Bank code, Fixed Asset only
  needs a valid posting Account, whichever module owns it.
- Supplier (new Finance-local `ISupplierValidationService`, HTTP, mirrors AP's own copy).
- Organization (new Finance-local `IDepartmentValidationService`, HTTP, mirrors Purchase Request's own copy).
- Workflow (Finance's own pre-existing `IWorkflowService`/`HttpWorkflowService`, reused unchanged) —
  Capitalization and Disposal/Retirement approval.
- Attachment (frontend-only, `AttachmentPanel.vue`, zero backend dependency, reused unchanged).
- Audit (`IAuditableCommand`, reused unchanged).
- Budget (informational only — no code dependency; a future enhancement could validate Capitalization
  against a Budget Line, explicitly not built this sprint).

## Risk

- **Book-value simplification at Disposal** (Business Rule 8's Gain/Loss computed against full
  `CapitalizedCost`, not net-of-depreciation) understates Gain/overstates Loss until Depreciation exists —
  documented, not hidden; the future Depreciation sprint must revisit `FixedAssetPostingService
  .PostDisposalAsync` to subtract Accumulated Depreciation once that balance exists.
- **Revaluation without a posting consequence** (Business Rule 7) could read as incomplete to an auditor
  expecting an equity movement — mitigated by writing this decision explicitly into both this spec and the
  aggregate's own class documentation, the same transparency AP's "RecordPayment does not move cash yet" gap
  already used successfully.
- **No Line-level Product/Quantity reconciliation to a Purchase Order/Goods Receipt** (unlike AP's own
  Three-Way Matching) — Fixed Asset links only to a `SupplierInvoiceId`, header-level; a multi-asset invoice
  requires one `FixedAsset` created per asset with the same `SupplierInvoiceId`, then that Invoice's own
  `PaidAmount`/matching is unaffected by Fixed Asset (Fixed Asset never writes to `SupplierInvoice`).
- **Custodian is a plain string** (no HR/Employee module) — accepted, matches Cash Management's own
  documented limitation; a future HR module can promote `CustodianName` to a real `EmployeeId` reference
  without a breaking change (additive nullable column).

## Acceptance Criteria

1. **Given** an Active `AssetCategory` with a valid `AssetAccountId`, **when** a Fixed Asset Officer creates
   a `FixedAsset` in `Draft` and calls `Acquire` with a positive `AcquisitionCost`, **then** the Asset moves
   to `Acquired` with no Voucher/JournalEntry created.
2. **Given** an `Acquired` Asset, **when** `SubmitForCapitalization` is called and the resulting Workflow
   approval reaches a final Approved outcome, **then** the Asset becomes `InService`, a `Voucher` is created
   and Posted (Debit Asset Account / Credit the resolved offset for `CapitalizedCost`), and
   `CapitalizationVoucherId` is set — a real `JournalEntry`/`LedgerBalance` movement is confirmed by an
   end-to-end integration test, mirroring `SupplierInvoicePipelineEndToEndTests`.
3. **Given** the same Workflow approval instead reaches a final Rejected outcome, **then** the Asset returns
   to `Acquired`, `CapitalizationVoucherId` remains null, and no Voucher/JournalEntry exists.
4. **Given** an `InService` Asset, **when** `Transfer` is called with a new Location/Department/Custodian,
   **then** `AssetTransferHistory` gains one new row, `AssetStatusHistory` does **not** gain a row (Status is
   unchanged by Transfer), and the Asset's current Location/Department/Custodian fields reflect the new
   values while every prior `AssetTransferHistory` row remains unchanged (append-only).
5. **Given** an `InService` Asset, **when** `SubmitForDisposal(DisposalKind.Sale, proceeds)` reaches a final
   Approved outcome, **then** the Asset becomes `Disposed`, a Voucher is Posted removing the full
   `CapitalizedCost` from the Asset Account and recording Gain/Loss correctly for proceeds above/below/equal
   to cost (three separate test cases), and the Asset is confirmed immutable to `Transfer`/`Revalue`/
   `AddAdditionalCost` afterward.
6. **Given** an `InService` Asset, **when** `SubmitForDisposal(DisposalKind.Retirement)` reaches a final
   Approved outcome, **then** the Asset becomes `Retired`, `DisposalProceeds = 0`, and the full
   `CapitalizedCost` posts as Loss.
7. **Given** two different Companies, **when** either attempts to load, Transfer, or Dispose an Asset
   belonging to the other Company by id, **then** the request is rejected by `EnsureBelongsToCompany`
   (IDOR regression test, mirroring every prior Finance aggregate's own `CompanyGuardTests`).
8. **Given** an `AssetCategory` whose `AssetAccountId` references an Account that is later closed/deactivated,
   **when** `SubmitForCapitalization`'s approval reaches Approved, **then** posting fails cleanly with a
   documented error and the Asset remains `Acquired` (never silently posts against an invalid Account).
9. **Given** a full solution test run, **then** zero references to `LedgerBalance`/`CreateJournalEntryCommand`/
   `PostJournalEntryCommand` exist anywhere under the new `FixedAssets/` folders (confirmed by direct grep in
   the sprint's own security review, the same check every prior Phase 7 sprint's write-up records).

## Edge Cases

- `AddAdditionalCost` called after `Capitalized`/`InService` is reached: permitted (Business Rule 3 allows
  `InService`), increases `AdditionalCost` and is visible on Asset History, but **does not** retroactively
  repost the already-Posted Capitalization Voucher — `CapitalizedCost` as posted and `CapitalizedCost` as
  currently computed can diverge after this point; the Asset detail view must display both the
  *as-capitalized* amount (frozen, equal to what the Voucher posted) and the *current computed* amount
  (`AcquisitionCost + AdditionalCost` including any post-capitalization additions) distinctly, never
  conflate them — documented as a known limitation for a future "Capitalize Additional Cost" follow-up
  posting action, deliberately not built this sprint (CLAUDE.md scopes "Additional Cost" as a supported
  capability, not as a second posting pipeline).
- Two concurrent `SubmitForCapitalization` calls on the same Asset: the second is rejected by the aggregate's
  own Status guard (`Status != Acquired` once the first has moved it to pending) plus optimistic concurrency
  (`RowVersion`) at the repository layer — the same double-submit protection Voucher/AP/AR already rely on.
- `DisposalKind.Sale` with `DisposalProceeds = 0`: valid (a worthless-but-sold asset) — distinct from
  `DisposalKind.Retirement` only by which terminal `Status`/reason field the caller intends; both post
  identically when proceeds are zero, confirmed by a dedicated test case comparing the two paths.
- Deactivating an `AssetCategory` does not affect any `FixedAsset` already referencing it — `Create` for a
  *new* Asset against an Inactive Category is rejected (`FIXED_ASSET_CATEGORY_INACTIVE`), mirroring how
  `CashAccount`/`BankAccount` Status does not retroactively invalidate existing rows.
- A `FixedAsset` with no `SupplierInvoiceId` (asset built in-house, or entered as historical opening data):
  Capitalization requires a caller-supplied `OffsetAccountId` in this case (no Invoice to derive a Payable
  Account from) — validated `Active`/`IsPostingAllowed` the same way any other posting Account is.
- Transfer/Revalue/AddAdditionalCost attempted on a `Draft`/`Acquired`/`Disposed`/`Retired` Asset: rejected
  by the Status guard with a distinct error code per command, never a generic "invalid state" message —
  matches this platform's own "meaningful, contextual exception" Error Handling rule.

## Out of Scope (this sprint)

Depreciation calculation/schedule/posting, Financial Closing integration, Exchange Difference, Tax Posting,
Financial Dashboard, Financial Reports, Revaluation accounting postings (Equity/Reserve movement), Line-level
Purchase Order/Goods Receipt three-way matching, HR/Employee-backed Custodian. Each is either a separate,
already-listed future Phase 7 sprint, or an explicitly-flagged extension point left on the domain model
(`AccumulatedDepreciationAccountId`, `DepreciationExpenseAccountId`, `DefaultUsefulLifeMonths`) for that
future sprint to consume without a breaking schema change.

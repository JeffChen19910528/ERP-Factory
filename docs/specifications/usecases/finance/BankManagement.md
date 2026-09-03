# Bank Management

## Business Goal

Give Treasury/Finance staff a way to track bank account balances and their movements (Deposit/Withdrawal/
Transfer/Fee/Interest), import a bank statement, match it against Bank Transactions, reconcile outstanding
items, and close a period once reconciled - **while never inventing a second posting mechanism**. This is
Phase 7's eighth sprint: **Bank Management owns Bank Accounts, Bank Transactions, Bank Statements, and Bank
Reconciliations only. Bank Management never updates General Ledger directly - Journal Posting remains
entirely inside Finance**, via Voucher's own already-complete Create/Post pipeline, exactly the same pattern
Cash Management, Accounts Payable, and Accounts Receivable already established.

Bank Management is the structural sibling of Cash Management (`CashAccountType.Bank` already exists as a
Cash Account flavor), but is **not** a rebuild of it under a new name. Two things Cash never needed force a
distinct domain model:

1. **A statement-driven reconciliation workflow** - a Bank Statement is an external, immutable document
   (imported, not authored) whose Lines must be *matched* against Bank Transactions (auto by
   amount+date+reference, manual otherwise), not merely toggled cleared/uncleared against a caller-typed
   balance the way `CashReconciliation` works.
2. **Import idempotency** - importing the same statement/file twice (a user re-uploading, a scheduled fetch
   retrying) must never create duplicate Bank Transactions or duplicate Statement Lines.

## Actors

- **Treasury Clerk / Bank Officer** - creates a Bank Deposit/Withdrawal/Fee/Interest (Draft), Submits it for
  approval; creates a Bank Transfer between two of the Company's own Bank Accounts, or a Bank<->Cash Account
  transfer (posts immediately, no approval - Business Rule 5, mirrors Cash's own Transfer rule).
- **Finance Manager / Approver** - approves or rejects a Bank Transaction's own Workflow instance via the
  Workflow module's own generic approve/reject endpoints, identical to Cash Transaction's own precedent.
- **AP/AR modules** - `RecordSupplierInvoicePaymentCommand`/`RecordCustomerInvoiceCollectionCommand` already
  accept a `CashAccountId`; when that `CashAccountId` resolves to a Cash Account whose own
  `CashAccountType == Bank`, the existing Cash auto-posting path is unchanged (Business Rule 12) - Bank
  Management does **not** duplicate AP/AR posting, it is reached only indirectly through Cash.
- **Bank Statement Importer** (a human uploading a file, or a future scheduled job) - imports a Bank
  Statement (CSV, this sprint), which creates immutable `BankStatementLine`s; unmatched Lines surface as
  Outstanding Transactions for Reconciliation.
- **Finance's own `BankTransactionWorkflowOutcomeHandler`** - the only place a manually-Submitted Bank
  Transaction is Posted or Rejected - mirrors `CashTransactionWorkflowOutcomeHandler` exactly.

## Preconditions

- Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash Management
  (Phase 7's first seven sprints) are complete and unchanged by this sprint.
- Voucher's own `CreateVoucherCommand`/`VoucherPostingService` (posts a Voucher immediately from Draft) are
  reused unchanged - this sprint never calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` itself.
- Cash Management's `CashPostingService` pattern (2-line Voucher poster) is the direct template for this
  sprint's own `BankPostingService` - **not shared code**, a sibling service, since Bank's own aggregate
  shapes differ (see Business Rule 1-2 vs Cash's own).

## Business Rules

1. **`BankAccount`** (Company-owned, flat) - `AccountCode` (unique per Company)/`AccountName`/`BankName`/
   `BranchName` (nullable)/`AccountNumber`/`Iban` (nullable)/`SwiftCode` (nullable)/`LinkedGlAccountId` (a
   Chart of Accounts `Account.Id`, immutable, validated `IsPostingAllowed`/`Active`/same-Company via the same
   validation shape `VoucherLineAccountValidation`/`CashAccount`'s own precedent)/`CurrencyId` (nullable)/
   `OpeningBalance`/`OpeningBalanceDate`/`Status` (`Active`⇄`Inactive`→`Closed`, mirrors `CashAccount`'s own
   lifecycle). `EnsurePostingAllowed()` rejects any new Bank Transaction against a non-`Active` account.
   `AccountNumber` is stored masked-on-read in every DTO (`****1234`, last 4 digits only) - the one new
   sensitive-data-masking requirement Cash's own `Custodian` string never needed (CLAUDE.md Security
   Checklist: "Does this require masking?").
2. **`BankTransaction`** (Company-owned, flat) - `TransactionNumber` (unique per Company, caller-supplied)/
   `BankAccountId`/`TransactionType` (`Deposit`/`Withdrawal`/`TransferOut`/`TransferIn`/`Fee`/`Interest`,
   immutable - two more Types than Cash's own `CashTransactionType`, since bank statements routinely carry
   bank-initiated Fee/Interest lines Cash never needed to model separately from `Adjustment`)/`Amount`
   (always positive)/`TransactionDate`/`FiscalPeriodId` (must be `Open` at Create, reuses
   `FiscalPeriodResolution.RequireOpenAsync`)/`Description`/`CounterpartAccountId` (a Chart of Accounts
   `Account.Id` - the other side of the eventual Voucher Line; for `Fee`/`Interest` this is a Bank Charges
   Expense Account / Interest Income Account respectively, caller-supplied, validated the same way)/
   `CounterpartBankAccountId`/`TransferGroupId` (both populated only for `TransferOut`/`TransferIn` between
   two Bank Accounts)/`SourceReferenceType`/`SourceReferenceId`/`Status`
   (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed` - identical shape to
   `CashTransactionStatus`)/`WorkflowInstanceId`/`VoucherId` (the only balance-affecting reference ever
   stored)/`RejectionReason`/`BankStatementLineId` (nullable, set only once matched to an imported Statement
   Line)/`IsIncrease` (bool, implied `true` for `Deposit`/`TransferIn`/`Interest`, `false` for
   `Withdrawal`/`TransferOut`/`Fee` - unlike Cash's own `Adjustment`, every Bank Transaction Type has an
   inherent direction, so `IsIncrease` is never caller-supplied here). `SignedAmount => IsIncrease ? Amount :
   -Amount`.
3. **A Bank<->Cash transfer is a Cash Transfer, not a Bank Transfer** - `CashAccountType.Bank` already exists
   (a Bank-flavored Cash Account predates this sprint); this sprint's own `BankAccount` aggregate is a
   *distinct* record (richer: `Iban`/`SwiftCode`/`BranchName`/masked `AccountNumber`) from any pre-existing
   `CashAccount` row of `CashAccountType.Bank`. Money movement between a `BankAccount` (this sprint) and a
   `CashAccount` (Petty Cash, say) is **out of scope this sprint** - both aggregates only ever transfer within
   their own kind (`CashAccount`<->`CashAccount` via `CreateCashTransferCommand`, unchanged;
   `BankAccount`<->`BankAccount` via this sprint's own `CreateBankTransferCommand`). Documented as a deferred
   Integration Point, not silently dropped (see Integration Points below).
4. **Manual Deposit/Withdrawal/Fee/Interest go through Bank's own Submit/Workflow approval** - `Submit`
   (`Draft`→`PendingApproval`) starts a Workflow instance (`documentType = "BankTransactionApproval"`,
   `targetModule = "Finance.BankTransaction"`) via the same Finance-local `IWorkflowService` Cash already
   uses. `BankTransactionWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` is the only
   place `Post()`/`Reject()` are called from this path - on final Approval it resolves the Bank Account's own
   `LinkedGlAccountId`, builds a 2-line Voucher (Debit/Credit ordered by `IsIncrease`) through
   `BankPostingService.PostTwoLineVoucherAsync` (which itself calls the pre-existing
   `CreateVoucherCommand`/`VoucherPostingService.PostAsync` - `VoucherType.Journal`), then Posts the Bank
   Transaction with the returned `VoucherId`.
5. **A Bank Transfer posts immediately through exactly one shared Voucher, skipping Submit/Workflow
   entirely** - `CreateBankTransferCommand` creates a linked `TransferOut`/`TransferIn` pair (one
   `TransferGroupId`), then calls `BankPostingService.PostTwoLineVoucherAsync` once (`VoucherType.Contra`,
   Debit Destination's own `LinkedGlAccountId` / Credit Source's own `LinkedGlAccountId`) and Posts **both**
   Bank Transactions with the **same** `VoucherId`. Identical rationale to Cash Transfer (Business Rule 5 of
   `CashManagement.md`): a two-sided document between this Company's own accounts has no single natural
   Workflow approver.
6. **`Reverse`** (only from `Posted`) - `BankTransaction.CreateReversal` builds a new Bank Transaction
   (`Draft`, `IsIncrease` flipped, `TransactionNumber = "REV-" + original`,
   `SourceReferenceType = "Finance.BankTransaction"`), mirroring `CashTransaction.CreateReversal` exactly.
   `ReverseBankTransactionCommandHandler` reverses the original's own Voucher via the pre-existing
   `ReverseVoucherCommand`, Posts the reversal directly with the returned reversal `VoucherId`, then
   `MarkReversed`s the original. A Transfer's linked pair is reversed together in one call (same mechanism as
   Cash's own Business Rule 6).
7. **`BankStatement`** (Company-owned, owns `BankStatementLine[]` - header/owned-lines) - `BankAccountId`/
   `StatementDate`/`PeriodStartDate`/`PeriodEndDate`/`OpeningBalance`/`ClosingBalance`
   (statement-declared, caller-supplied at import)/`ImportSourceHash` (unique per `BankAccountId` - see
   Business Rule 8)/`ImportedFileName`/`Status` (`Imported`, terminal - a Statement is never edited, only
   superseded by a fresh import). `BankStatementLine` (owned) - `LineDate`/`Description`/`Amount`
   (signed - positive is money in, negative is money out, exactly as printed on a real statement, unlike
   `BankTransaction.Amount` which is always positive)/`ExternalReference` (bank-assigned reference/check
   number, nullable)/`LineHash` (dedupe key, see Business Rule 8)/`MatchedBankTransactionId` (nullable, set
   only once matched)/`MatchStatus` (`Unmatched`→`Matched`/`Adjusted`).
8. **Bank Statement Import is idempotent by construction, not by soft "duplicate warning"** -
   `ImportBankStatementCommand` computes `ImportSourceHash = SHA256(BankAccountId, PeriodStartDate,
   PeriodEndDate, raw file bytes)` before persisting; a unique index on `(CompanyId, BankAccountId,
   ImportSourceHash)` makes re-uploading byte-identical content a no-op re-fetch of the existing
   `BankStatement` (`BANK_STATEMENT_ALREADY_IMPORTED` is caught and mapped to "return existing", not
   surfaced as a hard error - a retried scheduled fetch must succeed silently). **Within** one import, each
   Line's own `LineHash = SHA256(BankAccountId, LineDate, Amount, ExternalReference, Description)` is
   deduplicated against every `LineHash` already recorded for that `BankAccountId` (across *all* prior
   Statements, not just this one) - a bank that re-prints an overlapping date range across two statements
   (common near a statement boundary) must not double-import the same real-world Line. A duplicate Line
   within the same file is silently skipped (counted and reported in the import result DTO, never a hard
   failure of the whole import).
9. **Reconciliation Matching** - `BankReconciliation` (Company-owned, owns `BankReconciliationLine[]`) -
   `BankAccountId`/`StatementId` (the `BankStatement` being reconciled against)/`OpeningBalance` (the latest
   Completed Reconciliation's own `ClosingBalance` for this Bank Account, or the Bank Account's own
   `OpeningBalance` if none exists yet)/`StatementBalance` (copied from `BankStatement.ClosingBalance`)/
   `Status` (`Draft`→`Completed`, terminal). `Create` runs **auto-matching** across the Statement's own
   unmatched Lines against this Bank Account's Posted, not-yet-reconciled Bank Transactions: a Line
   auto-matches a Transaction when `Amount` (Line's signed amount vs Transaction's own `SignedAmount`) and
   `LineDate` (± a configurable day tolerance, default 3) agree, and either `ExternalReference` equals the
   Transaction's own `TransactionNumber` or (absent a reference) it is the *unique* remaining amount+date
   candidate - an ambiguous multi-candidate match is left `Unmatched` rather than guessed. Every match/no-match
   outcome becomes one `BankReconciliationLine` (`BankStatementLineId`/`BankTransactionId`(nullable)/
   `MatchType`(`Auto`/`Manual`/`Adjustment`)/`Cleared`). **Manual Match** (`MatchLineCommand`, Draft only) lets
   a Treasury Clerk pair a still-`Unmatched` Statement Line to a specific Posted Bank Transaction by hand.
   **Outstanding Transactions** - Bank Transactions Posted but with no matching Statement Line at all
   (checks issued but not yet cleared, deposits in transit) remain visible, unreconciled, and carried forward
   to the *next* Reconciliation's own Create - they are not a failure of this Reconciliation, they are
   expected timing differences.
10. **Reconciliation Adjustment** - a Statement Line with no plausible matching Bank Transaction at all (a
    bank-initiated Fee/Interest never separately recorded, or a bank error) is resolved via
    `CreateReconciliationAdjustmentCommand` (Draft Reconciliation only): it creates a **Posted** Bank
    Transaction (`TransactionType = Fee` or `Interest` inferred from the Line's own sign,
    `SourceReferenceType = "Finance.BankReconciliation"`) through the same `BankPostingService` used
    everywhere else (posts a real Voucher - Business Rule "auditable", never a balance edit with no
    accounting trail), links it to the Statement Line (`MatchType = Adjustment`), and marks the Line
    `Adjusted`. This is the one path in this sprint where a Reconciliation *creates* a Bank Transaction rather
    than only matching existing ones - and it still only ever reaches General Ledger through the identical
    Voucher pipeline, preserving Business Rule 12's own "never posts directly" guarantee.
11. **`Complete`** (`BankReconciliation`) asserts `ClearedBalance == StatementBalance` within a `0.01`
    tolerance (`BANK_RECONCILIATION_NOT_BALANCED` - the same tolerance Cash Reconciliation/AP/AR's own
    matching services already use; `ClearedBalance` sums every `Cleared` Line's own matched Transaction
    `SignedAmount`, `OpeningBalance` included), then transitions `Completed`; the Application layer then
    calls `BankTransaction.MarkReconciled` for every matched Line's own `BankTransactionId` - the one
    cross-aggregate side effect this feature performs, applied only after `Complete` itself succeeds (mirrors
    `CashReconciliation.Complete`'s own precedent exactly).
12. **Bank Management never updates General Ledger directly** - verified via direct grep: zero reference to
    `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `Bank/`
    folders. Every balance-affecting posting flows through `BankPostingService` → the pre-existing
    `CreateVoucherCommand`/`VoucherPostingService` → General Ledger's own unchanged `JournalEntry`/
    `LedgerBalance` chain. Bank Management also never modifies `CashAccount`/`CashTransaction` - AP/AR's own
    Cash auto-posting path (`CashTransactionAutoPostingService`) is entirely unchanged by this sprint; a
    Supplier/Customer payment against a Bank-type Cash Account continues to create a Cash Payment/Receipt as
    it already does today, not a Bank Transaction.
13. **`BankPeriodClosing`** ("Bank Closing") - a readiness-gate-only record, one per
    `(BankAccountId, FiscalPeriodId)` pair, mirrors `CashPeriodClosing`'s own pattern exactly - never rolls a
    balance forward itself. `CloseBankPeriodCommand` requires: no existing closing for that pair
    (`BANK_PERIOD_ALREADY_CLOSED`); a Completed Bank Reconciliation whose own Statement `PeriodEndDate`
    already covers the Fiscal Period's own `EndDate` (`BANK_PERIOD_CLOSING_RECONCILIATION_REQUIRED`); and no
    remaining `Draft`/`PendingApproval` Bank Transaction for that Bank Account
    (`BANK_PERIOD_CLOSING_OPEN_TRANSACTIONS_EXIST`). Its mere existence is the lock, not yet a hard gate
    against new Bank Transaction Create - the same deliberately-deferred scope boundary
    `CashPeriodClosing`/Fiscal Year Closing Preparation already drew.
14. **Company isolation** applied identically to every prior Finance feature - `BankCompanyGuard`
    (`EnsureBelongsToCompany`) on every load-by-id path for `BankAccount`/`BankTransaction`/`BankStatement`/
    `BankReconciliation`/`BankPeriodClosing`.

## Constraints

- `AccountCode`/`AccountNumber`/`Iban`/`LinkedGlAccountId` and `TransactionNumber`/`BankAccountId`/
  `CounterpartAccountId`/`TransactionType`/`Amount`/`FiscalPeriodId` are immutable after Create - correcting
  either is Reverse-and-recreate, never edit-in-place (identical to Cash's own Constraint).
- Zero change to `Voucher`/`CreateVoucherCommand`/`VoucherPostingService`/`ReverseVoucherCommand` and zero
  change to any existing `Cash/` file - this sprint only ever *calls* Voucher's own pipeline and never touches
  Cash Management's own aggregates, repositories, or commands.
- Zero new compile-time dependency on Workflow's own Domain/Application/Api projects - HTTP + the shared
  `ApprovalOutcomeAnnounced` notification only, identical to every prior Finance sprint.
- `BankStatement`/`BankStatementLine` are append-only once persisted (`Status = Imported` is terminal) - a
  mis-imported statement is corrected by importing a corrected file (a new, distinct `ImportSourceHash`), not
  by editing an existing one, preserving the statement as an immutable external-source-of-truth record for
  audit.
- CSV is the only import format this sprint (`text/csv`, a fixed documented column layout: Date, Description,
  Amount, Reference). OFX/MT940/bank-API-direct-fetch are explicitly out of scope, documented as a deferred
  Integration Point.
- `AccountNumber` must never appear un-masked in any list/search DTO; only the single-entity detail read
  (behind `Finance.BankAccount.Read`, same permission as everything else - no new masking-specific permission
  tier this sprint) is allowed to display more than the last 4 digits, and even there only to a user who
  already holds `Finance.BankAccount.Read`.

## Dependencies

- Voucher's own `CreateVoucherCommand`/`VoucherPostingService`/`ReverseVoucherCommand` (reused unchanged,
  same module, direct DI).
- Chart of Accounts' `IAccountRepository` (validates `LinkedGlAccountId`/`CounterpartAccountId`).
- Workflow module, via the pre-existing Finance-local `IWorkflowService`/`HttpWorkflowService` and the shared
  `ApprovalOutcomeAnnounced` notification.
- Fiscal Period resolution (`FiscalPeriodResolution.RequireOpenAsync`), reused unchanged from Cash/Voucher.
- Attachment (frontend-only `AttachmentPanel.vue` with `entity-type="Finance.BankStatement"`/
  `"Finance.BankTransaction"`, zero backend dependency, identical to Voucher's own precedent) - lets a
  Treasury Clerk attach the original bank-issued PDF statement alongside the CSV-imported data.
- Audit (`IAuditableCommand` on every Bank command).
- Permission module - `Finance.BankAccount.*`(6)/`Finance.BankTransaction.*`(6)/`Finance.BankStatement.*`(2)/
  `Finance.BankReconciliation.*`(5)/`Finance.BankClosing.Create`(1) permissions; Workflow's own pre-existing
  `Workflow.Approve`/`Workflow.Reject` gate manual Bank Transaction approval, exactly as Cash's own precedent.
- Cash Management: **read-only awareness, no compile-time dependency** - Bank Management does not reference
  `ERP.Modules.Finance.Domain/Cash` types; the two remain sibling aggregates under the same Finance module,
  distinguished at the API/UI level (Cash Accounts vs Bank Accounts are separate lists), matching this
  sprint's brief that Bank must not "blindly copy Cash aggregates."

## Workflow

```
BankAccount:      Create --> Active --Deactivate/Activate--> Active/Inactive --Close--> Closed (terminal)

BankTransaction (manual Deposit/Withdrawal/Fee/Interest):
  Create --> Draft --Submit--> PendingApproval --Approved(final)--> Posted (creates+posts a Voucher)
                              --Rejected--> Rejected
  Posted --Reverse--> Reversed (new reversal Transaction: Draft --Post (no approval)--> Posted)

BankTransaction (Transfer): Create --> both sides Posted immediately (one shared Voucher, no approval)

BankStatement: Import --> Imported (terminal; owns immutable BankStatementLine[])

BankReconciliation: Create (auto-match against a BankStatement) --> Draft (Matched/Unmatched Lines)
                     --MatchLine (manual, repeatable)--> Draft
                     --CreateAdjustment (posts a new Bank Transaction)--> Draft
                     --Complete--> Completed

BankPeriodClosing: Create (readiness gate: Completed Reconciliation covering Period End + no open Transactions)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `Finance.BankAccount.Create` / `.Read` / `.Update` / `.Activate` / `.Deactivate` / `.Close` | Bank Account lifecycle |
| `Finance.BankTransaction.Create` / `.Read` / `.Submit` / `.Reverse` | Bank Transaction lifecycle |
| `Finance.BankStatement.Import` / `.Read` | Bank Statement import and read |
| `Finance.BankReconciliation.Create` / `.Read` / `.Match` / `.Adjust` / `.Complete` | Bank Reconciliation lifecycle |
| `Finance.BankClosing.Create` | Close a Bank Account's own Fiscal Period |

Approve/Reject a manually-Submitted Bank Transaction are gated by Workflow's own pre-existing
`Workflow.Approve`/`Workflow.Reject` policies (no Finance-specific approve/reject permission, matching Cash's
own precedent).

## Required Data

`BankAccount`: `Id`,`TenantId`,`CompanyId`,`AccountCode`,`AccountName`,`BankName`,`BranchName`(nullable),
`AccountNumber`,`Iban`(nullable),`SwiftCode`(nullable),`LinkedGlAccountId`,`CurrencyId`(nullable),
`OpeningBalance`,`OpeningBalanceDate`,`Status`, audit columns.
`BankTransaction`: `Id`,`TenantId`,`CompanyId`,`TransactionNumber`,`BankAccountId`,`TransactionType`,
`Amount`,`TransactionDate`,`FiscalPeriodId`,`Description`,`CounterpartAccountId`,
`CounterpartBankAccountId`(nullable),`TransferGroupId`(nullable),`SourceReferenceType`(nullable),
`SourceReferenceId`(nullable),`Status`,`WorkflowInstanceId`(nullable),`VoucherId`(nullable),
`RejectionReason`(nullable),`BankStatementLineId`(nullable),`IsIncrease`, audit columns.
`BankStatement`: `Id`,`TenantId`,`CompanyId`,`BankAccountId`,`StatementDate`,`PeriodStartDate`,
`PeriodEndDate`,`OpeningBalance`,`ClosingBalance`,`ImportSourceHash`,`ImportedFileName`,`Status`, audit
columns. `BankStatementLine` (owned): `Id`,`LineDate`,`Description`,`Amount`,`ExternalReference`(nullable),
`LineHash`,`MatchedBankTransactionId`(nullable),`MatchStatus`.
`BankReconciliation`: `Id`,`TenantId`,`CompanyId`,`BankAccountId`,`StatementId`,`OpeningBalance`,
`StatementBalance`,`Status`, audit columns. `BankReconciliationLine` (owned): `Id`,`BankStatementLineId`,
`BankTransactionId`(nullable),`MatchType`,`Cleared`.
`BankPeriodClosing`: `Id`,`TenantId`,`CompanyId`,`BankAccountId`,`FiscalPeriodId`,`ClosingBalance`, audit
columns.

## API Candidates

- `POST/GET /api/v1/finance/bank-accounts`, `GET .../{id}`, `GET .../{id}/balance`, `PUT .../{id}`,
  `POST .../{id}/activate|deactivate|close`
- `POST /api/v1/finance/bank-transactions/deposits|withdrawals|transfers|fees|interest`,
  `GET .../bank-transactions`, `GET .../{id}`, `GET .../register`, `POST .../{id}/submit`,
  `POST .../{id}/reverse`
- `POST /api/v1/finance/bank-statements/import` (multipart CSV), `GET .../bank-statements`, `GET .../{id}`
- `POST/GET /api/v1/finance/bank-reconciliations`, `GET .../{id}`,
  `POST .../{id}/lines/{bankStatementLineId}/match`, `POST .../{id}/lines/{bankStatementLineId}/adjust`,
  `POST .../{id}/complete`
- `POST /api/v1/finance/bank-closings`
- Approve/Reject: `PATCH /api/v1/core/workflow/{workflowInstanceId}/approve|reject` (unchanged, Cash/Voucher's
  own precedent).

## Database Candidates

`finance.BankAccount`/`finance.BankTransaction`/`finance.BankStatement`/`finance.BankStatementLine`/
`finance.BankReconciliation`/`finance.BankReconciliationLine`/`finance.BankPeriodClosing` - same-module FKs
only (`BankAccount.LinkedGlAccountId`→`Account`, `BankTransaction.BankAccountId`→`BankAccount`,
`BankTransaction.FiscalPeriodId`→`FiscalPeriod`, `BankStatement.BankAccountId`→`BankAccount`,
`BankReconciliation.StatementId`→`BankStatement`; `BankTransaction.VoucherId`/`BankStatementLine`'s own
`MatchedBankTransactionId`/`BankReconciliationLine`'s own `BankTransactionId` stored as plain `Guid`/`Guid?`,
not DB-level FKs, mirroring `CashTransaction.VoucherId`'s own precedent). Unique indexes:
`(CompanyId, AccountCode)`, `(CompanyId, TransactionNumber)`, `(CompanyId, BankAccountId, ImportSourceHash)`,
`(CompanyId, BankAccountId, LineHash)`, `(CompanyId, BankAccountId, FiscalPeriodId)`.

## Acceptance Criteria

- Given a Bank Account with `Status != Active`, when a new Bank Transaction targets it, then
  `BANK_ACCOUNT_NOT_ACTIVE` is thrown.
- Given a Draft Bank Deposit, when Submitted, then `Status == PendingApproval` and `WorkflowInstanceId` is
  set.
- Given a PendingApproval Bank Transaction, when `ApprovalOutcomeAnnounced(IsApproved: true, IsFinal: true)`
  is published, then `Status == Posted`, `VoucherId` is set, and a real Posted `Voucher`/`JournalEntry`/
  `LedgerBalance` exist with the correct Debit/Credit direction for the Transaction's own `IsIncrease`.
- Given a Bank Transfer between two Bank Accounts, when Created, then both the `TransferOut` and `TransferIn`
  Transactions are `Posted` immediately and reference the *same* `VoucherId`.
- Given a CSV file already imported once for a Bank Account, when the identical file is imported again, then
  no new `BankStatement`/`BankStatementLine` rows are created and the existing `BankStatement` is returned.
- Given a Statement Line whose amount/date/reference match exactly one Posted, unreconciled Bank Transaction,
  when a Bank Reconciliation is Created, then that Line is auto-matched (`MatchType = Auto`, `Cleared = true`).
- Given an unmatched Statement Line representing a bank fee, when a Reconciliation Adjustment is created for
  it, then a new Posted Bank Transaction (`TransactionType = Fee`) exists with a real Voucher/JournalEntry,
  and the Line becomes `Adjusted`.
- Given a Bank Reconciliation whose cleared Lines sum to a different balance than the Statement Balance, when
  Completed, then `BANK_RECONCILIATION_NOT_BALANCED` is thrown.
- Given a Completed Bank Reconciliation covering a Fiscal Period's own End Date and no open Bank Transactions,
  when the period is Closed, then a `BankPeriodClosing` record is created.
- Given a `GET /bank-accounts` list response, when read by any authorized caller, then `AccountNumber` appears
  masked (`****`-prefixed, last 4 digits only).

## Edge Cases

- `ApprovalOutcomeAnnounced` for a `WorkflowInstanceId` matching no known Bank Transaction: silent no-op,
  mirrors `CashTransactionWorkflowOutcomeHandler` exactly.
- Reversing one side of a Transfer whose pair is not itself `Posted`: the pair is simply skipped, only the
  requested side is reversed (mirrors Cash's own edge case).
- A Bank Reconciliation with zero candidate Statement Lines and zero outstanding Bank Transactions:
  `ClearedBalance == OpeningBalance`; `Complete` succeeds only if that already equals the Statement Balance.
- Two Statement Lines with identical amount/date/no reference, both plausible matches for one Bank
  Transaction: left `Unmatched` (ambiguous), requires Manual Match to resolve deterministically - never
  auto-guessed.
- A Statement Line dated before this Bank Account's own `OpeningBalanceDate` (a corrected/backdated bank
  entry): allowed to import and match normally; Reconciliation `OpeningBalance` calculation is unaffected
  since it derives from the prior Completed Reconciliation, not from `BankAccount.OpeningBalanceDate`
  directly, once at least one Reconciliation exists.
- Re-importing a statement whose file bytes changed slightly (bank re-exported with different line endings,
  say) but represents the same real period: **not** deduplicated at the `BankStatement` level (different
  `ImportSourceHash`), but individual Lines within it *are* deduplicated at the `LineHash` level against every
  prior Statement for that Bank Account - the net result still has zero duplicate Bank Transactions.

## Unit Test

- `BankAccountTests`: Create guards, Activate/Deactivate/Close transitions, `EnsurePostingAllowed`, masking.
- `BankTransactionTests`: Create guards, `IsIncrease`/`SignedAmount` resolution per Type, Submit/Post/Reject
  transitions, `CreateReversal`/`MarkReversed`, `MarkReconciled`.
- `BankStatementTests`: Create/Line-add guards, `ImportSourceHash`/`LineHash` computation determinism.
- `BankReconciliationTests`: Create (auto-match logic - exact match, ambiguous match, no match), `MatchLine`,
  `CreateAdjustmentLine`, `Complete`, balance-tolerance guard.
- `BankPeriodClosingTests`: Create guards.

## Integration Test

- `BankAccountRepositoryTests`/`BankTransactionRepositoryTests`: round-trip persistence, uniqueness,
  `GetUnreconciledPostedAsync`/`HasOpenTransactionsAsync`/`GetTransferPairAsync`.
- `BankStatementImportTests`: full CSV import round-trip; **re-import of an identical file is a no-op**
  (asserts row counts unchanged); a file with an internally duplicated line is imported with the duplicate
  skipped and reported.
- `BankReconciliationMatchingTests`: auto-match against a seeded set of Posted Bank Transactions and Statement
  Lines (exact match, ambiguous-skip, no-match/outstanding); Manual Match; Reconciliation Adjustment creates a
  real Posted Bank Transaction+Voucher.
- `BankPermissionTests`: reflection-based, every new permission across all controllers.
- `BankCompanyGuardTests`: cross-Company isolation for `BankAccount`/`BankTransaction`/`BankStatement`/
  `BankReconciliation`.
- `BankPipelineEndToEndTests`: full Create→Submit→(`ApprovalOutcomeAnnounced` Approved, final)→Posted Deposit
  pipeline asserting a real Voucher/JournalEntry/LedgerBalance; Reject path; a Transfer pipeline asserting one
  shared Voucher and a joint Reverse; a Fee/Interest pipeline; an Import→Reconcile→Complete pipeline.
- Concurrency: two simultaneous imports of the same file (`ImportSourceHash` unique-index race) resolve to
  exactly one persisted `BankStatement`, the loser's own insert caught and mapped to "return existing," never
  a 500.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Bank/` folder inside the existing `ERP.Modules.Finance.{Domain,Application,Infrastructure,Api}`
projects, sibling to `Cash/` and `Vouchers/`. No new Common/Ports - reuses Voucher's own `IWorkflowService`
and Chart of Accounts' own `IAccountRepository`. Zero compile-time reference from `Bank/` to `Cash/` in either
direction.

## Aggregate shapes

`BankAccount` (flat). `BankTransaction` (flat - no owned children; a Transfer's two sides are two separate
aggregate instances linked by `TransferGroupId`, not a parent/child pair - identical shape to
`CashTransaction`). `BankStatement` (header) owns `BankStatementLine[]` - **new shape Cash never had**, an
immutable imported document. `BankReconciliation` (header) owns `BankReconciliationLine[]` - similar in kind
to `CashReconciliation`/`CashReconciliationLine` but keyed off Statement Lines rather than a caller-typed
Statement Balance alone. `BankPeriodClosing` (flat).

## CQRS shape

Commands: `CreateBankAccount`, `UpdateBankAccount`, `ActivateBankAccount`, `DeactivateBankAccount`,
`CloseBankAccount`, `CreateBankDeposit`, `CreateBankWithdrawal`, `CreateBankTransfer`, `CreateBankFee`,
`CreateBankInterest`, `SubmitBankTransaction`, `ReverseBankTransaction`, `ImportBankStatement`,
`CreateBankReconciliation`, `MatchBankReconciliationLine`, `CreateBankReconciliationAdjustment`,
`CompleteBankReconciliation`, `CloseBankPeriod`. Queries: `GetBankAccountById`, `SearchBankAccounts`,
`GetBankBalance`, `GetBankTransactionById`, `SearchBankTransactions`, `GetBankRegister`,
`GetBankStatementById`, `SearchBankStatements`, `GetBankReconciliationById`. `BankPostingService` (2-line
Voucher poster, reused by manual approval, Transfer, and Reconciliation Adjustment) is an Application-layer
service, mirroring `CashPostingService`'s own shape as a sibling, not a shared base class - the two posting
services differ enough in caller context (Bank has no AP/AR auto-posting entry point this sprint) that a
shared abstraction is not introduced prematurely (CLAUDE.md: avoid premature abstraction).

## Module boundary confirmation

Finance's own module boundary is unchanged - Bank never references `ERP.Modules.Workflow/Attachment.*`
directly (HTTP + shared notification only), never references `ERP.Modules.Inventory/Purchase/Sales.*`, and
never references `ERP.Modules.Finance.*.Cash.*` types. Confirmed via direct grep at implementation time: zero
reference to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` and zero reference to any
`Cash*` type anywhere under the new `Bank/` folders (Business Rule 12).

## Integration Points (future sprints, not built now)

- **Bank<->Cash Account transfers** (moving money from a Bank Account into Petty Cash, say) - out of scope
  this sprint (Business Rule 3); today both remain same-kind-only transfers.
- **OFX/MT940/direct bank-API statement fetch** - CSV only this sprint; richer formats and scheduled
  auto-fetch are a documented deferred enhancement.
- **Enforcing** `BankPeriodClosing` against new Bank Transaction Create (today it is a readiness *record*
  only, not yet a hard gate - identical documented gap to `CashPeriodClosing`'s own Business Rule 9).
- **Multi-currency Bank Accounts** - `CurrencyId` exists on `BankAccount` but no FX revaluation posting is
  built this sprint (Exchange Difference remains its own separate, still-future Phase 7 roadmap line,
  identical to Cash's own deferred item).
- **Configurable auto-match tolerance** (day-window, amount tolerance) - hardcoded defaults this sprint
  (±3 days, exact amount), a per-Company configuration surface is a documented future enhancement.

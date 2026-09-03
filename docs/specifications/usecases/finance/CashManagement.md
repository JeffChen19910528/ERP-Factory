# Cash Management

## Business Goal

Give Treasury/Finance staff a way to track physical cash, bank, and Petty Cash balances and their movements
(Receipt/Payment/Transfer/Adjustment), reconcile them against bank/cash statements, and close a period once
reconciled - **while never inventing a second posting mechanism**. This is Phase 7's seventh sprint: **Cash
owns Cash Accounts and Cash Transactions only. Cash never updates General Ledger directly - Journal Posting
remains entirely inside Finance**, via Voucher's own already-complete Create/Post pipeline, exactly the same
pattern Accounts Payable and Accounts Receivable already established.

## Actors

- **Cashier / Treasury Clerk** - creates a Cash Receipt/Payment/Adjustment (Draft), Submits it for approval;
  creates a Cash Transfer between two of the Company's own Cash Accounts (posts immediately, no approval -
  Business Rule 4).
- **Finance Manager / Approver** - approves or rejects a Cash Transaction's own Workflow instance via the
  Workflow module's own generic approve/reject endpoints, identical to Voucher's own precedent.
- **AP/AR modules** - `RecordSupplierInvoicePaymentCommand`/`RecordCustomerInvoiceCollectionCommand` each
  create and Post a Cash Payment/Receipt automatically once a caller supplies a `CashAccountId` (Business
  Rule 5) - "AP Payment creates Cash Payment, AR Collection creates Cash Receipt" literally.
- **Finance's own `CashTransactionWorkflowOutcomeHandler`** - the only place a manually-Submitted Cash
  Transaction is Posted or Rejected - mirrors `VoucherWorkflowOutcomeHandler` exactly.

## Preconditions

- Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable (Phase 7's
  first six sprints) are complete and unchanged by this sprint.
- Phase 3.4 Security Hardening remains closed.
- Voucher's own `CreateVoucherCommand`/`VoucherPostingService` (posts a Voucher immediately from Draft) are
  reused unchanged - this sprint never calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` itself.

## Business Rules

1. **`CashAccount`** (Company-owned, flat) - `AccountCode` (unique per Company)/`AccountName`/
   `CashAccountType` (`Cash`/`Bank`/`PettyCash`, immutable)/`LinkedGlAccountId` (a Chart of Accounts
   `Account.Id`, immutable, validated `IsPostingAllowed`/`Active`/same-Company via the same validation shape
   `VoucherLineAccountValidation` already established)/`CurrencyId` (nullable)/`Custodian` (nullable plain
   string, meaningful only for `PettyCash` - never validated against a real Employee record since no HR
   module exists yet)/`OpeningBalance`/`Status` (`Active`⇄`Inactive`→`Closed`, mirrors `Account`'s own
   lifecycle). `EnsurePostingAllowed()` rejects any new Cash Transaction against a non-`Active` account.
2. **`CashTransaction`** (Company-owned, flat) - `TransactionNumber` (unique per Company, caller-supplied)/
   `CashAccountId`/`TransactionType` (`Receipt`/`Payment`/`TransferOut`/`TransferIn`/`Adjustment`, immutable)/
   `Amount` (always positive)/`TransactionDate`/`FiscalPeriodId` (must be `Open` at Create, reuses
   `FiscalPeriodResolution.RequireOpenAsync`)/`Description`/`CounterpartAccountId` (a Chart of Accounts
   `Account.Id` - the other side of the eventual Voucher Line)/`CounterpartCashAccountId`/`TransferGroupId`
   (both populated only for `TransferOut`/`TransferIn`)/`SourceReferenceType`/`SourceReferenceId`/`Status`
   (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed` - identical shape to `VoucherStatus`)/
   `WorkflowInstanceId`/`VoucherId` (the only balance-affecting reference ever stored)/`RejectionReason`/
   `CashReconciliationId` (set only once cleared by a Completed Reconciliation). `IsIncrease` (bool) states
   whether this Transaction increases or decreases its own Cash Account's balance - implied `true` for
   `Receipt`/`TransferIn`, `false` for `Payment`/`TransferOut`, caller-supplied for `Adjustment` (the one Type
   with no inherent direction). `SignedAmount => IsIncrease ? Amount : -Amount`.
3. **Manual Receipt/Payment/Adjustment go through Cash's own Submit/Workflow approval** - `Submit`
   (`Draft`→`PendingApproval`) starts a Workflow instance (`documentType = "CashTransactionApproval"`,
   `targetModule = "Finance.CashTransaction"`) via the same Finance-local `IWorkflowService` Voucher already
   uses. `CashTransactionWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` is the only
   place `Post()`/`Reject()` are called from this path - on final Approval it resolves the Cash Account's own
   `LinkedGlAccountId`, builds a 2-line Voucher (Debit/Credit ordered by `IsIncrease`) through
   `CashPostingService.PostTwoLineVoucherAsync` (which itself calls the pre-existing
   `CreateVoucherCommand`/`VoucherPostingService.PostAsync` - `VoucherType.Journal`), then Posts the Cash
   Transaction with the returned `VoucherId`.
4. **A Cash Transfer posts immediately through exactly one shared Voucher, skipping Submit/Workflow
   entirely** - `CreateCashTransferCommand` creates a linked `TransferOut`/`TransferIn` pair (one
   `TransferGroupId`), then calls `CashPostingService.PostTwoLineVoucherAsync` once (`VoucherType.Contra`,
   Debit Destination's own `LinkedGlAccountId` / Credit Source's own `LinkedGlAccountId`) and Posts **both**
   Cash Transactions with the **same** `VoucherId`. Rationale: a Transfer only ever moves money between this
   Company's own Cash Accounts, never externally, and a two-sided document has no single natural Workflow
   approver the way a one-sided Receipt/Payment does - routing each side through its own independent approval
   would risk two separate Vouchers for what must be one atomic movement.
5. **AP Payment creates Cash Payment; AR Collection creates Cash Receipt** -
   `RecordSupplierInvoicePaymentCommand`/`RecordCustomerInvoiceCollectionCommand` each gained a required
   `CashAccountId`/`PaymentDate`(`CollectionDate`) parameter; after recording `PaidAmount`/`ReceivedAmount` as
   before, each calls the new `CashTransactionAutoPostingService.PostAsync` - creates a Cash
   Payment/Receipt Draft (`CounterpartAccountId = SupplierInvoice.PayableAccountId` /
   `CustomerInvoice.ReceivableAccountId`, `FiscalPeriodId` reused from the Invoice itself,
   `SourceReferenceType = "Finance.SupplierInvoice"`/`"Finance.CustomerInvoice"`) and Posts it **immediately**
   via `CashPostingService`, skipping Submit/Workflow entirely - the Invoice's own approval already
   authorized this payment/collection (the identical reasoning AP/AR's own postings already apply to skip
   Voucher's own approval).
6. **`Reverse`** (only from `Posted`) - `CashTransaction.CreateReversal` builds a new Cash Transaction
   (`Draft`, `IsIncrease` flipped, `TransactionNumber = "REV-" + original`,
   `SourceReferenceType = "Finance.CashTransaction"`), mirroring `Voucher.CreateReversal` exactly.
   `ReverseCashTransactionCommandHandler` reverses the original's own Voucher via the pre-existing
   `ReverseVoucherCommand` (General Ledger's own reversal mechanism, unchanged), Posts the reversal directly
   with the returned reversal `VoucherId`, then `MarkReversed`s the original. **A Transfer's linked pair is
   reversed together in one call** - if the Transaction being reversed has a `TransferGroupId`, its pair
   (found via `GetTransferPairAsync`) is reversed with the *same* reversal `VoucherId` (both sides shared one
   Voucher at Post time, so `ReverseVoucherCommand` is invoked only once).
7. **`CashReconciliation`** (Company-owned, owns `CashReconciliationLine[]` - header/owned-lines, mirrors
   `Voucher`/`VoucherLine`'s own shape) - `CashAccountId`/`StatementDate`/`OpeningBalance` (the latest
   Completed Reconciliation's own `ClearedBalance` for this Cash Account, or the Cash Account's own
   `OpeningBalance` if none exists yet)/`StatementBalance` (caller-supplied)/`Status`
   (`Draft`→`Completed`, terminal). `Create` builds one uncleared `CashReconciliationLine`
   (`CashTransactionId`/`SignedAmount`) per Posted, not-yet-reconciled Cash Transaction as of the Statement
   Date. `ToggleLine` flips a Line's own `Cleared` flag (Draft only). `Complete` asserts
   `ClearedBalance == StatementBalance` within a `0.01` tolerance (`CASH_RECONCILIATION_NOT_BALANCED` - the
   same tolerance Accounts Payable/Receivable's own matching services already use), then transitions
   `Completed`; the Application layer then calls `CashTransaction.MarkReconciled` for every cleared Line's own
   `CashTransactionId` - the one cross-aggregate side effect this feature performs, applied only after
   `Complete` itself succeeds.
8. **Cash never updates General Ledger directly** - verified via direct grep: zero reference to
   `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `Cash/`
   folders. Every balance-affecting posting flows through `CashPostingService` → the pre-existing
   `CreateVoucherCommand`/`VoucherPostingService` → General Ledger's own unchanged `JournalEntry`/
   `LedgerBalance` chain.
9. **`CashPeriodClosing`** ("Cash Closing") - a readiness-gate-only record, one per
   `(CashAccountId, FiscalPeriodId)` pair, mirrors `PrepareFiscalYearClosingCommand`'s own pattern exactly -
   never rolls a balance forward itself. `CloseCashPeriodCommand` requires: no existing closing for that
   pair (`CASH_PERIOD_ALREADY_CLOSED`); a Completed Cash Reconciliation whose own `StatementDate` already
   covers the Fiscal Period's own `EndDate` (`CASH_PERIOD_CLOSING_RECONCILIATION_REQUIRED`); and no remaining
   `Draft`/`PendingApproval` Cash Transaction for that Cash Account
   (`CASH_PERIOD_CLOSING_OPEN_TRANSACTIONS_EXIST`). Its mere existence is the lock - a future sprint enforcing
   it against new Cash Transaction Create is a documented, deliberately deferred enhancement (this sprint
   only records readiness, the same scope boundary Fiscal Year Closing Preparation already drew).
10. **Company isolation** applied identically to every prior Finance feature - `CashCompanyGuard`
    (`EnsureBelongsToCompany`) on every load-by-id path for `CashAccount`/`CashTransaction`/
    `CashReconciliation`/`CashPeriodClosing`.

## Constraints

- `AccountCode`/`CashAccountType`/`LinkedGlAccountId` and `TransactionNumber`/`CashAccountId`/
  `CounterpartAccountId`/`TransactionType`/`Amount`/`FiscalPeriodId` are immutable after Create - correcting
  either is Reverse-and-recreate, never edit-in-place.
- Zero change to `Voucher`/`CreateVoucherCommand`/`VoucherPostingService`/`ReverseVoucherCommand` - this
  sprint only ever *calls* them.
- Zero new compile-time dependency on Workflow's own Domain/Application/Api projects - HTTP + the shared
  `ApprovalOutcomeAnnounced` notification only, identical to every prior Finance sprint.
- `Custodian` is a plain descriptive string, never a foreign key to an Employee record - no HR module exists
  yet (documented gap, not invented here).

## Dependencies

- Voucher's own `CreateVoucherCommand`/`VoucherPostingService`/`ReverseVoucherCommand` (reused unchanged,
  same module, direct DI).
- Chart of Accounts' `IAccountRepository` (validates `LinkedGlAccountId`/`CounterpartAccountId`).
- Workflow module, via the pre-existing Finance-local `IWorkflowService`/`HttpWorkflowService` and the shared
  `ApprovalOutcomeAnnounced` notification.
- Accounts Payable/Receivable's own `RecordSupplierInvoicePaymentCommand`/
  `RecordCustomerInvoiceCollectionCommand` (both amended, additively, to accept `CashAccountId` and call
  `CashTransactionAutoPostingService`).
- Audit (`IAuditableCommand` on every Cash command).
- Permission module - `Finance.CashAccount.*`(6)/`Finance.CashTransaction.*`(6)/
  `Finance.CashReconciliation.*`(4)/`Finance.CashClosing.Create`(1) permissions; Workflow's own pre-existing
  `Workflow.Approve`/`Workflow.Reject` gate manual Cash Transaction approval, exactly as Voucher's own
  precedent.

## Workflow

```
CashAccount:      Create --> Active --Deactivate/Activate--> Active/Inactive --Close--> Closed (terminal)

CashTransaction (manual Receipt/Payment/Adjustment):
  Create --> Draft --Submit--> PendingApproval --Approved(final)--> Posted (creates+posts a Voucher)
                              --Rejected--> Rejected
  Posted --Reverse--> Reversed (new reversal Transaction: Draft --Post (no approval)--> Posted)

CashTransaction (Transfer): Create --> both sides Posted immediately (one shared Voucher, no approval)

CashTransaction (AP/AR auto-generated): Create --> Posted immediately (Invoice's own approval already authorized it)

CashReconciliation: Create --> Draft (uncleared Lines) --ToggleLine (repeatable)--> Draft --Complete--> Completed

CashPeriodClosing: Create (readiness gate: Completed Reconciliation covering Period End + no open Transactions)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `Finance.CashAccount.Create` / `.Read` / `.Update` / `.Activate` / `.Deactivate` / `.Close` | Cash Account lifecycle |
| `Finance.CashTransaction.Create` / `.Read` / `.Submit` / `.Reverse` | Cash Transaction lifecycle |
| `Finance.CashReconciliation.Create` / `.Read` / `.Update` / `.Complete` | Cash Reconciliation lifecycle |
| `Finance.CashClosing.Create` | Close a Cash Account's own Fiscal Period |

Approve/Reject a manually-Submitted Cash Transaction are gated by Workflow's own pre-existing
`Workflow.Approve`/`Workflow.Reject` policies (no Finance-specific approve/reject permission).

## Required Data

`CashAccount`: `Id`,`TenantId`,`CompanyId`,`AccountCode`,`AccountName`,`CashAccountType`,`LinkedGlAccountId`,
`CurrencyId`(nullable),`Custodian`(nullable),`OpeningBalance`,`Status`, audit columns.
`CashTransaction`: `Id`,`TenantId`,`CompanyId`,`TransactionNumber`,`CashAccountId`,`TransactionType`,
`Amount`,`TransactionDate`,`FiscalPeriodId`,`Description`,`CounterpartAccountId`,
`CounterpartCashAccountId`(nullable),`TransferGroupId`(nullable),`SourceReferenceType`(nullable),
`SourceReferenceId`(nullable),`Status`,`WorkflowInstanceId`(nullable),`VoucherId`(nullable),
`RejectionReason`(nullable),`CashReconciliationId`(nullable),`IsIncrease`, audit columns.
`CashReconciliation`: `Id`,`TenantId`,`CompanyId`,`CashAccountId`,`StatementDate`,`OpeningBalance`,
`StatementBalance`,`Status`, audit columns. `CashReconciliationLine` (owned): `Id`,`CashTransactionId`,
`SignedAmount`,`Cleared`.
`CashPeriodClosing`: `Id`,`TenantId`,`CompanyId`,`CashAccountId`,`FiscalPeriodId`,`ClosingBalance`, audit
columns.

## API Candidates

- `POST/GET /api/v1/finance/cash-accounts`, `GET .../{id}`, `GET .../{id}/balance`, `PUT .../{id}`,
  `POST .../{id}/activate|deactivate|close`
- `POST /api/v1/finance/cash-transactions/receipts|payments|transfers|adjustments`,
  `GET .../cash-transactions`, `GET .../{id}`, `GET .../register`, `POST .../{id}/submit`,
  `POST .../{id}/reverse`
- `POST/GET /api/v1/finance/cash-reconciliations`, `GET .../{id}`,
  `POST .../{id}/lines/{cashTransactionId}/toggle`, `POST .../{id}/complete`
- `POST /api/v1/finance/cash-closings`
- Approve/Reject: `PATCH /api/v1/core/workflow/{workflowInstanceId}/approve|reject` (unchanged, Voucher's own
  precedent).

## Database Candidates

`finance.CashAccount`/`finance.CashTransaction`/`finance.CashReconciliation`/
`finance.CashReconciliationLine`/`finance.CashPeriodClosing` - same-module FKs only
(`CashAccount.LinkedGlAccountId`→`Account`, `CashTransaction.CashAccountId`→`CashAccount`,
`CashTransaction.FiscalPeriodId`→`FiscalPeriod`, `CashTransaction.VoucherId`/`CashReconciliation`'s own
`CashTransactionId` stored as plain `Guid`/`Guid?`, not DB-level FKs, mirroring `Voucher.JournalEntryId`'s
own precedent).

## Acceptance Criteria

- Given a Cash Account with `Status != Active`, when a new Cash Transaction targets it, then
  `CASH_ACCOUNT_NOT_ACTIVE` is thrown.
- Given a Draft Cash Receipt, when Submitted, then `Status == PendingApproval` and `WorkflowInstanceId` is
  set.
- Given a PendingApproval Cash Transaction, when `ApprovalOutcomeAnnounced(IsApproved: true, IsFinal: true)`
  is published, then `Status == Posted`, `VoucherId` is set, and a real Posted `Voucher`/`JournalEntry`/
  `LedgerBalance` exist with the correct Debit/Credit direction for the Transaction's own `IsIncrease`.
- Given a Cash Transfer between two Cash Accounts, when Created, then both the `TransferOut` and `TransferIn`
  Transactions are `Posted` immediately and reference the *same* `VoucherId`.
- Given a Supplier Invoice payment recorded with a `CashAccountId`, when Recorded, then a Posted Cash Payment
  exists with `SourceReferenceType == "Finance.SupplierInvoice"`.
- Given a Cash Reconciliation whose cleared Lines sum to a different balance than the Statement Balance, when
  Completed, then `CASH_RECONCILIATION_NOT_BALANCED` is thrown.
- Given a Completed Cash Reconciliation covering a Fiscal Period's own End Date and no open Cash
  Transactions, when the period is Closed, then a `CashPeriodClosing` record is created.

## Edge Cases

- `ApprovalOutcomeAnnounced` for a `WorkflowInstanceId` matching no known Cash Transaction: silent no-op,
  mirrors `VoucherWorkflowOutcomeHandler` exactly.
- Reversing one side of a Transfer whose pair is not itself `Posted` (should never occur under normal
  operation since both Post together): the pair is simply skipped, only the requested side is reversed.
- A Cash Reconciliation with zero candidate Transactions (nothing Posted since the last Reconciliation):
  `ClearedBalance == OpeningBalance`; `Complete` succeeds only if that already equals the Statement Balance.

## Unit Test

- `CashAccountTests`: Create guards, Activate/Deactivate/Close transitions, `EnsurePostingAllowed`.
- `CashTransactionTests`: Create guards, `IsIncrease`/`SignedAmount` resolution per Type, Submit/Post/Reject
  transitions (both Draft- and PendingApproval-predecessor Post paths), `CreateReversal`/`MarkReversed`,
  `MarkReconciled`.
- `CashReconciliationTests`: Create/ToggleLine/Complete, balance-tolerance guard, `ClearedTransactionIds`.
- `CashPeriodClosingTests`: Create guards.

## Integration Test

- `CashAccountRepositoryTests`/`CashTransactionRepositoryTests`: round-trip persistence, uniqueness,
  `GetUnreconciledPostedAsync`/`HasOpenTransactionsAsync`/`GetTransferPairAsync`.
- `CashPermissionTests`: reflection-based, every new permission across all four controllers.
- `CashCompanyGuardTests`: cross-Company isolation for `CashAccount`/`CashTransaction`.
- `CashPipelineEndToEndTests`: full Create→Submit→(`ApprovalOutcomeAnnounced` Approved, final)→Posted Receipt
  pipeline asserting a real Voucher/JournalEntry/LedgerBalance; Reject path; a Transfer pipeline asserting
  one shared Voucher and a joint Reverse; an Adjustment pipeline; a Reconciliation→Complete pipeline.
- Amended `SupplierInvoicePipelineEndToEndTests`/`CustomerInvoicePipelineEndToEndTests`: assert
  `RecordPayment`/`RecordCollection` now also creates a Posted Cash Payment/Receipt.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Cash/` folder inside the existing `ERP.Modules.Finance.{Domain,Application,Infrastructure,Api}`
projects, sibling to `Vouchers/`. No new Common/Ports - reuses Voucher's own `IWorkflowService` and Chart of
Accounts' own `IAccountRepository`.

## Aggregate shapes

`CashAccount` (flat). `CashTransaction` (flat - no owned children; a Transfer's two sides are two separate
aggregate instances linked by `TransferGroupId`, not a parent/child pair). `CashReconciliation` (header) owns
`CashReconciliationLine[]`. `CashPeriodClosing` (flat).

## CQRS shape

Commands: `CreateCashAccount`, `UpdateCashAccount`, `ActivateCashAccount`, `DeactivateCashAccount`,
`CloseCashAccount`, `CreateCashReceipt`, `CreateCashPayment`, `CreateCashTransfer`, `CreateCashAdjustment`,
`SubmitCashTransaction`, `ReverseCashTransaction`, `CreateCashReconciliation`,
`ToggleCashReconciliationLine`, `CompleteCashReconciliation`, `CloseCashPeriod`. Queries:
`GetCashAccountById`, `SearchCashAccounts`, `GetCashBalance`, `GetCashTransactionById`,
`SearchCashTransactions`, `GetCashRegister`, `GetCashReconciliationById`. `CashPostingService` (2-line
Voucher poster, reused by manual approval, Transfer, and AP/AR auto-posting) and
`CashTransactionAutoPostingService` (AP/AR's own entry point - Create+Post immediately) are Application-layer
services, mirroring `VoucherPostingService`/`AccountsPayablePostingService`'s own shapes.

## Module boundary confirmation

Finance's own module boundary is unchanged - Cash never references `ERP.Modules.Workflow/Attachment.*`
directly (HTTP + shared notification only), and never references `ERP.Modules.Inventory/Purchase/Sales.*`.
Confirmed via direct grep: zero reference to `LedgerBalance`/`CreateJournalEntryCommand`/
`PostJournalEntryCommand` anywhere under the new `Cash/` folders (Business Rule 8).

## Integration Points (future sprints, not built now)

- **Enforcing** `CashPeriodClosing` against new Cash Transaction Create (today it is a readiness *record*
  only, not yet a hard gate - documented gap, Business Rule 9).
- **Petty Cash replenishment workflow** (a scheduled or threshold-triggered Transfer from Bank to Petty Cash)
  - today a Petty Cash replenishment is just a regular, manually-created Cash Transfer; no automation exists.
- **Bank statement import** (CSV/OFX) to auto-populate `CreateCashReconciliationCommand`'s own
  `StatementBalance` and pre-tick matching Lines - today both are entirely manual/caller-supplied.
- **Multi-currency Cash Accounts** - `CurrencyId` exists on `CashAccount` but no FX revaluation posting is
  built this sprint (Exchange Difference remains its own separate, still-future Phase 7 roadmap line).

# Accounts Receivable

## Business Goal

Give a Finance/AR Clerk a structured, approvable Customer Invoice that can be matched against Sales' own
purpose-built AR source document (`InvoiceRequest`), tracked through Due Date/Aging/Collection Status, and
adjusted via Credit/Debit Notes - all posting through the exact same Voucher→Journal Entry pipeline the
Voucher sprint already built, mirroring Accounts Payable's own shape closely but on the opposite side of the
ledger. This is Phase 7's sixth sprint. **AR owns customer receivables; AR creates accounting vouchers
through Finance's own existing services (`CreateVoucherCommand`/`VoucherPostingService`); AR never updates
General Ledger directly; Journal Posting remains entirely inside Finance** - Chart of Accounts, General
Ledger, Journal, Voucher, and Accounts Payable (Phase 7's first five sprints) are untouched by this one.

## Actors

- **AR Clerk** - creates a Draft Customer Invoice (referencing an Approved `InvoiceRequest` when available),
  submits it for approval (which runs Invoice Request Matching first).
- **Finance Manager / Approver** - approves or rejects via Workflow's own generic approve/reject endpoints
  (never an AR-specific action - mirrors Voucher's/AP's own precedent exactly).
- **Finance's own `CustomerInvoiceWorkflowOutcomeHandler`/`CustomerNoteWorkflowOutcomeHandler`** - the only
  place an Invoice/Note is actually Approved (creating and posting its Voucher) or Rejected.
- **Sales module** - read-only, via HTTP (Finance never references `ERP.Modules.Sales.*`) - the source of
  the `InvoiceRequest` data matching compares against.

## Preconditions

- Chart of Accounts, General Ledger, Journal, Voucher, and Accounts Payable (Phase 7's first five sprints)
  are complete - `Account`, `FiscalPeriod`, `JournalEntry`, `Voucher`, `CreateVoucherCommand`,
  `VoucherPostingService` all exist and are reused unchanged; AP's own `SupplierInvoice`/`SupplierNote`
  shape is this sprint's own structural template, mirrored onto the opposite ledger side.
- Sales module (Phase 3) is complete - `InvoiceRequest` (`Draft→Submitted→Approved`/`Rejected`/`Cancelled`,
  owning `SalesOrderId`/`ShipmentId`/`CustomerId`/`CurrencyId` and a computed `RequestedAmount`) already
  exists, is a public, permission-gated REST resource (`GET /api/v1/sales/invoice-requests/{id}`), and its
  own class-doc comment explicitly names it as "the source document Finance's future Accounts Receivable
  will consume" - this sprint is that consumer.

## Business Rules

1. **`CustomerInvoice`** (Company-owned aggregate root, owns `CustomerInvoiceLine[]`) - `InvoiceNumber`
   (unique per Company, immutable)/`CustomerId` (validated exists/Active at Create time via a new
   Finance-local `ICustomerValidationService`, mirroring Sales' own identically-shaped port -
   `CUSTOMER_NOT_FOUND`/`CUSTOMER_NOT_ACTIVE`; additionally cross-checked against the linked
   `InvoiceRequest`'s own `CustomerId` during matching at Submit time, a mismatch there degrading
   `MatchStatus` to `Variance` rather than blocking)/`InvoiceRequestId` (nullable)/`ReceivableAccountId`
   (required - the AR control Account each Invoice debits; validated posting-allowed/Active exactly like
   every other Account reference in Finance)/`FiscalPeriodId` (must be `Open` at Create)/`InvoiceDate`/
   `DueDate` (must be ≥ `InvoiceDate`, `AR_DUE_DATE_BEFORE_INVOICE_DATE`)/`Description`/`Status`
   (`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→`Cancelled`)/`MatchStatus`
   (`NotMatched`/`Matched`/`Variance`, recorded once at Submit time)/`WorkflowInstanceId`/`VoucherId`
   (nullable, set only once `Approved` - the *only* place a Customer Invoice ever touches a
   balance-affecting object, and even then only by reference to a Voucher, never a Journal Entry
   directly)/`ReceivedAmount` (starts 0, mutated only by `RecordCollection`)/`RejectionReason`.
2. **`CustomerInvoiceLine`** (owned entity) - `AccountId` (the Credit/Revenue side, validated
   posting-allowed/Active)/`Amount` (positive)/`Description`. At least 1 Line required; `TotalAmount =
   sum(Lines.Amount)`. Unlike `JournalEntry`/`VoucherLine`, a Line carries **no** separate Debit/Credit
   split - every Line is implicitly the Credit (Revenue) side, with the single `ReceivableAccountId` always
   the Debit side (Business Rule 6) - the natural shape of a customer invoice, and the structural mirror
   image of `SupplierInvoiceLine`'s own shape (where every Line is Debit and `PayableAccountId` is Credit),
   since Receivable is an Asset (normal Debit balance) where Payable is a Liability (normal Credit balance).
3. **Invoice Request Matching** (`InvoiceRequestMatchingService`, Application layer, runs once at Submit) -
   compares the Invoice against its linked `InvoiceRequest` (if any), read via a new Finance-local
   `ISalesDocumentValidationService` (HTTP, mirrors `IPurchaseDocumentValidationService`'s own pattern -
   Finance never references `ERP.Modules.Sales.*` directly). **Not a three-way match** like Accounts
   Payable's own `PurchaseOrder`+`GoodsReceipt` pattern - Sales' `InvoiceRequest` is already a
   purpose-built, single AR source document combining `SalesOrderId`+`ShipmentId`+`CustomerId` at its own
   `Approved` gate (the direct Sales-side equivalent of Purchase Order's own "Approved = ready to invoice
   against"), so one validated reference is sufficient. **`Matched`** requires: the `InvoiceRequest` exists,
   `Status == Approved`, its own `CustomerId` equals the Invoice's own, and the Invoice's own `TotalAmount`
   is within a small tolerance (`0.01`) of the `InvoiceRequest`'s own `RequestedAmount`. Any mismatch
   produces `Variance` (never blocks Submit - identical reasoning to Accounts Payable's own Business Rule
   3: a flag for the human Approver, not an automatic rejection). **`NotMatched`** when no `InvoiceRequest`
   is linked at all (a standalone/service invoice, a legitimate, common AR scenario this platform must
   support, not an error case).
4. **`Submit`** (`Draft`→`PendingApproval`) runs Invoice Request Matching (Business Rule 3), records the
   `MatchStatus`, then starts a Workflow approval instance via Finance's own **pre-existing**
   `IWorkflowService`/`HttpWorkflowService` (built in the Voucher sprint, reused unchanged - no new
   Workflow-integration code this sprint) with `documentType = "CustomerInvoiceApproval"`,
   `targetModule = "Finance.CustomerInvoice"`.
5. **The Workflow outcome, never an AR-specific approve/reject endpoint, is the only path to
   `Approved`/`Rejected`** - `CustomerInvoiceWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`
   is, in shape, identical to `SupplierInvoiceWorkflowOutcomeHandler`. **On a final Approval**, it delegates
   to `AccountsReceivablePostingService`, which: (a) builds `VoucherLineRequest[]` - one Debit line for
   `ReceivableAccountId` summing `TotalAmount` plus one Credit line per Invoice Line (balanced by
   construction), (b) calls the **pre-existing** `CreateVoucherCommand` (`VoucherType.Journal`,
   `VoucherNumber = "AR-" + InvoiceNumber`) - satisfying "AR creates accounting vouchers through Finance's
   own existing services" literally, (c) loads the new Voucher and calls the **pre-existing**
   `VoucherPostingService.PostAsync` directly - posting the Voucher immediately from `Draft`, skipping
   Voucher's own Submit/Workflow-approval step entirely, since the Customer Invoice's own approval is what
   authorized this (the identical reasoning already applied to Accounts Payable's own posting flow and to
   Voucher's own system-generated Reverse), (d) calls `invoice.Approve(voucherId, actorId)`, recording only
   a `Guid` reference. **AR never calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` itself
   anywhere** - `VoucherPostingService` is the only caller of those. **On rejection**, it calls
   `invoice.Reject(reason, actorId)` - no Voucher is ever created for a rejected Invoice.
6. **`RecordCollection(amount, actorId)`** (only from `Approved`) increments `ReceivedAmount`; rejects an
   amount that would push `ReceivedAmount` above `TotalAmount` (`AR_COLLECTION_EXCEEDS_OUTSTANDING`).
   `CollectionStatus` (`Uncollected`/`PartiallyCollected`/`Collected`) is a **computed** property from
   `ReceivedAmount` vs `TotalAmount`, never stored - this sprint tracks collection status only; it does
   **not** create a Receipt Voucher/move cash - identical scope boundary to Accounts Payable's own
   `RecordPayment` (Cash/Bank remain Backlog, already flagged as a deliberately deferred Integration
   Point).
7. **`CustomerNote`** (Company-owned aggregate root, owns `CustomerNoteLine[]`) - one aggregate with a
   `NoteType` discriminator (`Credit`/`Debit`), mirroring `Voucher`'s/`SupplierNote`'s own "one aggregate +
   Type enum" shape. `NoteNumber` (unique per Company)/`NoteType`/`CustomerInvoiceId` (required - must
   reference an `Approved` Invoice; inherits that Invoice's own `ReceivableAccountId`, never
   caller-supplied separately)/`FiscalPeriodId`/`PostingDate`/`Description`/`Status` (identical lifecycle
   shape to `CustomerInvoice`)/`WorkflowInstanceId`/`VoucherId`/`RejectionReason`. `CustomerNoteLine`:
   `AccountId`/`Amount`(positive)/`Description` - same single-sided shape as `CustomerInvoiceLine`.
8. **Credit Note reduces the receivable; Debit Note increases it - structural mirror images, and
   themselves the structural mirror image of Accounts Payable's own Credit/Debit Note shapes**, since
   Receivable (Asset) and Payable (Liability) sit on opposite sides of the normal-balance ledger. On
   Approval, `AccountsReceivablePostingService` builds: **Credit Note** → Credit `ReceivableAccountId`
   (reduces the asset) / Debit each Note Line (reverses/reduces the original revenue); **Debit Note** →
   Debit `ReceivableAccountId` (increases the asset) / Credit each Note Line (adds revenue/correction) -
   the exact same shape a fresh Invoice posting uses. Same Submit→Workflow→Approve pipeline as
   `CustomerInvoice` (`documentType = "CustomerNoteApproval"`, `targetModule = "Finance.CustomerNote"`),
   same `CustomerNoteWorkflowOutcomeHandler` shape.
9. **Aging** (`GetAccountsReceivableAgingQuery`) - a computed read, one row per Customer, bucketing every
   `Approved` Invoice's own **net outstanding** (`TotalAmount - ReceivedAmount - sum(approved Credit Note
   amounts) + sum(approved Debit Note amounts)` for that Invoice) into
   `Current`/`1-30`/`31-60`/`61-90`/`90+` by `DueDate` vs an as-of date - mirrors Accounts Payable's own
   Aging exactly, on the receivable side. Fully collected Invoices (`OutstandingAmount == 0`) are excluded.
10. **Customer Statement** (`GetCustomerStatementQuery`) - a computed read for one Customer over a date
    range: every `Approved` Invoice/Note in chronological order plus a running balance - mirrors Vendor
    Statement's own shape exactly.
11. **Attachment support is frontend-only, no backend dependency** - identical to Voucher's/Accounts
    Payable's own precedent; the Customer Invoice/Note detail pages embed the pre-existing, generic
    `AttachmentPanel.vue` with `entity-type="Finance.CustomerInvoice"`/`"Finance.CustomerNote"`.
12. **Company isolation** applied identically to every prior Finance feature -
    `CustomerInvoiceCompanyGuard`/`CustomerNoteCompanyGuard` on every caller-suppliable-id load path, plus
    cross-Company `FiscalPeriodId`/`AccountId`/linked-Invoice rejection on every command that accepts one
    as input.

## Constraints

- `InvoiceNumber`/`CustomerId`/`InvoiceRequestId`/`ReceivableAccountId`/`FiscalPeriodId` and every Line's
  `AccountId`/`Amount` are immutable after Create - correcting a mistaken Invoice is Cancel-and-recreate (if
  still `Draft`/`Rejected`) or a Credit/Debit Note (if already `Approved`), never edit-in-place - identical
  rationale to `SupplierInvoice`'s own precedent.
- Zero change to `Voucher`/`JournalEntry`/`CreateVoucherCommand`/`VoucherPostingService`/
  `LedgerBalancePostingService` - this sprint only ever *calls* them, through the exact same command
  surface a manual Voucher approval already uses.
- Zero new compile-time dependency on Sales' own Domain/Application/Api projects - Sales integration is
  HTTP-only, via a Finance-local `ISalesDocumentValidationService`/`ICustomerValidationService` pair (own
  copies, no shared library), identical in kind to Accounts Payable's own Purchase integration.

## Dependencies

- Voucher's own `CreateVoucherCommand`/`VoucherPostingService`/`IVoucherRepository` (reused unchanged, same
  module, direct DI).
- General Ledger's own `FiscalPeriodResolution`/`IFiscalYearRepository`/`Account`/`IAccountRepository`
  (reused unchanged).
- Finance's own pre-existing `IWorkflowService`/`HttpWorkflowService` (built in the Voucher sprint, reused
  unchanged) and the shared `ApprovalOutcomeAnnounced` notification.
- Sales module, via two new Finance-local HTTP read ports: `ISalesDocumentValidationService`
  (`GetInvoiceRequestAsync`) and `ICustomerValidationService` (mirrors Sales' own identical port, a
  Finance-local copy).
- Attachment module, via the frontend only (Business Rule 11).
- Audit (`IAuditableCommand` on every command).
- Permission module - 9 new `Finance.CustomerInvoice.*`/`Finance.CustomerNote.*`/
  `Finance.AccountsReceivable.Read` permissions; Approve/Reject reuse Workflow's own pre-existing
  `Workflow.Approve`/`Workflow.Reject` policies - no AR-side approve/reject permission, per the Voucher/AP
  precedent.

## Workflow

```
CustomerInvoice: (Create) --> Draft --Submit (runs Invoice Request match, starts Workflow)--> PendingApproval
                 --Workflow Approved (final)--> Approved (creates+posts a Voucher)
                 --Workflow Rejected--> Rejected
                 Draft/Rejected --Cancel--> Cancelled
                 Approved --RecordCollection--> Approved (ReceivedAmount increases; CollectionStatus computed)

CustomerNote: identical shape, referencing an Approved CustomerInvoice; Approval direction (Debit/Credit
              ReceivableAccountId) depends on NoteType.
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `Finance.CustomerInvoice.Create` | Create a Draft Customer Invoice |
| `Finance.CustomerInvoice.Read` | Read/search Customer Invoices |
| `Finance.CustomerInvoice.Submit` | Submit for approval (runs Invoice Request matching) |
| `Finance.CustomerInvoice.RecordCollection` | Record a collection against an Approved Invoice |
| `Finance.CustomerInvoice.Cancel` | Cancel a Draft/Rejected Invoice |
| `Finance.CustomerNote.Create` | Create a Draft Credit/Debit Note |
| `Finance.CustomerNote.Read` | Read/search Credit/Debit Notes |
| `Finance.CustomerNote.Submit` | Submit for approval |
| `Finance.AccountsReceivable.Read` | Read the Aging report / Customer Statement |

Approve/Reject are gated by Workflow's own pre-existing `Workflow.Approve`/`Workflow.Reject` policies (no
AR-specific approve/reject permission - Voucher/AP precedent).

## Required Data

`CustomerInvoice`: `Id`,`TenantId`,`CompanyId`,`InvoiceNumber`,`CustomerId`,`InvoiceRequestId`(nullable),
`ReceivableAccountId`,`FiscalPeriodId`,`InvoiceDate`,`DueDate`,`Description`,`Status`,`MatchStatus`,
`WorkflowInstanceId`(nullable),`VoucherId`(nullable),`ReceivedAmount`,`RejectionReason`(nullable), audit
columns.
`CustomerInvoiceLine` (owned): `Id`,`AccountId`,`Amount`,`Description`(nullable).
`CustomerNote`: `Id`,`TenantId`,`CompanyId`,`NoteNumber`,`NoteType`,`CustomerInvoiceId`,`FiscalPeriodId`,
`PostingDate`,`Description`,`Status`,`WorkflowInstanceId`(nullable),`VoucherId`(nullable),
`RejectionReason`(nullable), audit columns.
`CustomerNoteLine` (owned): `Id`,`AccountId`,`Amount`,`Description`(nullable).

## API Candidates

- `POST /api/v1/finance/customer-invoices` / `GET .../customer-invoices` / `GET .../customer-invoices/{id}`
- `POST /api/v1/finance/customer-invoices/{id}/submit`
- `POST /api/v1/finance/customer-invoices/{id}/record-collection`
- `POST /api/v1/finance/customer-invoices/{id}/cancel`
- `POST /api/v1/finance/customer-notes` / `GET .../customer-notes` / `GET .../customer-notes/{id}`
- `POST /api/v1/finance/customer-notes/{id}/submit`
- `GET /api/v1/finance/accounts-receivable/aging?asOfDate=`
- `GET /api/v1/finance/accounts-receivable/customer-statement?customerId=&dateFrom=&dateTo=`

## Database Candidates

`finance.CustomerInvoice`/`finance.CustomerInvoiceLine`/`finance.CustomerNote`/`finance.CustomerNoteLine` -
same schema shape as `SupplierInvoice`/`SupplierInvoiceLine`, same-module FKs only
(`CustomerInvoiceLine.AccountId`/`CustomerNoteLine.AccountId`→`Account`,
`CustomerInvoice.FiscalPeriodId`/`CustomerNote.FiscalPeriodId`→`FiscalPeriod`,
`CustomerNote.CustomerInvoiceId`→`CustomerInvoice`); `InvoiceRequestId`/`VoucherId` stored as plain,
non-FK-enforced `Guid?` (same polymorphic-by-convention precedent as `SupplierInvoice.PurchaseOrderId`).

## Acceptance Criteria

- Given a Customer Invoice linked to an Approved Invoice Request with a matching Customer and a total
  within tolerance, when Submitted, then `MatchStatus == Matched`.
- Given a Customer Invoice linked to an Invoice Request whose own total differs beyond tolerance, when
  Submitted, then `MatchStatus == Variance` and the Invoice still reaches `PendingApproval` (never blocked).
- Given a Customer Invoice with no linked Invoice Request, when Submitted, then `MatchStatus == NotMatched`.
- Given a PendingApproval Customer Invoice, when `ApprovalOutcomeAnnounced(IsApproved: true, IsFinal: true)`
  is published, then `Status == Approved`, `VoucherId` is set, and a real, Posted `Voucher`/`JournalEntry`
  exist with one Debit Line for `ReceivableAccountId` summing `TotalAmount` and Credit Lines matching the
  Invoice's own Lines.
- Given a PendingApproval Customer Invoice, when `ApprovalOutcomeAnnounced(IsApproved: false)` is
  published, then `Status == Rejected` and no Voucher is ever created.
- Given `RecordCollection` bringing `ReceivedAmount` above `TotalAmount`, then
  `AR_COLLECTION_EXCEEDS_OUTSTANDING` is thrown.
- Given an Approved Credit Note against an Approved Invoice, when Approved, then a Voucher exists Crediting
  `ReceivableAccountId` and Debiting the Note's own Lines.
- Given an Aging query as of a date past an Invoice's own `DueDate`, then that Invoice's own outstanding
  amount appears in the correct age bucket.

## Edge Cases

- A Customer Invoice referencing an `InvoiceRequestId` that does not exist (deleted/wrong Company) in
  Sales: `ISalesDocumentValidationService` returns `Exists: false`; Submit still succeeds with
  `MatchStatus == Variance` (never a hard failure - identical discipline to Accounts Payable's own
  equivalent Edge Case).
- `ISalesDocumentValidationService`'s HTTP call itself failing (network/5xx): caught, logged, treated as
  `Exists: false` - identical to `HttpPurchaseDocumentValidationService`'s own try/catch shape.
- A Credit/Debit Note referencing a Customer Invoice that is not yet `Approved`: rejected at Create
  (`AR_CUSTOMER_INVOICE_NOT_APPROVED`) - a Note can only adjust an already-posted receivable.
- Aging/Customer Statement queries for a Customer/date range with zero matching Invoices: empty result,
  never an error.

## Unit Test

- `CustomerInvoiceTests`: Create guards (minimum Lines, DueDate ≥ InvoiceDate, positive Amounts); Submit/
  RecordMatchResult transition; `Approve`/`Reject` transitions and guards; `RecordCollection` guard
  (`AR_COLLECTION_EXCEEDS_OUTSTANDING`) and `CollectionStatus` computation; `Cancel` guard (only from
  `Draft`/`Rejected`).
- `CustomerNoteTests`: Create/Submit/Approve/Reject transitions and guards, parameterized across both
  `NoteType`s.

## Integration Test

- `CustomerInvoiceRepositoryTests`/`CustomerNoteRepositoryTests`: round-trip persistence,
  `InvoiceNumber`/`NoteNumber` uniqueness-per-Company.
- `AccountsReceivablePermissionTests`: reflection-based, every new permission (9 total).
- `AccountsReceivableCompanyGuardTests`: cross-Company isolation for both aggregates.
- `InvoiceRequestMatchingServiceTests`: Matched/Variance/NotMatched outcomes against a mocked
  `ISalesDocumentValidationService`.
- `CustomerInvoicePipelineEndToEndTests`: full Create→Submit→(`ApprovalOutcomeAnnounced` Approved,
  final)→Approved pipeline asserting a real Voucher/JournalEntry/LedgerBalance; Reject path creates no
  Voucher; RecordCollection/CollectionStatus; a Credit Note pipeline asserting its own reversing Voucher.
- `AccountsReceivableAgingQueryTests`/`CustomerStatementQueryTests`: bucket correctness, running balance
  correctness, empty-result cases.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `AccountsReceivable/` folder inside the existing `ERP.Modules.Finance.{Domain,Application,Infrastructure,Api}`
projects, sibling to `AccountsPayable/`/`Vouchers/`. New `Common/Ports/ISalesDocumentValidationService.cs`/
`ICustomerValidationService.cs` + matching `ExternalServices/HttpSalesDocumentValidationService.cs`/
`HttpCustomerValidationService.cs` in Finance's own Application/Infrastructure projects - Finance-local
copies, not references to Sales' own identically-shaped ports.

## Aggregate shapes

`CustomerInvoice` (header) owns `CustomerInvoiceLine[]`; `CustomerNote` (header) owns `CustomerNoteLine[]` -
both mirror `SupplierInvoice`/`SupplierInvoiceLine`'s own shape, with every field's accounting direction
flipped to the Asset (Receivable) side instead of the Liability (Payable) side.

## CQRS shape

Commands: `CreateCustomerInvoiceCommand`, `SubmitCustomerInvoiceCommand`, `RecordCustomerInvoiceCollectionCommand`,
`CancelCustomerInvoiceCommand`, `CreateCustomerNoteCommand`, `SubmitCustomerNoteCommand`. Queries:
`GetCustomerInvoiceByIdQuery`, `SearchCustomerInvoicesQuery`, `GetCustomerNoteByIdQuery`,
`SearchCustomerNotesQuery`, `GetAccountsReceivableAgingQuery`, `GetCustomerStatementQuery`.
`AccountsReceivablePostingService` (Application-layer service, not a command/query itself) orchestrates the
`CreateVoucherCommand` + `VoucherPostingService.PostAsync` call from inside both WorkflowOutcomeHandlers -
mirrors `AccountsPayablePostingService`'s own shape exactly, one ledger side flipped.

## Module boundary confirmation

`module-boundary-standard.md`'s "Finance Module" section gains Customer Invoice/Customer Note under Owns
("AR" was already listed there since the General Ledger sprint) and gains "Sales (read-only, via HTTP)"
under May Read. Zero project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Sales.*` anywhere -
confirmed via direct grep once implemented.

## Integration Points (future sprints, not built now)

- **Line-level Product/Quantity reconciliation** against `InvoiceRequestLine` - this sprint matches at the
  header-total level only, mirroring Accounts Payable's own identical scope boundary.
- **Receipt Voucher creation from `RecordCollection`** - today `RecordCollection` only tracks
  `ReceivedAmount`/`CollectionStatus`; wiring it to actually create a `Voucher` (`VoucherType.Receipt`)
  debiting Cash/Bank once Phase 7's own still-Backlog Cash/Bank features exist is the natural next step,
  already flagged as an Accounts-Payable-sprint Integration Point on the payable side.
- **Voucher-side backward traceability** (`SourceReferenceType`/`SourceReferenceId` on `Voucher` itself) -
  today traceability is forward-only (`CustomerInvoice.VoucherId`/`CustomerNote.VoucherId`), identical
  scope boundary to Accounts Payable's own equivalent deferral.

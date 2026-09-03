# Accounts Payable

## Business Goal

Give a Finance/AP Clerk a structured, approvable Supplier Invoice that can be three-way matched against an
existing Purchase Order and Goods Receipt, tracked through Due Date/Aging/Payment Status, and adjusted via
Credit/Debit Notes - all of which post through the exact same Voucher→Journal Entry pipeline the Voucher
sprint already built, never inventing a second posting mechanism. This is Phase 7's fifth sprint. **AP owns
supplier liabilities; AP creates accounting vouchers through Finance's own existing services (`CreateVoucherCommand`/
`VoucherPostingService`); AP never updates General Ledger directly; Journal Posting remains entirely inside
Finance** - Chart of Accounts, General Ledger, Journal, and Voucher (Phase 7's first four sprints) are
untouched by this one.

## Actors

- **AP Clerk** - creates a Draft Supplier Invoice (referencing a Purchase Order/Goods Receipt when available),
  submits it for approval (which runs three-way matching first).
- **Finance Manager / Approver** - approves or rejects via Workflow's own generic approve/reject endpoints
  (never an AP-specific action - mirrors Voucher's own precedent exactly).
- **Finance's own `SupplierInvoiceWorkflowOutcomeHandler`/`SupplierNoteWorkflowOutcomeHandler`** - the only
  place an Invoice/Note is actually Approved (creating and posting its Voucher) or Rejected.
- **Purchase module** - read-only, via HTTP (Finance never references `ERP.Modules.Purchase.*`) - the source
  of the Purchase Order/Goods Receipt data three-way matching compares against.

## Preconditions

- Chart of Accounts, General Ledger, Journal, and Voucher (Phase 7's first four sprints) are complete -
  `Account`, `FiscalPeriod`, `JournalEntry`, `Voucher`, `CreateVoucherCommand`, `VoucherPostingService` all
  exist and are reused unchanged.
- Purchase module (Phase 4) is complete - `PurchaseOrder` (`Draft→Submitted→Approved`/`Rejected`/`Cancelled`,
  no stored header total - computed by summing Line `LineTotal`) and `GoodsReceipt`
  (`Draft→Submitted→Received`/`Cancelled`) both exist with public, permission-gated REST APIs
  (`GET /api/v1/purchase/purchase-orders/{id}`, `GET /api/v1/purchase/goods-receipts/{id}`).

## Business Rules

1. **`SupplierInvoice`** (Company-owned aggregate root, owns `SupplierInvoiceLine[]`) - `InvoiceNumber`
   (the supplier's own reference, unique per Company, immutable)/`SupplierId` (validated exists/Active at
   Create time via a Finance-local `ISupplierValidationService`, mirroring Purchase's own identically-shaped
   port - `SUPPLIER_NOT_FOUND`/`SUPPLIER_NOT_ACTIVE`; additionally cross-checked against the linked Purchase
   Order's own `SupplierId` during Three-Way Matching at Submit time, a mismatch there degrading `MatchStatus`
   to `Variance` rather than blocking, per Business Rule 3)/`PurchaseOrderId` (nullable)/`GoodsReceiptId`
   (nullable)/`PayableAccountId` (required - the AP control Account this Invoice credits; validated
   posting-allowed/Active exactly like every other Account reference in Finance)/`FiscalPeriodId` (must be
   `Open` at Create)/`InvoiceDate`/`DueDate` (must be ≥ `InvoiceDate`,
   `AP_DUE_DATE_BEFORE_INVOICE_DATE`)/`Description`/`Status`
   (`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→`Cancelled`)/`MatchStatus`
   (`NotMatched`/`Matched`/`Variance`, recorded once at Submit time)/`WorkflowInstanceId`/`VoucherId`
   (nullable, set only once `Approved` - the *only* place a Supplier Invoice ever touches a
   balance-affecting object, and even then only by reference to a Voucher, never a Journal Entry
   directly)/`PaidAmount` (starts 0, mutated only by `RecordPayment`)/`RejectionReason`.
2. **`SupplierInvoiceLine`** (owned entity) - `AccountId` (the Debit/Expense-or-Asset side, validated
   posting-allowed/Active)/`Amount` (positive)/`Description`. At least 1 Line required; `TotalAmount =
   sum(Lines.Amount)`. Unlike `JournalEntry`/`VoucherLine`, an Invoice Line carries **no** separate
   Debit/Credit split - every Line is implicitly the Debit side, with the single `PayableAccountId` always
   the Credit side (Business Rule 6) - the natural shape of a supplier invoice (N expense/asset lines, one
   payable).
3. **Three-way matching** (`ThreeWayMatchingService`, Application layer, runs once at Submit) - compares the
   Invoice against its linked Purchase Order (if any) and Goods Receipt (if any), read via Finance-local
   `IPurchaseDocumentValidationService` (HTTP, mirrors `ICurrencyValidationService`'s own pattern - Finance
   never references `ERP.Modules.Purchase.*` directly). **`Matched`** requires: the Purchase Order exists,
   `Status == Approved`, its own `SupplierId` equals the Invoice's own; if a Goods Receipt is linked, it
   exists, `Status == Received`, and its own `PurchaseOrderId` equals the Invoice's linked Purchase Order;
   and the Invoice's own `TotalAmount` is within a small tolerance (`0.01`) of the Purchase Order's own
   computed total (`sum(Lines.LineTotal)`). Any mismatch produces `Variance` (never blocks Submit - a
   Variance is a flag for the Approver to see, not an automatic rejection, since real invoices legitimately
   vary from POs for reasons - freight, rounding, partial delivery - a human approval decision, not a system
   one). **`NotMatched`** when no Purchase Order is linked at all (a standalone/service invoice, a
   legitimate, common AP scenario this platform must support, not an error case). **This sprint matches at
   the header-total level only** - line-by-line Product/Quantity reconciliation against Purchase Order
   Lines/Goods Receipt Lines is a deliberately deferred future enhancement (documented gap, not invented
   here - Purchase's own `GoodsReceiptLine` carries no `UnitCost`/`Amount` at all, pricing lives only on
   `PurchaseOrderLine`, making true line-level 3-way reconciliation a materially larger integration than
   this sprint's own scope).
4. **`Submit`** (`Draft`→`PendingApproval`) runs Three-Way Matching (Business Rule 3), records the
   `MatchStatus`, then starts a Workflow approval instance via Finance's own **pre-existing**
   `IWorkflowService`/`HttpWorkflowService` (built in the Voucher sprint, reused unchanged - no new
   Workflow-integration code this sprint) with `documentType = "SupplierInvoiceApproval"`,
   `targetModule = "Finance.SupplierInvoice"`.
5. **The Workflow outcome, never an AP-specific approve/reject endpoint, is the only path to
   `Approved`/`Rejected`** - `SupplierInvoiceWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`
   is, in shape, identical to `VoucherWorkflowOutcomeHandler`. **On a final Approval**, it delegates to
   `AccountsPayablePostingService`, which: (a) builds `VoucherLineRequest[]` - one Debit line per Invoice
   Line plus one Credit line for `PayableAccountId` summing `TotalAmount` (balanced by construction), (b)
   calls the **pre-existing** `CreateVoucherCommand` (`VoucherType.Journal`, `VoucherNumber = "AP-" +
   InvoiceNumber`) - satisfying "AP creates accounting vouchers through Finance services" literally, (c)
   loads the new Voucher and calls the **pre-existing** `VoucherPostingService.PostAsync` directly (the same
   internal service `VoucherWorkflowOutcomeHandler` itself uses) - **posting the Voucher immediately from
   `Draft`, skipping Voucher's own Submit/Workflow-approval step entirely**, since the Supplier Invoice's own
   approval is what authorized this posting (identical reasoning to why a Voucher's own system-generated
   *reversal* also skips a second approval - `Voucher.Post` already accepts both `PendingApproval` and
   `Draft` as predecessor states for exactly this kind of system-authorized-elsewhere posting), (d) calls
   `invoice.Approve(voucherId, actorId)`, recording only a `Guid` reference. **AP never calls
   `CreateJournalEntryCommand`/`PostJournalEntryCommand` itself anywhere** - `VoucherPostingService` is the
   only caller of those, exactly as it already was for Voucher's own approval flow (Journal Posting remains
   entirely inside Finance's own Voucher/JournalEntry code, untouched by this sprint). **On rejection**, it
   calls `invoice.Reject(reason, actorId)` - no Voucher is ever created for a rejected Invoice.
6. **`RecordPayment(amount, actorId)`** (only from `Approved`) increments `PaidAmount`; rejects an amount
   that would push `PaidAmount` above `TotalAmount` (`AP_PAYMENT_EXCEEDS_OUTSTANDING`). `PaymentStatus`
   (`Unpaid`/`PartiallyPaid`/`Paid`) is a **computed** property from `PaidAmount` vs `TotalAmount`, never
   stored - this sprint tracks payment status only; it does **not** create a Payment Voucher/move cash -
   that is Voucher's own already-flagged future Integration Point ("a Payment Voucher settling a Supplier
   Invoice") and Phase 7's own still-Backlog Payment/Cash/Bank features, deliberately not built here.
7. **`SupplierNote`** (Company-owned aggregate root, owns `SupplierNoteLine[]`) - one aggregate with a
   `NoteType` discriminator (`Credit`/`Debit`), mirroring `Voucher`'s own "one aggregate + Type enum" shape
   rather than two near-identical classes. `NoteNumber` (unique per Company)/`NoteType`/`SupplierInvoiceId`
   (required - must reference an `Approved` Invoice; inherits that Invoice's own `PayableAccountId`, never
   caller-supplied separately)/`FiscalPeriodId`/`PostingDate`/`Description`/`Status`
   (identical lifecycle shape to `SupplierInvoice`)/`WorkflowInstanceId`/`VoucherId`/`RejectionReason`.
   `SupplierNoteLine`: `AccountId`/`Amount`(positive)/`Description` - same single-sided shape as
   `SupplierInvoiceLine`.
8. **Credit Note reduces the payable; Debit Note increases it - structural mirror images, like a Journal
   Entry reversal swaps Debit/Credit.** On Approval, `AccountsPayablePostingService` builds: **Credit Note**
   → Debit `PayableAccountId` (reduces the liability) / Credit each Note Line (reverses/reduces the
   original expense); **Debit Note** → Debit each Note Line (adds expense/correction) / Credit
   `PayableAccountId` (increases the liability) - the exact same shape a fresh Supplier Invoice posting
   uses. Same Submit→Workflow→Approve pipeline as `SupplierInvoice` (`documentType =
   "SupplierNoteApproval"`, `targetModule = "Finance.SupplierNote"`), same
   `SupplierNoteWorkflowOutcomeHandler` shape.
9. **Aging** (`GetAccountsPayableAgingQuery`) - a computed read, one row per Supplier, bucketing every
   `Approved` Invoice's own **net outstanding** (`TotalAmount - PaidAmount - sum(approved Credit Note
   amounts) + sum(approved Debit Note amounts)` for that Invoice) into `Current`/`1-30`/`31-60`/`61-90`/`90+`
   by `DueDate` vs an as-of date - mirrors Trial Balance's/Journal Register's own "computed read, never
   stored state" convention exactly. Fully paid Invoices (`OutstandingAmount == 0`) are excluded.
10. **Vendor Statement** (`GetVendorStatementQuery`) - a computed read for one Supplier over a date range:
    every `Approved` Invoice/Note in chronological order plus a running balance - mirrors Journal Register's
    own rows-plus-totals shape.
11. **Attachment support is frontend-only, no backend dependency** - identical to Voucher's own precedent;
    the Supplier Invoice/Note detail pages embed the pre-existing, generic `AttachmentPanel.vue` with
    `entity-type="Finance.SupplierInvoice"`/`"Finance.SupplierNote"`.
12. **Company isolation** applied identically to every prior Finance feature -
    `SupplierInvoiceCompanyGuard`/`SupplierNoteCompanyGuard` on every caller-suppliable-id load path, plus
    cross-Company `FiscalPeriodId`/`AccountId`/linked-Invoice rejection on every command that accepts one as
    input.

## Constraints

- `InvoiceNumber`/`SupplierId`/`PurchaseOrderId`/`GoodsReceiptId`/`PayableAccountId`/`FiscalPeriodId` and
  every Line's `AccountId`/`Amount` are immutable after Create - correcting a mistaken Invoice is
  Cancel-and-recreate (if still `Draft`/`Rejected`) or a Credit/Debit Note (if already `Approved`), never
  edit-in-place - identical rationale to `JournalEntry`'s/`Voucher`'s own precedent.
- Zero change to `Voucher`/`JournalEntry`/`CreateVoucherCommand`/`VoucherPostingService`/
  `LedgerBalancePostingService` - this sprint only ever *calls* them, through the exact same command surface
  a manual Voucher approval already uses. `Voucher.Create`'s own signature is unchanged - AP traceability is
  forward-only (`SupplierInvoice.VoucherId`/`SupplierNote.VoucherId`), not a new backward
  `SourceReferenceType`/`Id` on `Voucher` itself (a real, documented, deliberately deferred future
  enhancement, avoiding any change to the already-shipped Voucher aggregate).
- Zero new compile-time dependency on Purchase's own Domain/Application/Api projects - Purchase integration
  is HTTP-only, via a Finance-local `IPurchaseDocumentValidationService`/`ISupplierValidationService` pair
  (own copies, no shared library), identical in kind to every prior cross-module validation in this
  platform.

## Dependencies

- Voucher's own `CreateVoucherCommand`/`VoucherPostingService`/`IVoucherRepository` (reused unchanged, same
  module, direct DI).
- General Ledger's own `FiscalPeriodResolution`/`IFiscalYearRepository`/`Account`/`IAccountRepository`
  (reused unchanged).
- Finance's own pre-existing `IWorkflowService`/`HttpWorkflowService` (built in the Voucher sprint, reused
  unchanged - no new Workflow port this sprint) and the shared `ApprovalOutcomeAnnounced` notification.
- Purchase module, via two new Finance-local HTTP read ports:
  `IPurchaseDocumentValidationService` (`GetPurchaseOrderAsync`/`GetGoodsReceiptAsync`) and
  `ISupplierValidationService` (mirrors Purchase's own identical port, a Finance-local copy).
- Attachment module, via the frontend only (Business Rule 11).
- Audit (`IAuditableCommand` on every command).
- Permission module - 9 new `Finance.SupplierInvoice.*`/`Finance.SupplierNote.*`/`Finance.AccountsPayable.Read`
  permissions; Approve/Reject reuse Workflow's own pre-existing `Workflow.Approve`/`Workflow.Reject`
  policies - no AP-side approve/reject permission, per the Voucher precedent.

## Workflow

```
SupplierInvoice: (Create) --> Draft --Submit (runs 3-way match, starts Workflow)--> PendingApproval
                 --Workflow Approved (final)--> Approved (creates+posts a Voucher)
                 --Workflow Rejected--> Rejected
                 Draft/Rejected --Cancel--> Cancelled
                 Approved --RecordPayment--> Approved (PaidAmount increases; PaymentStatus computed)

SupplierNote: identical shape, referencing an Approved SupplierInvoice; Approval direction (Debit/Credit
              PayableAccountId) depends on NoteType.
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `Finance.SupplierInvoice.Create` | Create a Draft Supplier Invoice |
| `Finance.SupplierInvoice.Read` | Read/search Supplier Invoices |
| `Finance.SupplierInvoice.Submit` | Submit for approval (runs 3-way matching) |
| `Finance.SupplierInvoice.RecordPayment` | Record a payment against an Approved Invoice |
| `Finance.SupplierInvoice.Cancel` | Cancel a Draft/Rejected Invoice |
| `Finance.SupplierNote.Create` | Create a Draft Credit/Debit Note |
| `Finance.SupplierNote.Read` | Read/search Credit/Debit Notes |
| `Finance.SupplierNote.Submit` | Submit for approval |
| `Finance.AccountsPayable.Read` | Read the Aging report / Vendor Statement |

Approve/Reject are gated by Workflow's own pre-existing `Workflow.Approve`/`Workflow.Reject` policies (no
AP-specific approve/reject permission - Voucher precedent).

## Required Data

`SupplierInvoice`: `Id`,`TenantId`,`CompanyId`,`InvoiceNumber`,`SupplierId`,`PurchaseOrderId`(nullable),
`GoodsReceiptId`(nullable),`PayableAccountId`,`FiscalPeriodId`,`InvoiceDate`,`DueDate`,`Description`,
`Status`,`MatchStatus`,`WorkflowInstanceId`(nullable),`VoucherId`(nullable),`PaidAmount`,
`RejectionReason`(nullable), audit columns.
`SupplierInvoiceLine` (owned): `Id`,`AccountId`,`Amount`,`Description`(nullable).
`SupplierNote`: `Id`,`TenantId`,`CompanyId`,`NoteNumber`,`NoteType`,`SupplierInvoiceId`,`FiscalPeriodId`,
`PostingDate`,`Description`,`Status`,`WorkflowInstanceId`(nullable),`VoucherId`(nullable),
`RejectionReason`(nullable), audit columns.
`SupplierNoteLine` (owned): `Id`,`AccountId`,`Amount`,`Description`(nullable).

## API Candidates

- `POST /api/v1/finance/supplier-invoices` / `GET .../supplier-invoices` / `GET .../supplier-invoices/{id}`
- `POST /api/v1/finance/supplier-invoices/{id}/submit`
- `POST /api/v1/finance/supplier-invoices/{id}/record-payment`
- `POST /api/v1/finance/supplier-invoices/{id}/cancel`
- `POST /api/v1/finance/supplier-notes` / `GET .../supplier-notes` / `GET .../supplier-notes/{id}`
- `POST /api/v1/finance/supplier-notes/{id}/submit`
- `GET /api/v1/finance/accounts-payable/aging?asOfDate=`
- `GET /api/v1/finance/accounts-payable/vendor-statement?supplierId=&dateFrom=&dateTo=`

## Database Candidates

`finance.SupplierInvoice`/`finance.SupplierInvoiceLine`/`finance.SupplierNote`/`finance.SupplierNoteLine` -
same schema shape as `Voucher`/`VoucherLine`, same-module FKs only
(`SupplierInvoiceLine.AccountId`/`SupplierNoteLine.AccountId`→`Account`,
`SupplierInvoice.FiscalPeriodId`/`SupplierNote.FiscalPeriodId`→`FiscalPeriod`,
`SupplierNote.SupplierInvoiceId`→`SupplierInvoice`); `PurchaseOrderId`/`GoodsReceiptId`/`VoucherId` stored
as plain, non-FK-enforced `Guid?` (same polymorphic-by-convention precedent as `JournalEntry.SourceReferenceId`).

## Acceptance Criteria

- Given a Supplier Invoice linked to an Approved Purchase Order with a matching Supplier and a total within
  tolerance, when Submitted, then `MatchStatus == Matched`.
- Given a Supplier Invoice linked to a Purchase Order whose own total differs beyond tolerance, when
  Submitted, then `MatchStatus == Variance` and the Invoice still reaches `PendingApproval` (never blocked).
- Given a Supplier Invoice with no linked Purchase Order, when Submitted, then `MatchStatus == NotMatched`.
- Given a PendingApproval Supplier Invoice, when `ApprovalOutcomeAnnounced(IsApproved: true, IsFinal: true)`
  is published, then `Status == Approved`, `VoucherId` is set, and a real, Posted `Voucher`/`JournalEntry`
  exist with Debit Lines matching the Invoice's own Lines and one Credit Line for `PayableAccountId` summing
  `TotalAmount`.
- Given a PendingApproval Supplier Invoice, when `ApprovalOutcomeAnnounced(IsApproved: false)` is published,
  then `Status == Rejected` and no Voucher is ever created.
- Given `RecordPayment` bringing `PaidAmount` above `TotalAmount`, then `AP_PAYMENT_EXCEEDS_OUTSTANDING` is
  thrown.
- Given an Approved Credit Note against an Approved Invoice, when Approved, then a Voucher exists Debiting
  `PayableAccountId` and Crediting the Note's own Lines.
- Given an Aging query as of a date past an Invoice's own `DueDate`, then that Invoice's own outstanding
  amount appears in the correct age bucket.

## Edge Cases

- A Supplier Invoice referencing a `PurchaseOrderId` that does not exist (deleted/wrong Company) in
  Purchase: `IPurchaseDocumentValidationService` returns `Exists: false`; Submit still succeeds with
  `MatchStatus == Variance` (never a hard failure - Purchase being unreachable/the reference being stale
  must never block Finance's own approval pipeline, mirroring Inventory-event auto-posting's own
  "documented gap, not silently invented, never propagate the failure" discipline).
- `IPurchaseDocumentValidationService`'s HTTP call itself failing (network/5xx): caught, logged, treated as
  `Exists: false` - identical to `HttpCurrencyValidationService`'s own try/catch shape.
- A Credit/Debit Note referencing a Supplier Invoice that is not yet `Approved`: rejected at Create
  (`AP_SUPPLIER_INVOICE_NOT_APPROVED`) - a Note can only adjust an already-posted liability.
- Aging/Vendor Statement queries for a Supplier/date range with zero matching Invoices: empty result, never
  an error.

## Unit Test

- `SupplierInvoiceTests`: Create guards (minimum Lines, DueDate ≥ InvoiceDate, positive Amounts); Submit/
  RecordMatchResult transition; `Approve`/`Reject` transitions and guards; `RecordPayment` guard
  (`AP_PAYMENT_EXCEEDS_OUTSTANDING`) and `PaymentStatus` computation; `Cancel` guard (only from
  `Draft`/`Rejected`).
- `SupplierNoteTests`: Create guard (must reference an Approved Invoice - Application-layer concern, tested
  at the handler level); Submit/Approve/Reject transitions.

## Integration Test

- `SupplierInvoiceRepositoryTests`/`SupplierNoteRepositoryTests`: round-trip persistence,
  `InvoiceNumber`/`NoteNumber` uniqueness-per-Company.
- `AccountsPayablePermissionTests`: reflection-based, every new permission (9 total).
- `AccountsPayableCompanyGuardTests`: cross-Company isolation for both aggregates.
- `ThreeWayMatchingServiceTests`: Matched/Variance/NotMatched outcomes against a mocked
  `IPurchaseDocumentValidationService`.
- `SupplierInvoicePipelineEndToEndTests`: full Create→Submit→(`ApprovalOutcomeAnnounced` Approved,
  final)→Approved pipeline asserting a real Voucher/JournalEntry/LedgerBalance; Reject path creates no
  Voucher; RecordPayment/PaymentStatus; a Credit Note pipeline asserting its own reversing Voucher.
- `AccountsPayableAgingQueryTests`/`VendorStatementQueryTests`: bucket correctness, running balance
  correctness, empty-result cases.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `AccountsPayable/` folder inside the existing `ERP.Modules.Finance.{Domain,Application,Infrastructure,Api}`
projects, sibling to `Vouchers/`/`JournalEntries/`. New `Common/Ports/IPurchaseDocumentValidationService.cs`/
`ISupplierValidationService.cs` + matching `ExternalServices/HttpPurchaseDocumentValidationService.cs`/
`HttpSupplierValidationService.cs` in Finance's own Application/Infrastructure projects - Finance-local
copies, not references to Purchase's own identically-shaped ports.

## Aggregate shapes

`SupplierInvoice` (header) owns `SupplierInvoiceLine[]`; `SupplierNote` (header) owns `SupplierNoteLine[]` -
both mirror `Voucher`/`VoucherLine`'s own header/owned-lines shape, with the single-sided (no Debit/Credit
split per Line) simplification described in Business Rule 2.

## CQRS shape

Commands: `CreateSupplierInvoiceCommand`, `SubmitSupplierInvoiceCommand`, `RecordSupplierInvoicePaymentCommand`,
`CancelSupplierInvoiceCommand`, `CreateSupplierNoteCommand`, `SubmitSupplierNoteCommand`. Queries:
`GetSupplierInvoiceByIdQuery`, `SearchSupplierInvoicesQuery`, `GetSupplierNoteByIdQuery`,
`SearchSupplierNotesQuery`, `GetAccountsPayableAgingQuery`, `GetVendorStatementQuery`.
`AccountsPayablePostingService` (Application-layer service, not a command/query itself) orchestrates the
`CreateVoucherCommand` + `VoucherPostingService.PostAsync` call from inside both WorkflowOutcomeHandlers -
mirrors `VoucherPostingService`'s own shape one layer up.

## Module boundary confirmation

`module-boundary-standard.md`'s "Finance Module" section gains Supplier Invoice/Supplier Note under Owns
(Voucher/AR/AP were already listed there since the General Ledger sprint) and gains "Purchase (read-only,
via HTTP)" under May Read. Zero project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Purchase.*`
anywhere - confirmed via direct grep once implemented.

## Integration Points (future sprints, not built now)

- **Line-level three-way matching** (Product/Quantity reconciliation against `PurchaseOrderLine`/
  `GoodsReceiptLine`, not just header totals) - Business Rule 3's own documented scope boundary.
- **Payment Voucher creation from `RecordPayment`** - today `RecordPayment` only tracks `PaidAmount`/
  `PaymentStatus`; wiring it to actually create a `Voucher` (`VoucherType.Payment`) crediting Cash/Bank once
  Phase 7's own still-Backlog Cash/Bank features exist is the natural next step, already flagged as a
  Voucher-sprint Integration Point.
- **Voucher-side backward traceability** (`SourceReferenceType`/`SourceReferenceId` on `Voucher` itself,
  pointing back at the originating Supplier Invoice/Note) - today traceability is forward-only
  (`SupplierInvoice.VoucherId`/`SupplierNote.VoucherId`); a symmetric backward reference would require
  extending `Voucher.Create`'s own signature, deliberately not touched this sprint.
- **Accounts Receivable** (Phase 7's own next still-unchecked roadmap line) will likely mirror this sprint's
  own shape closely (Customer Invoice, matched against Sales Order/Shipment) once built.

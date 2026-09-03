# Voucher

## Business Goal

Give a Finance Manager a structured, approvable **source document** for the four standard voucher types
(Payment/Receipt/Contra/Journal) that, once approved, posts through General Ledger's own already-complete
`JournalEntry` Create/Post pipeline - never inventing a second posting mechanism. This is Phase 7's fourth
sprint: **Voucher owns the accounting document and its approval; Journal owns the accounting entry; Ledger
owns the balance. Voucher never updates a balance directly** - it only ever reaches a balance by creating and
posting a `JournalEntry`, the exact same command path a manual Journal Entry or an automatic Inventory
posting already uses.

## Actors

- **Finance Clerk** - creates a Draft Voucher (Voucher Number, Type, Fiscal Period, Posting Date,
  Description, balanced Lines), submits it for approval.
- **Finance Manager / Approver** - approves or rejects the Voucher's own Workflow instance via the Workflow
  module's own generic approve/reject endpoints (never a Finance-specific approve/reject action - mirrors
  Purchase Order's own precedent exactly).
- **Workflow module** - owns the approval state machine; announces the outcome via the pre-existing,
  cross-module `ApprovalOutcomeAnnounced` notification.
- **Finance's own `VoucherWorkflowOutcomeHandler`** - the only place a Voucher is actually Posted (creating
  and posting its `JournalEntry`) or Rejected - mirrors `PurchaseOrderWorkflowOutcomeHandler` exactly.

## Preconditions

- Chart of Accounts, General Ledger, and Journal (Phase 7's first three sprints) are complete - `Account`,
  `FiscalYear`/`FiscalPeriod`, `JournalEntry`/`JournalEntryLine`, `PostingRule`, `LedgerBalance` all exist and
  are unchanged by this sprint.
- Phase 3.4 Security Hardening remains closed (verified before General Ledger proceeded; unchanged since).
- The Workflow module's generic `WorkflowInstance` approve/reject API and the cross-module
  `ApprovalOutcomeAnnounced` notification (`ERP.BuildingBlocks.Application.Workflow`) already exist and are
  reused unchanged, exactly as Purchase Order/Sales Order/Supplier Quotation already do.
- The Attachment module's generic, polymorphic `AttachmentFile` (`EntityType`/`EntityId`) API already exists
  and is reused unchanged - no backend dependency, only a frontend `AttachmentPanel.vue` embed.

## Business Rules

1. **`Voucher`** (Company-owned aggregate root, owns `VoucherLine[]` - header/owned-lines, mirrors
   `JournalEntry`'s own shape) - `VoucherNumber` (required, unique per Company, immutable), `VoucherType`
   (`Payment`/`Receipt`/`Contra`/`Journal`, immutable), `FiscalPeriodId` (immutable, must be `Open` at
   Create - reuses `FiscalPeriodResolution.RequireOpenAsync`, the exact same helper `JournalEntry` Create
   already uses), `PostingDate`, `Description`, `Status`
   (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed`), optional
   `SourceReferenceType`/`SourceReferenceId` (polymorphic traceability, same convention as `JournalEntry`'s
   own field pair - populated only by this sprint's own Reverse mechanism, pointing back at the original
   Voucher), `WorkflowInstanceId` (nullable, set once Submitted), `JournalEntryId` (nullable, set only once
   `Posted` - the *only* place a Voucher ever touches a balance-affecting object, and even then only by
   reference), `RejectionReason` (nullable, set only on Reject).
2. **`VoucherLine`** (owned entity) - `AccountId`/`DebitAmount`/`CreditAmount`/`CurrencyId`(nullable)/
   `Description`(nullable) - field-for-field identical shape to `JournalEntryLine`, since a Voucher's own
   Lines become a `JournalEntry`'s own Lines unchanged at Post time. Exactly one of Debit/Credit positive per
   Line (never both/neither, `VOUCHER_LINE_MUST_BE_DEBIT_OR_CREDIT`), immutable after Create.
3. **`Create`** requires ≥2 Lines and the whole Voucher balanced (`sum(Debit) == sum(Credit)`,
   `VOUCHER_NOT_BALANCED`) - checked at Create, identical in spirit to `JournalEntry`'s own
   `JOURNAL_ENTRY_NOT_BALANCED` invariant, so a Voucher can never even reach Submit in an unbalanced shape.
   Every Line's `AccountId` is validated for existence/same-Company/`IsPostingAllowed`/`Active`
   (`ACCOUNT_NOT_POSTING_ALLOWED`/`ACCOUNT_NOT_ACTIVE`) by the Application layer's own
   `VoucherLineAccountValidation` - a Voucher-local mirror of `JournalEntryLineAccountValidation`, not a
   reuse of it, since the two features must remain independently evolvable even though their Line shapes
   currently match. `VoucherNumber` uniqueness within the Company is enforced at Create
   (`VOUCHER_NUMBER_ALREADY_EXISTS`) - caller-supplied, mirroring `Account.AccountCode`'s own "unique per
   Company, caller-supplied, immutable" precedent; an auto-numbering sequence per Voucher Type/Fiscal Year is
   a real, deliberately deferred future enhancement (documented gap, not invented here).
4. **`Submit`** (`Draft`→`PendingApproval`) starts a Workflow approval instance via a Finance-local
   `IWorkflowService.StartApprovalAsync("VoucherApproval", "Finance.Voucher", voucher.Id, ...)` - the exact
   same decoupled, HTTP-to-Workflow's-own-REST-API pattern Purchase Order/Sales Order/Supplier Quotation
   already use (a Finance-local copy of the port/adapter pair per the platform's own "no shared library, one
   local copy per module" convention - Inventory's own copy already set the "name the HttpClient
   `{Module}.IWorkflowService`" precedent this sprint reuses to avoid `AddHttpClient<TClient,TImpl>`'s
   type-name-only collision). `AttachWorkflowInstance` records the returned `WorkflowInstanceId` in the same
   handler, one aggregate save per command - identical shape to `SubmitPurchaseOrderCommandHandler`.
5. **The Workflow outcome, never a Finance-specific approve/reject endpoint, is the only path to `Posted`/
   `Rejected`** - `VoucherWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` (filtering
   `TargetModule == "Finance.Voucher"`, looking the Voucher up via `GetByWorkflowInstanceIdAsync`) is, byte
   for byte, `PurchaseOrderWorkflowOutcomeHandler`'s own shape. **On `IsApproved && IsFinal`**, it delegates
   to `VoucherPostingService`, which: (a) builds `JournalEntryLineRequest[]` directly from the Voucher's own
   Lines, (b) calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` - the *exact same* commands a
   manual Journal Entry or an automatic Inventory posting already use, with
   `SourceReferenceType = "Finance.Voucher"`/`SourceReferenceId = voucher.Id` for traceability back to the
   originating document, (c) calls `voucher.Post(journalEntryId, actorId)`, recording the reference. **On
   rejection**, it calls `voucher.Reject(reason, actorId)` directly - no Journal Entry is ever created for a
   rejected Voucher. **This is the architectural enforcement of "Voucher never updates balances directly"**:
   the aggregate's own `Post` method only ever stores a `Guid` reference; every actual balance mutation
   happens inside `PostJournalEntryCommandHandler`'s own `LedgerBalancePostingService` call, a class this
   sprint does not touch.
6. **`Post(journalEntryId, actorId)` accepts two predecessor states** - `PendingApproval` (the normal,
   workflow-approved path above) or `Draft` (the reversal path, Business Rule 7) - both converge on
   `Posted`. This is a deliberate, documented divergence from the platform's usual one-predecessor-state
   transition guard: a reversal Voucher is a system-generated correction of an *already-approved* original,
   so re-routing it through a second approval would be redundant - the exact same reasoning
   `JournalEntry.Reverse` already applies (its own reversal skips approval entirely, because General Ledger
   itself has no approval step to skip).
7. **`Reverse`** (only from `Posted`) - `Voucher.CreateReversal` builds a new Voucher (`Draft`, every Line's
   Debit/Credit swapped, `VoucherNumber = "REV-" + original`, `SourceReferenceType = "Finance.Voucher"`/
   `SourceReferenceId = original.Id`) exactly mirroring `JournalEntry.CreateReversal`'s own shape.
   `ReverseVoucherCommandHandler` then: creates+adds the reversal Voucher, calls the pre-existing
   `ReverseJournalEntryCommand` against the *original's own* `JournalEntryId` (General Ledger's own reversal
   mechanism, completely unchanged), calls `reversal.Post(reversalJournalEntryId, actorId)` (Business Rule 6
   - Draft-predecessor path), then `original.MarkReversed(reversal.Id, actorId)`. The original's own Lines
   and `JournalEntryId` are never mutated or deleted - mirrors "never hard-delete business data" exactly.
8. **Attachment support is frontend-only, no backend dependency** - the Voucher detail page embeds the
   pre-existing, generic `AttachmentPanel.vue` with `entity-type="Finance.Voucher"`, identical to Purchase
   Order's own embed. No new Attachment-side code, no new Finance-side Attachment port - `AttachmentFile` is
   itself entity-agnostic by design (Business Rule confirmed via research: Attachment integration across this
   platform is uniformly frontend-driven against Attachment's own generic REST API).
9. **Company isolation** applied identically to every prior Finance feature - `VoucherCompanyGuard`
   (`EnsureBelongsToCompany`) on every load-by-id path, plus cross-Company `FiscalPeriodId`/Line `AccountId`
   rejection on every command that accepts one as input.

## Constraints

- `VoucherNumber`/`VoucherType`/`FiscalPeriodId` and every Line's `AccountId`/amounts are immutable after
  Create - correcting either is Reverse-and-recreate, never edit-in-place, identical to `JournalEntry`'s own
  precedent.
- Zero change to `JournalEntry`/`PostJournalEntryCommand`/`ReverseJournalEntryCommand`/
  `LedgerBalancePostingService` - this sprint only ever *calls* them, through the same command surface a
  manual UI action already uses.
- Zero new compile-time dependency on Workflow's or Attachment's own Domain/Application/Api projects -
  Workflow integration is HTTP + a shared BuildingBlocks notification (identical to every prior module);
  Attachment integration is frontend-only.
- `docs/standards/module-boundary-standard.md`'s Finance section already lists Voucher under Owns - this
  sprint does not change Finance's own module boundary in any other way (no new "May Read"/"Never Updates"
  entries; Finance still never references `ERP.Modules.Inventory/Purchase/Sales.*`, and now also never
  references `ERP.Modules.Workflow/Attachment.*`).

## Dependencies

- General Ledger's own `JournalEntry`/`FiscalPeriod`/`IAccountRepository` (reused unchanged, same module,
  direct DI - `CreateJournalEntryCommand`/`PostJournalEntryCommand`/`ReverseJournalEntryCommand` called
  as-is).
- Workflow module, via a Finance-local `IWorkflowService`/`HttpWorkflowService` HTTP adapter (own copy, no
  shared library) and the pre-existing, shared `ApprovalOutcomeAnnounced` notification.
- Attachment module, via the frontend only (`AttachmentPanel.vue`, `entity-type="Finance.Voucher"`).
- Audit (`IAuditableCommand` on `CreateVoucherCommand`/`SubmitVoucherCommand`/`ReverseVoucherCommand`).
- Permission module - 4 new `Finance.Voucher.*` permissions (Business Rule below); Workflow's own
  pre-existing `Workflow.Approve`/`Workflow.Reject` gate the actual approve/reject action, exactly as they
  already do for Purchase Order - no new Finance-side approve/reject permission.

## Workflow

```
Voucher: (Create, balanced, Accounts posting-allowed/Active, Period Open) --> Draft
         --Submit (starts Workflow instance)--> PendingApproval
         --Workflow Approved (final)--> Posted (creates+posts a JournalEntry)
         --Workflow Rejected--> Rejected
Posted --Reverse--> Reversed (the new reversal Voucher itself goes Draft --Post (no approval)--> Posted)
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `Finance.Voucher.Create` | Create a Draft Voucher |
| `Finance.Voucher.Read` | Read/search Vouchers |
| `Finance.Voucher.Submit` | Submit a Draft Voucher for approval |
| `Finance.Voucher.Reverse` | Reverse a Posted Voucher |

Approve/Reject are gated by Workflow's own pre-existing `Workflow.Approve`/`Workflow.Reject` policies (no
Finance-specific approve/reject permission - Business Rule 5/Purchase Order precedent).

## Required Data

`Voucher`: `Id`,`TenantId`,`CompanyId`,`VoucherNumber`,`VoucherType`,`FiscalPeriodId`,`PostingDate`,
`Description`,`Status`,`SourceReferenceType`(nullable),`SourceReferenceId`(nullable),`WorkflowInstanceId`
(nullable),`JournalEntryId`(nullable),`RejectionReason`(nullable),audit columns.
`VoucherLine` (owned): `Id`,`AccountId`,`DebitAmount`,`CreditAmount`,`CurrencyId`(nullable),
`Description`(nullable).

## API Candidates

- `POST /api/v1/finance/vouchers` / `GET .../vouchers` / `GET .../vouchers/{id}`
- `POST /api/v1/finance/vouchers/{id}/submit`
- `POST /api/v1/finance/vouchers/{id}/reverse`
- Approve/Reject: `PATCH /api/v1/core/workflow/{workflowInstanceId}/approve|reject` (Workflow's own
  pre-existing endpoint, unchanged - the frontend calls it directly using the Voucher's own
  `workflowInstanceId`, identical to Purchase Order).

## Database Candidates

`finance.Voucher`/`finance.VoucherLine` - same schema as `JournalEntry`/`JournalEntryLine`, same-module FKs
only (`VoucherLine.AccountId`→`Account`, `Voucher.FiscalPeriodId`→`FiscalPeriod`); `Voucher.JournalEntryId`
is a same-module reference stored as a plain `Guid?` (not a DB-level FK, mirroring `JournalEntry`'s own
`SourceReferenceId`'s polymorphic-by-convention, not FK-enforced, precedent - since a `JournalEntryId` here
never needs to be queried backward from `JournalEntry`).

## Acceptance Criteria

- Given a Voucher with unbalanced Lines, when Created, then `VOUCHER_NOT_BALANCED` is thrown.
- Given a Voucher Line referencing an Account with `IsPostingAllowed == false`, when Created, then
  `ACCOUNT_NOT_POSTING_ALLOWED` is thrown.
- Given a second Voucher with the same `VoucherNumber` in the same Company, when Created, then
  `VOUCHER_NUMBER_ALREADY_EXISTS` is thrown.
- Given a Draft Voucher, when Submitted, then `Status == PendingApproval` and `WorkflowInstanceId` is set.
- Given a PendingApproval Voucher, when `ApprovalOutcomeAnnounced(IsApproved: true, IsFinal: true)` is
  published for its own `WorkflowInstanceId`, then `Status == Posted`, `JournalEntryId` is set, and a real,
  Posted `JournalEntry` exists with `SourceReferenceType == "Finance.Voucher"` / `SourceReferenceId ==
  voucher.Id` and Lines matching the Voucher's own Lines exactly, with `LedgerBalance` updated accordingly.
- Given a PendingApproval Voucher, when `ApprovalOutcomeAnnounced(IsApproved: false)` is published, then
  `Status == Rejected`, `RejectionReason` is set, and no `JournalEntry` is ever created.
- Given a Posted Voucher, when Reversed, then a new, separate `Posted` Voucher exists with every Line's
  Debit/Credit swapped, its own `JournalEntryId` pointing at a real reversing `JournalEntry`, and the
  original's own `Status == Reversed` (its own Lines/`JournalEntryId` unchanged).

## Edge Cases

- `ApprovalOutcomeAnnounced` for a `WorkflowInstanceId` matching no known Voucher (e.g. another module's
  instance, or a stale/duplicate event): silent no-op, mirrors `PurchaseOrderWorkflowOutcomeHandler` exactly.
- `ApprovalOutcomeAnnounced(IsApproved: true, IsFinal: false)` (an intermediate approval step in a
  multi-level workflow): silent no-op - only a *final* approval posts.
- Reversing a Voucher whose `FiscalPeriodId` has since been Closed: the reversal posts into the *same*
  Period as the original (mirrors `JournalEntry.Reverse`'s own choice), so `ReverseJournalEntryCommand`'s own
  pre-existing `FISCAL_PERIOD_NOT_OPEN` guard applies unchanged - a real, pre-existing General Ledger
  constraint this sprint does not work around.

## Unit Test

- `VoucherTests`: Create guards (minimum Lines, balance, Line debit-xor-credit); Submit transition;
  AttachWorkflowInstance guard; `Post` accepting both `PendingApproval` and `Draft` predecessors; Reject
  transition and guard; `CreateReversal`/`MarkReversed` transitions and Line-swap correctness.

## Integration Test

- `VoucherRepositoryTests`: round-trip persistence, `VoucherNumber` uniqueness-per-Company.
- `VoucherPermissionTests`: reflection-based, every new permission (4 total).
- `VoucherCompanyGuardTests`: cross-Company isolation.
- `VoucherPipelineEndToEndTests`: full Create→Submit→(`ApprovalOutcomeAnnounced` Approved, final)→Posted
  pipeline, asserting a real `JournalEntry`/`LedgerBalance` were created exactly as a manual entry would;
  Reject path creates no `JournalEntry`; Create→Submit→Approve→Reverse pipeline, asserting the reversal
  Voucher/JournalEntry/LedgerBalance triple.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New `Vouchers/` folder inside the existing `ERP.Modules.Finance.{Domain,Application,Infrastructure,Api}`
projects, sibling to `JournalEntries/`. New `Common/Ports/IWorkflowService.cs` +
`ExternalServices/HttpWorkflowService.cs` in Finance's own Application/Infrastructure projects - a
Finance-local copy, not a reference to Purchase's/Sales'/Inventory's own copies (the established
no-shared-library convention). The shared `ApprovalOutcomeAnnounced` notification is consumed from its
existing home, `ERP.BuildingBlocks.Application.Workflow` - already referenced by nothing in Finance today,
so this sprint adds that one shared-BuildingBlocks reference (still zero reference to
`ERP.Modules.Workflow.*` itself).

## Aggregate shapes

`Voucher` (header) owns `VoucherLine[]` - identical shape to `JournalEntry`/`JournalEntryLine`.

## CQRS shape

Commands: `CreateVoucherCommand`, `SubmitVoucherCommand`, `ReverseVoucherCommand`. Queries:
`GetVoucherByIdQuery`, `SearchVouchersQuery`. `VoucherPostingService` (Application-layer service, not a
command/query itself) orchestrates the two-command `CreateJournalEntryCommand`/`PostJournalEntryCommand`
call from inside `VoucherWorkflowOutcomeHandler` - mirrors `AutomaticPostingResolver`'s own shape exactly,
substituting known Voucher Lines for `PostingRule`-resolved ones.

## Module boundary confirmation

`module-boundary-standard.md`'s "Finance Module" section already lists Voucher under Owns (added at the
General Ledger sprint, ahead of this one). No other line changes. Confirmed via direct grep once
implemented: zero project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Workflow.*` or
`ERP.Modules.Attachment.*` anywhere (both integrations are HTTP/shared-notification and frontend-only,
respectively) - the same "zero project reference" guarantee already holds for
Inventory/Purchase/Sales.

## Integration Points (future sprints, not built now)

- **Auto-numbering** - a per-Voucher-Type, per-Fiscal-Year sequence generator, replacing today's
  caller-supplied `VoucherNumber` (documented gap, Business Rule 3).
- **AR/AP** (Phase 7's own next still-unchecked roadmap lines) will likely become Voucher's own primary
  source-document consumers (a Payment Voucher settling a Supplier Invoice, a Receipt Voucher settling a
  Customer Invoice) - `SourceReferenceType`/`SourceReferenceId` is already shaped to carry that link once
  built, unpopulated by this sprint.
- **Multi-level/parallel approval routing** by Voucher Type or amount threshold - today's single
  `"VoucherApproval"` `documentType` maps to exactly one configured `WorkflowDefinition`; per-Type or
  amount-tiered routing would only require configuring additional `WorkflowDefinition`s and branching the
  `documentType` string passed to `StartApprovalAsync`, no Voucher aggregate change needed.

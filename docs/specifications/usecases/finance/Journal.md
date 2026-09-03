# Journal

## Business Goal

Turn General Ledger's own generic, balanced-entry `JournalEntry` (Create/Post/Reverse, Phase 7's second
sprint) into a **classified** ledger record a Controller can distinguish and report on: every entry now
declares *why* it exists (`JournalEntryType` - General/Adjustment/Opening/Closing, plus the system-only
`Reversal` General Ledger's own `CreateReversal` already produces), and a dedicated **Journal Register**
report lets a Finance Manager list/filter/total entries by Period, date range, Type, Status and Account -
the standard "journal book" view every commercial accounting system exposes, which General Ledger's own
`SearchJournalEntries` (list/detail only, no totals, no Account filter) does not provide. This sprint does
**not** rebuild `JournalEntry`'s own Create/Post/Reverse mechanics, balance invariant, or automatic-posting
pipeline - all of that is General Ledger's own, already-complete work
(`docs/specifications/usecases/finance/GeneralLedger.md`).

## Actors

- **Finance Manager / Controller** - classifies a manual Journal Entry by Type at Create time, runs the
  Journal Register to review/reconcile postings for a period.
- **Finance's own automatic-posting handlers** (`InventoryEventHandlers`, General Ledger's own) - continue
  creating entries exactly as before; an automatic entry's Type defaults to `General` (Business Rule 3).

## Preconditions

- General Ledger (Phase 7's second sprint) is complete - `JournalEntry`/`JournalEntryLine`, `FiscalYear`/
  `FiscalPeriod`, `PostingRule`, `LedgerBalance` all exist and are unchanged by this sprint except for the
  one new column/property described below.

## Business Rules

1. **One new enum, `JournalEntryType`** (`General`/`Adjustment`/`Opening`/`Closing`/`Reversal`), and one new
   property, `JournalEntry.JournalType`, set once at Create and never editable afterward (mirrors
   `FiscalPeriodId`'s own "immutable after Create" precedent) - no new aggregate, no change to `Status`'s own
   independent lifecycle (`Draft`→`Posted`→`Reversed`). Type and Status are orthogonal: a `Closing`-type entry
   still goes through the exact same `Draft`→`Posted` transition as a `General`-type one.
2. **`Reversal` is system-reserved** - `JournalEntry.Create` rejects a caller-supplied
   `JournalType == Reversal` (`JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED`); only `JournalEntry.CreateReversal`
   (General Ledger's own reversal mechanism, unchanged) may produce a `Reversal`-typed entry, assigning it
   internally every time, regardless of the original entry's own Type.
3. **Manual Create defaults to `General`** when the caller omits a Type - matches every automatic posting
   from Finance's own `InventoryEventHandlers`, which never specify one and must keep behaving identically
   post-sprint (zero change to General Ledger's own automatic-posting call sites).
4. **Journal Register** (`GetJournalRegisterQuery`) is a computed read over `JournalEntry`/`JournalEntryLine`
   for one Company, optionally narrowed by `FiscalPeriodId`, a `PostingDate` range (`DateFrom`/`DateTo`),
   `JournalType`, `Status`, and/or `AccountId` (matches if *any* Line on the entry references that Account) -
   returns one row per matching entry (`Id`/`FiscalPeriodId`/`PostingDate`/`Description`/`JournalType`/
   `Status`/`TotalDebit`/`TotalCredit`) plus a footer (`TotalDebit`, `TotalCredit`, `Count`) summed across
   **every** matching entry, not just one page - the one capability `SearchJournalEntries` (paged, no
   Account filter, no totals) does not provide. Never mutates anything; reuses the same `JournalEntry`/
   `JournalEntryLine` tables General Ledger already owns.
5. **No new permission proliferation** - the Journal Register reuses `Finance.JournalEntry.Read` (it is a
   read-only view over the same aggregate `SearchJournalEntries`/`GetJournalEntryById` already gate with that
   permission); `JournalType` on Create is gated by the pre-existing `Finance.JournalEntry.Create`.
6. **No Workflow approval, no new document type this sprint** - Journal Voucher templates, recurring/
   scheduled journals, and attachment support are explicitly deferred (see Architecture Notes,
   "Integration Points") - this sprint is classification + reporting only, keeping scope to what "Journal"
   adds beyond General Ledger's own already-complete posting mechanics.

## Constraints

- `JournalEntry.JournalType` is immutable after Create - correcting a misclassified entry is Reverse-and-
  recreate with the right Type, never edit-in-place (identical rationale to `FiscalPeriodId`/Line `AccountId`
  immutability already established for this aggregate).
- Zero change to `JournalEntry.Post`/`CreateReversal`/`MarkReversed`'s own transition guards or to
  `LedgerBalance` posting logic - this sprint touches only Create's own parameter list/validation and adds a
  read-only query.
- One additive database column (`JournalEntry.JournalType`, `int`, `NOT NULL DEFAULT 0` i.e. `General`) -
  every pre-existing row defaults to `General` with no data loss, mirroring `AddAccountCategory`'s own
  additive-column precedent.

## Dependencies

- General Ledger's own `JournalEntry`/`JournalEntryLine`/`FiscalPeriod` aggregates and
  `IJournalEntryRepository` (reused unchanged).
- Audit (`IAuditableCommand` - already applied to `CreateJournalEntryCommand`, unchanged).
- Permission module - zero new permissions (Business Rule 5).

## Workflow

```
JournalEntry: (Create, JournalType defaults General, Reversal rejected) --> Draft --Post--> Posted --Reverse--> (unchanged; the new reversing entry is always JournalType=Reversal)
```

## Permission Matrix

No new permissions. `Finance.JournalEntry.Create` gates supplying a Type at Create;
`Finance.JournalEntry.Read` gates the Journal Register, identical to `SearchJournalEntries`/
`GetJournalEntryById`.

## Required Data

`JournalEntry` gains one column: `JournalType` (`int`, `NOT NULL DEFAULT 0`). No new table.

## API Candidates

- `POST /api/v1/finance/journal-entries` - request body gains an optional `journalType` field (defaults
  `General` server-side when omitted).
- `GET /api/v1/finance/journal-entries` - gains an optional `journalType` filter (alongside the existing
  `fiscalPeriodId`/`status`).
- `GET /api/v1/finance/journal-entries/register?fiscalPeriodId=&dateFrom=&dateTo=&journalType=&status=&accountId=`
  (new) - the Journal Register: rows + Debit/Credit/Count totals footer.

## Database Candidates

`finance.JournalEntry` gains `JournalType int NOT NULL DEFAULT 0` via an additive migration (no new table,
no new FK).

## Acceptance Criteria

- Given `CreateJournalEntryCommand` with no `JournalType` supplied, when Created, then
  `JournalEntry.JournalType == General`.
- Given `CreateJournalEntryCommand` with `JournalType = Reversal`, when Created, then
  `JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED` is thrown.
- Given a Posted Journal Entry of any `JournalType`, when Reversed, then the new reversing entry's own
  `JournalType == Reversal` regardless of the original's Type.
- Given three Journal Entries in one Fiscal Period with `JournalType` `General`/`Adjustment`/`Closing`
  respectively, when the Journal Register is queried filtered to `JournalType = Adjustment`, then only that
  one entry's row is returned and the footer totals equal that entry's own Debit/Credit.
- Given a Journal Register query filtered by `AccountId`, then only entries with at least one Line
  referencing that Account are returned.
- Given a Journal Register query with no matches, then an empty row list and zero footer totals are
  returned (never an error).

## Edge Cases

- A pre-existing (pre-migration) Journal Entry row has `JournalType = General` (the column default) -
  never null, never requires backfill logic beyond the column default itself.
- A Journal Register date range (`DateFrom`/`DateTo`) with `DateFrom > DateTo`: returns an empty result
  (no rows can satisfy an inverted range), never an error - consistent with this platform's own "documented
  gap, not silently invented" discipline for malformed-but-not-dangerous filter input.
- `AccountId` filter referencing an Account with zero Journal Entry Lines ever posted against it: empty
  result, not an error.

## Unit Test

- `JournalEntryTests`: `Create` defaults `JournalType` to `General` when omitted; `Create` throws
  `JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED` for a caller-supplied `Reversal`; `CreateReversal` always produces
  `JournalType == Reversal` regardless of the original entry's own Type (parameterized across
  General/Adjustment/Opening/Closing).

## Integration Test

- `JournalEntryRepositoryTests`: round-trip persistence of the new `JournalType` column.
- `JournalRegisterQueryTests` (new): filter correctness (Period/date range/Type/Status/Account), footer
  totals correctness across multiple entries, empty-result cases (Edge Cases above).
- `GeneralLedgerPermissionTests`: extended with the new Register endpoint asserting it is gated by the
  pre-existing `Finance.JournalEntry.Read` policy (Business Rule 5 - no new permission to reflect over).

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

No new project folder - `JournalEntryType` lives alongside `JournalEntryStatus` in the existing
`ERP.Modules.Finance.Domain.JournalEntries` namespace. The Journal Register query lives in the existing
`ERP.Modules.Finance.Application.JournalEntries.Queries` namespace, sibling to `SearchJournalEntries`.

## Aggregate shapes

No new aggregate. `JournalEntry` gains one scalar property (`JournalType`), same pattern as any other
aggregate's own single-column additive change (`AddAccountCategory`'s own precedent).

## CQRS shape

`CreateJournalEntryCommand` gains one optional parameter (`JournalEntryType? JournalType`). New
`GetJournalRegisterQuery` (Application) / `IJournalRegisterReadStore` (Infrastructure) - a second
read-model over the same `JournalEntry`/`JournalEntryLine` tables `SearchJournalEntries` already reads,
distinguished by returning aggregate totals instead of a page.

## Module boundary confirmation

No change to `module-boundary-standard.md` - no new aggregate, no new cross-module surface.

## Integration Points (future sprints, not built now)

- **Journal Voucher templates / recurring journals** (e.g. a monthly accrual template that generates a new
  Draft `JournalEntry` on demand) - a natural next layer on top of this sprint's classification, deferred to
  keep this sprint to classification + reporting only.
- **Attachment support** on a Journal Entry (supporting a scanned voucher/backup document) - Phase 3.5's
  Attachment Foundation already exists platform-wide; wiring it to `JournalEntry` is a small, separate,
  future addition once a concrete need is prioritized.
- **Voucher** (Phase 7's own next still-unchecked roadmap line) is a distinct, still-future feature - a
  structured, approval-routable document type (Payment/Receipt/Contra Voucher) that will itself post through
  `CreateJournalEntryCommand`, the same way General Ledger's own automatic postings already do. Not
  conflated with this sprint's plain `JournalType` classification.

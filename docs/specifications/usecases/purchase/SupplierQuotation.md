# Use Case Specification

Version: 1.0

Module: Purchase

UseCase: Supplier Quotation

Priority: High

Type: Transactional Document + Read-Side Comparison

Aggregate Roots:

SupplierQuotation

---

# Business Goal

Let a Purchase Officer record a specific Supplier's response to an RFQ - price, discount, tax, currency,
delivery lead time, validity, Incoterms, and payment terms - as a first-class, auditable document, then
compare multiple Suppliers' quotations against the same RFQ side by side and receive a computed, non-binding
recommendation of which Supplier looks best under a transparent, configurable weighting - never an automatic
selection.

A Supplier Quotation is the system's own record of what a Supplier offered, not the Supplier's own portal
submission. Exactly like RFQ's own Supplier Invitation, the actual channel a Supplier used to respond (email,
phone, a future external portal) is outside this system; the Purchase Officer transcribes the offer into a
Supplier Quotation. Its own scope stops at "Accepted, ready for a Purchase Order to be raised from it" -
actually raising that Purchase Order is a separate, future aggregate, out of scope here.

---

# Actors

Purchase Officer (creates, revises, submits, cancels; runs comparisons)

Purchase Manager (same permissions unless Role/Permission configuration narrows them - Supplier Quotation
defines no manager-only action of its own; Accept/Reject is mediated by Workflow, exactly like Quotation)

Supplier (external; the real-world source of the data captured - has no direct system access in this phase)

System (raises domain events consumed by Notification; lazily expires stale quotations)

API Integration

---

# Preconditions

User authenticated.

User belongs to Company.

User has the relevant `Purchase.SupplierQuotation.*` permission.

The referenced Rfq exists, belongs to the same Company, and the target Supplier is one of its invited
Suppliers (`RfqSupplierInvitation`).

---

# Input (Create)

Company

RfqId (must reference an existing Rfq; the Supplier below must be among its `Suppliers`)

SupplierId (must be one of the referenced Rfq's invited Suppliers)

CurrencyId, ExchangeRate (frozen at entry time, exactly like `Quotation.ExchangeRate` - never recomputed
later)

ValidUntil (the date this offer is valid through - must be in the future relative to entry date)

DeliveryLeadTimeDays (integer, days from Purchase Order to delivery - must be >= 0)

Incoterms (free-form string this phase - no Incoterms master-data module exists yet, same category of gap
Purchase Request already accepted for `CostCenter`/`BudgetReference`)

PaymentTerms (free-form string, same reasoning as Incoterms)

Remark (optional)

Lines: one or more (ProductId, Quantity, UnitPrice, DiscountPercentage, TaxProfileId) tuples - **hand-entered
by the Purchase Officer from the Supplier's real offer**, unlike RFQ's own lines which are derived
automatically. Every ProductId must appear on the referenced Rfq's own `Lines` (the Supplier is quoting
against what was actually requested, not an arbitrary product) - Quantity may differ from the RFQ's
requested quantity (a Supplier may only be able to (or choose to) offer a partial quantity), which is a
legitimate, expected scenario, not an error.

---

# Business Rules

## Numbering

`Code` is generated in-module, exactly like RFQ's own numbering correction (`ISupplierQuotationNumberGenerator`
backed by a company-scoped sequence table) - no Document Number module exists (see RFQ.md's own "RFQ
Numbering" correction; the same finding applies here and is not re-litigated per feature).

## Sourcing from RFQ and Supplier

The referenced Rfq must exist and belong to the same Company. The referenced SupplierId must be present
among the Rfq's own `Suppliers` (`RfqSupplierInvitation.SupplierId`) - a Supplier Quotation cannot be
recorded against a Supplier that was never invited to that RFQ. Unlike RFQ's own sourcing rule (which
requires the source Purchase Request to be Approved), the RFQ itself is **not** required to be in any
particular Status to accept a Supplier Quotation against it (a Sent, Closed, or even Expired/Cancelled RFQ
may still have a late-arriving quotation recorded - the RFQ's own lifecycle and a Supplier Quotation's
lifecycle are independent facts). One RFQ may have many Supplier Quotations (one, typically, per invited
Supplier, but nothing prevents more than one non-superseded quotation per Supplier existing as distinct
records if the business chooses to model them that way - no uniqueness constraint on (RfqId, SupplierId) is
imposed, since a Revision already provides the "supersede the old one" mechanism, and forcing uniqueness would
prevent legitimately re-recording an old, terminal (Rejected/Expired/Cancelled) quotation as a fresh Draft
without going through Revision).

## Lines

A Supplier Quotation requires at least one line at Create. Every line's ProductId must be present among the
referenced Rfq's own Lines' ProductIds - rejected otherwise (`SUPPLIER_QUOTATION_PRODUCT_NOT_ON_RFQ`).
Products cannot repeat within one Supplier Quotation (mirrors `Quotation`'s/`PurchaseRequest`'s own
duplicate-product guard). Quantity must be greater than zero; UnitPrice cannot be negative; Discount
Percentage must be between 0 and 100 inclusive. Line pricing follows the platform's existing fixed order
(Price → Discount → Tax → Total, mirroring `QuotationLine`'s own documented order, with Promotion omitted -
Purchase has no promotion concept): `LineTotal = Quantity * UnitPrice * (1 - DiscountPercentage/100)`, tax is
resolved separately at comparison/read time via `TaxProfileId` (frozen reference, not a frozen amount - the
rate is looked up as-of the comparison date, exactly like Sales' own `ITaxProfileService.GetRateAsOfAsync`
pattern), never baked into `LineTotal` itself.

## Currency and Tax

`CurrencyId`/`ExchangeRate` are validated (`Exists`, `IsActive`) once at Create/Revision and frozen on the
aggregate - never revalidated or recomputed afterward, exactly like `Quotation.ExchangeRate`. `TaxProfileId`
per line is validated the same way (`Exists`, `IsActive`) if provided; a line may omit `TaxProfileId` (some
products/jurisdictions may be tax-exempt), mirroring `QuotationLine.TaxProfileId`'s own nullability.

## Status Lifecycle

```
Draft -> Submitted -> Accepted
                    -> Rejected
Draft/Submitted/Accepted -> Expired (lazy, ValidUntil passed)
Draft/Submitted -> Cancelled
```

- **Draft**: being assembled - lines/header editable.
- **Submitted**: Purchase Officer has finished entering the Supplier's offer and starts an internal review.
  Mirrors `Quotation.Submit()` exactly: starts a Workflow approval instance
  (`IWorkflowService.StartApprovalAsync("SupplierQuotationApproval", "Purchase.SupplierQuotation", ...)`,
  configuration key `Workflow:Definitions:SupplierQuotationApproval`), stores the returned
  `WorkflowInstanceId`. Immutable from here except for Cancel and the terminal transitions below.
- **Accepted**/**Rejected**: applied exclusively by `SupplierQuotationWorkflowOutcomeHandler` reacting to
  the Workflow module's `ApprovalOutcomeAnnounced` notification - there is no direct Accept/Reject API
  endpoint, identical to `PurchaseRequest.Approve()`/`Reject()` and `Quotation.Approve()`/`Reject()`'s own
  precedent. A non-final intermediate approval-level notification is ignored, exactly like both precedents.
- **Expired**: lazy, no background sweep in this pass (same accepted simplification as RFQ's own
  `ApplyExpirationIfDue`) - a Draft, Submitted, or Accepted quotation whose `ValidUntil` has passed is
  transitioned to Expired the moment any command next targets it, and is projected as Expired on read paths
  without mutating anything in between. Rejected/Cancelled quotations never expire (already terminal, and an
  already-rejected offer expiring makes no business sense).
- **Cancelled**: available from Draft or Submitted only (mirrors RFQ's own Cancel-from-Draft/Sent rule) -
  once Accepted or Rejected, the decision has been made and Cancel no longer applies; a wrong Accepted
  decision is corrected via a Revision instead (see below), not by cancelling a decided document.

## Revision

Mirrors RFQ's own Revision mechanism exactly (see `docs/specifications/usecases/purchase/RFQ.md`'s
"Revision" section, same reasoning, adapted for a Supplier's own re-quote instead of a Purchase Officer's
RFQ edit): a Supplier Quotation that is Submitted, Accepted, Rejected, or Expired (anything past Draft) can
be revised when the Supplier sends updated pricing/terms. Revising creates a **new** `SupplierQuotation`
aggregate sharing the same `Code` root with a `-R{n}` suffix, linked via `PreviousSupplierQuotationId`,
starting Draft, pre-populated with the previous version's lines/header (all then freely editable, since the
new version starts Draft). The previous version is automatically moved to Cancelled the instant its Revision
is created (Application-layer orchestration, not a Domain "copy constructor" - loads the previous aggregate,
marks it superseded, replays its data through the ordinary `Create`/`AddLine` methods on the new one,
identical in shape to `ReviseRfqCommandHandler`). Revising a Draft quotation is rejected (the Purchase
Officer simply keeps editing the Draft). A fresh `ValidUntil` is required on Revision, not copied forward,
for the same reason RFQ's own Revision requires a fresh `NewExpirationDate` - a superseded quotation may
already be past its old validity date.

## Comparison / Scoring

Comparison operates over every non-Cancelled Supplier Quotation referencing the same `RfqId` (Cancelled
quotations are excluded - a withdrawn/superseded offer is not a real candidate; Expired quotations remain
**included** but flagged, since a Purchase Officer may still want to see how an expired offer would have
compared, e.g. to negotiate an extension - they are simply never the computed Recommended Supplier).

For each included Supplier Quotation, three raw comparison facts are computed directly from its own data,
never invented:

- **Price**: sum of every line's `LineTotal` plus each line's resolved tax amount (`TaxProfileId`'s
  as-of rate, looked up via `ITaxProfileService.GetRateAsOfAsync`, applied to that line's post-discount
  amount), converted to a single comparison currency via each quotation's own frozen `ExchangeRate` (never
  a live rate - comparing frozen, as-quoted totals is the whole point; a live-rate comparison would
  contradict "frozen at entry time" above).
- **Delivery**: `DeliveryLeadTimeDays` as entered.
- **Lead Time**: identical value to Delivery in this phase (both concepts collapse to the one
  `DeliveryLeadTimeDays` field this system captures - a future phase could split "delivery method/route"
  from "lead time" if that distinction becomes material; not invented here).

**Weighted scoring** is never a single hardcoded formula. `ISupplierQuotationScoringPolicy` (Application
layer port) takes the full set of comparison facts for one RFQs' quotations plus a caller-supplied
`ScoringWeights` (PriceWeight, DeliveryLeadTimeWeight - both `decimal`, caller-specified per comparison
request, defaulting to an equal 0.5/0.5 split when omitted, never hardcoded inside the policy itself) and
returns one 0-100 score per quotation. The shipped `DefaultSupplierQuotationScoringPolicy` normalizes Price
and DeliveryLeadTimeDays each to a 0-100 "closeness to the best value in this comparison set" sub-score
(the cheapest/fastest quotation in the set scores 100 on that axis, others scored proportionally worse -
min-max normalization within the comparison set, not against any global benchmark), then combines them via
the caller's weights: `Score = PriceSubScore * PriceWeight + DeliveryLeadTimeSubScore * DeliveryLeadTimeWeight`.
This is a **pluggable interface**, satisfying "selection policy must support future Rule Engine integration"
- a future `RuleEngineSupplierQuotationScoringPolicy` could implement the same interface, delegating to
`EvaluateRulesQuery` (Category e.g. `"Purchase.SupplierQuotationScoring"`), without any change to the
comparison Query/Handler that calls it.

**Recommended Supplier** is the single highest-scored, non-Expired, non-Cancelled quotation in the comparison
result - a computed suggestion returned alongside the full comparison table, never an automatic decision:
nothing in this feature transitions any quotation's Status based on this recommendation, and Accept/Reject
remain the Purchase Officer's own Workflow-mediated decision regardless of what the comparison recommends
(satisfies "do not hardcode supplier selection"). A tie (two quotations scoring identically to the policy's
own rounding precision) is broken deterministically by earliest `CreatedAt` (the first offer received) -
documented, not silently arbitrary. A comparison set with zero eligible (non-Cancelled) quotations returns an
empty comparison with no Recommended Supplier - not an error.

---

# Constraints

No automatic Purchase Order creation from an Accepted Supplier Quotation - out of scope, a future aggregate.

No live/real-time price re-quoting - a Supplier Quotation is a frozen snapshot of what was offered at entry
time; correcting it goes through Revision, never an in-place edit of a Submitted/Accepted/Rejected/Expired
document.

No supplier-facing submission channel - see "Business Goal" above.

Comparison is a read-only, on-demand computation - no persisted "ComparisonResult" aggregate/table; nothing
about comparison changes any Supplier Quotation's own stored state (CQRS: queries never modify state).

No background Expiration sweep in this pass - same documented, deliberate simplification as RFQ's own.

---

# Dependencies

RFQ (`Rfq` aggregate, `Suppliers` invitation list) - completed 2026-07-15.

Supplier (MasterData.Supplier) - existing.

Product (MasterData.Product) - existing, referenced indirectly via the source Rfq's own lines.

Currency (MasterData.Currency, `GetById`/`GetRateAsOf`) - existing.

Tax (MasterData.Tax, `TaxProfile` `GetById`/`GetRateAsOf`) - existing.

Attachment Foundation (`Purchase.SupplierQuotation` EntityType) - existing (Phase 3.5).

Notification module - existing.

Workflow module - existing; used here (unlike RFQ, which deliberately does not use it) because
Accept/Reject is a decision requiring review, mirroring Purchase Request's/Quotation's own Submit → Workflow
→ Approve/Reject shape exactly.

Audit (`IAuditableCommand`) - existing.

---

# Workflow

Submit starts a real Workflow approval instance exactly like `PurchaseRequest`/`Quotation`'s own Submit.
Accept/Reject are **never** direct API commands - both are applied only by
`SupplierQuotationWorkflowOutcomeHandler` reacting to `ApprovalOutcomeAnnounced`, matching
`PurchaseRequestWorkflowOutcomeHandler`'s exact shape (including ignoring non-final intermediate approval
levels). This is a deliberate difference from RFQ's own choice to skip Workflow entirely: recording a
Supplier's offer is one thing, but *accepting* it is a commitment-adjacent decision worth an internal review
step, exactly the same category of decision Purchase Request's own Approve represents.

---

# Permission Matrix

| Action | Permission |
| --- | --- |
| Create | `Purchase.SupplierQuotation.Create` |
| Read / Search | `Purchase.SupplierQuotation.Read` |
| Submit | `Purchase.SupplierQuotation.Submit` |
| Cancel | `Purchase.SupplierQuotation.Cancel` |
| Revise | `Purchase.SupplierQuotation.Revise` |
| Compare (across quotations of one RFQ) | `Purchase.SupplierQuotation.Read` (comparison is a read
operation over data the caller can already individually read - no separate permission) |

No `Accept`/`Reject` permission - identical reasoning to Purchase Request: that decision is gated by
Workflow's own permission model on its `PATCH /api/v1/core/workflow/{id}/approve|reject` endpoints.

---

# Required Data

`SupplierQuotation`: Id, TenantId, CompanyId, Code, RfqId, SupplierId, PreviousSupplierQuotationId
(nullable), CurrencyId, ExchangeRate, ValidUntil, DeliveryLeadTimeDays, Incoterms, PaymentTerms, Remark,
Status, WorkflowInstanceId (nullable), CreatedAt/By, UpdatedAt/By, DeletedAt/By, RowVersion.

`SupplierQuotationLine` (owned): Id, SupplierQuotationId, ProductId, Quantity, UnitPrice,
DiscountPercentage, TaxProfileId (nullable), LineTotal.

---

# API Candidates

`POST /api/v1/purchase/supplier-quotations` (create)

`POST /api/v1/purchase/supplier-quotations/{id}/submit`

`POST /api/v1/purchase/supplier-quotations/{id}/cancel`

`POST /api/v1/purchase/supplier-quotations/{id}/revise`

`GET /api/v1/purchase/supplier-quotations/{id}`

`GET /api/v1/purchase/supplier-quotations` (search/list, filterable by `rfqId`/`supplierId`/`status`)

`GET /api/v1/purchase/rfqs/{rfqId}/supplier-quotations/comparison?priceWeight=&deliveryLeadTimeWeight=`
(comparison - nested under the owning RFQ's own route prefix since it is fundamentally an RFQ-scoped view,
not a standalone resource)

---

# Database Candidates

`purchase` schema (existing), new tables: `SupplierQuotation`, `SupplierQuotationLine`,
`SupplierQuotationNumberSequence`.

Unique index on `(CompanyId, Code)`. Indexes on `TenantId`, `RfqId`, `SupplierId`, `Status`, `ValidUntil`,
`PreviousSupplierQuotationId`, `WorkflowInstanceId`.

---

# Acceptance Criteria

A Purchase Officer can create a Supplier Quotation against an existing RFQ and one of its invited Suppliers,
with one or more lines whose products all appear on that RFQ; Quantity may legitimately differ from the
RFQ's own requested quantity.

Creating a Supplier Quotation with a line product not present on the referenced RFQ is rejected.

Creating a Supplier Quotation against a Supplier not invited to the referenced RFQ is rejected.

A Purchase Officer can Submit a Draft Supplier Quotation, starting a Workflow approval instance; the
Workflow module's own final Approved/Rejected outcome transitions it to Accepted/Rejected - there is no
direct Accept/Reject endpoint.

A Draft or Submitted Supplier Quotation past its `ValidUntil` is treated as Expired on the next
command/read against it.

A Purchase Officer can Cancel a Draft or Submitted Supplier Quotation, and can Revise a Submitted, Accepted,
Rejected, or Expired one (never a Draft); revising supersedes (Cancels) the prior version and creates a new
Draft linked via `PreviousSupplierQuotationId`, pre-populated with the prior version's lines/header, with a
required fresh `ValidUntil`.

A Purchase Officer can request a comparison across every non-Cancelled Supplier Quotation for one RFQ and
receive, for each: total price (tax-inclusive, converted via its own frozen exchange rate), delivery lead
time, and a weighted 0-100 score computed from caller-supplied (or default 50/50) Price/DeliveryLeadTime
weights, plus one computed Recommended Supplier (the highest-scoring non-Expired, non-Cancelled quotation) -
without any Supplier Quotation's own Status changing as a result of running the comparison.

Every endpoint enforces its documented permission policy (verified by reflection-based permission tests,
mirroring `RfqPermissionTests`' own style).

Supplier Quotation documents (formal quote letters, technical datasheets, pricing sheets) can be
uploaded/downloaded via Attachment Foundation using `EntityType = "Purchase.SupplierQuotation"`.

---

# Edge Cases

Two Supplier Quotations for the same RFQ scoring identically under the weighted formula -> the earlier-
`CreatedAt` one is the deterministic Recommended Supplier, not an arbitrary/unstable pick.

A comparison requested for an RFQ with zero non-Cancelled Supplier Quotations -> empty comparison result, no
Recommended Supplier, not an error.

A comparison requested where every quotation is Expired -> the comparison table still shows them (so the
Purchase Officer can see how they stacked up), but Recommended Supplier is null (an expired offer is never
recommended).

Attempting to create a Supplier Quotation whose Supplier is valid generally but was never invited to the
specific referenced RFQ -> rejected, distinct from "Supplier does not exist at all."

Attempting to Revise a Draft Supplier Quotation -> rejected, same as RFQ's own equivalent guard.

Attempting to Cancel an Accepted or Rejected Supplier Quotation -> rejected; correcting a wrong decision
goes through Revision, not Cancel.

Two Revisions attempted concurrently against the same source Supplier Quotation -> the second fails via the
shared `RowVersion` optimistic-concurrency check, not a bespoke lock.

A Supplier Quotation's currency differs from another quotation being compared in the same set -> both are
converted to one comparison currency via their own frozen exchange rates before scoring - never compared in
their native currencies directly.

---

# Unit Test

`SupplierQuotation` lifecycle guard clauses: Create (requires >=1 line, every ProductId present on the
referenced Rfq snapshot passed in, no duplicate products, quantity/price/discount range checks, `ValidUntil`
in the future), Submit (Draft-only), Cancel (Draft/Submitted-only), Revise (not-Draft-only, correct new Code
suffix, correct `PreviousSupplierQuotationId` linkage, prior version auto-Cancelled), lazy-Expired
transition.

`DefaultSupplierQuotationScoringPolicy`: min-max normalization correctness, weight application, deterministic
tie-break by `CreatedAt`, empty-set and all-Expired edge cases.

---

# Integration Test

`SupplierQuotation` repository round-trip (owned `SupplierQuotationLine` collection, RowVersion concurrency
conflict).

End-to-end: Create (against an Rfq + invited Supplier) -> Submit -> Workflow announces a final Accepted
outcome -> Notification raised.

End-to-end: Submit -> Revise -> prior quotation Cancelled, new quotation Draft with pre-populated
lines/header and correct `PreviousSupplierQuotationId`.

End-to-end: three Supplier Quotations against one RFQ -> comparison query returns correct per-quotation
price/delivery facts and the expected Recommended Supplier under a known weight configuration.

Permission-policy reflection tests for the Supplier Quotation controller (mirroring `RfqPermissionTests`).

Cross-company isolation regression tests (mirroring RFQ's own security-review fix - every load-by-id path
must verify Company ownership before this feature is considered done).

---

# AI Generation

Claude Code must generate

Aggregate (`SupplierQuotation`, owned `SupplierQuotationLine`)

DTOs

CQRS Commands/Queries (including the Comparison query and its pluggable `ISupplierQuotationScoringPolicy`)

Repositories

EF Configuration

Migration

REST API

Swagger

Validation

Permission

Audit

Unit Tests

Integration Tests

Frontend Pages (List/Create/Detail/Comparison, embedding `AttachmentPanel.vue`)

No additional business rule may be invented beyond what is written above.

---

# Architecture Notes

(Solution Architect pass, 2026-07-15 — grounded in `Rfq.cs`/`RfqRepository.cs`/`RfqConfiguration.cs`/
`RfqNumberGenerator.cs` (Purchase's own RFQ precedent), `Quotation.cs`/`QuotationLine.cs`/
`QuotationWorkflowOutcomeHandler.cs` (Sales' Workflow-integrated precedent), `module-boundary-standard.md`,
`database-standard.md`.)

## Project placement

Sibling aggregate inside the existing `ERP.Modules.Purchase.*` projects, under a new `SupplierQuotations`
folder in each, mirroring `Rfqs`'/`PurchaseRequests`' own folder shape.

## Aggregate shape

`SupplierQuotation` (`CompanyOwnedAggregateRoot<Guid>`, `purchase` schema, table `SupplierQuotation`):

| Property | Type | Notes |
| --- | --- | --- |
| `Code` | `string` (max 50) | generated by `ISupplierQuotationNumberGenerator`, unique per `(CompanyId, Code)` |
| `RfqId` | `Guid` | plain reference, same-module/same-schema (not a boundary crossing) |
| `SupplierId` | `Guid` | validated against the Rfq's own invited-Supplier list, not re-validated against Supplier's own existence a second time beyond that (the Rfq's own invitation already proved it existed and was Active at invite time; this feature re-checks membership in the Rfq's invitation list, which is the more specific rule that matters here) |
| `PreviousSupplierQuotationId` | `Guid?` | set only on a Revision's new aggregate |
| `CurrencyId` / `ExchangeRate` | `Guid` / `decimal(18,8)` | frozen at Create/Revision, validated once via `ICurrencyValidationService` |
| `ValidUntil` | `DateOnly` | must be in the future at Create/Revision |
| `DeliveryLeadTimeDays` | `int` | >= 0 |
| `Incoterms` / `PaymentTerms` | `string?` (max 100) | free-form, no owning master-data module yet (same category of gap as Purchase Request's `CostCenter`) |
| `Remark` | `string?` (max 1000) | |
| `Status` | `SupplierQuotationStatus` enum | `Draft=0, Submitted=1, Accepted=2, Rejected=3, Expired=4, Cancelled=5` |
| `WorkflowInstanceId` | `Guid?` | set by `AttachWorkflowInstance`, mirrors `PurchaseRequest`/`Quotation` exactly |
| `Lines` | `IReadOnlyCollection<SupplierQuotationLine>` | owned collection, populated only at Create/Revision-replay |

`SupplierQuotationLine` (owned `Entity<Guid>`): `SupplierQuotationId`, `ProductId`, `Quantity`
(`decimal(18,6)`), `UnitPrice` (`decimal(18,4)`), `DiscountPercentage` (`decimal(5,2)`), `TaxProfileId`
(`Guid?`), `LineTotal` (`decimal(18,4)`, computed at construction exactly like `QuotationLine.LineTotal`).
No `WarehouseId` on this line (unlike `RfqLine`) - a Supplier Quotation quotes a price for a product/quantity,
not a delivery warehouse; that association already lives on the source Rfq/Purchase Request lines and isn't
repeated here.

## Numbering

Same in-module generator pattern as RFQ's own corrected decision (no Document Number module exists):
`ISupplierQuotationNumberGenerator`/`SupplierQuotationNumberGenerator`, a new, separate
`SupplierQuotationNumberSequence` table (its own company-scoped counter, not reusing RFQ's sequence table -
these are two different document series with two different code prefixes, `RFQ-` vs `SQ-`), same
Serializable-isolation increment pattern as `RfqNumberGenerator`.

## Revision — same mechanism as RFQ's

`ReviseSupplierQuotationCommandHandler` mirrors `ReviseRfqCommandHandler` exactly: loads the previous
aggregate, calls `previous.MarkSupersededByRevision(actorId)` (guards not-Draft, always ends Cancelled,
idempotent), computes the new `SQ-###-R{n}` code (a shared `RevisionCodeGenerator` static helper - the exact
same suffix algorithm RFQ already uses, extracted so both features use one copy instead of two identical
implementations; still Application-layer, still Purchase-module-internal, not promoted to a shared library
across modules per module-boundary-standard.md), then calls `Create` and replays the previous version's
lines through the same public `Create` factory parameter list (lines are populate-once-at-Create here too,
matching RFQ's own line-population shape - not a separately mutable `AddLine` command, since nothing in the
business rules calls for adding a line after Create except via a full Revision).

## Workflow integration — mirrors Quotation/PurchaseRequest, not RFQ

Reuses the existing `IWorkflowService` port/`HttpWorkflowService` implementation already registered for
Purchase (no new port needed). `SubmitSupplierQuotationCommandHandler` calls
`StartApprovalAsync("SupplierQuotationApproval", "Purchase.SupplierQuotation", ...)`.
`SupplierQuotationWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>` is the only place
`Accept()`/`Reject()` are invoked, an exact structural copy of `QuotationWorkflowOutcomeHandler`/
`PurchaseRequestWorkflowOutcomeHandler` (target-module filter, non-final-ignored, system actor id).

## Comparison — CQRS shape

`CompareSupplierQuotationsQuery(RfqId, decimal? PriceWeight, decimal? DeliveryLeadTimeWeight)` -> a read
model, not a command; no aggregate is loaded or mutated. Handler: loads every non-Cancelled
`SupplierQuotation` for the `RfqId` via a dedicated read-store method (`ISupplierQuotationSearchReadStore
.GetForComparisonAsync`), resolves each line's tax via `ITaxProfileService.GetRateAsOfAsync` (Application
layer, new Purchase-owned port mirroring Sales' own `ITaxProfileService` exactly), converts each quotation's
total to one comparison currency via its own frozen `ExchangeRate`, then calls
`ISupplierQuotationScoringPolicy.Score(comparisonFacts, weights)` (Application layer port; default
implementation `DefaultSupplierQuotationScoringPolicy` is a pure, stateless, unit-testable class - the
min-max-normalize-then-weight algorithm described in the BA spec's "Comparison / Scoring" section). The
Recommended Supplier is computed by the query handler itself (highest score among non-Expired quotations,
tie-broken by `CreatedAt`), not inside the policy - keeping the policy interface narrowly about "score a set
of facts," reusable unchanged by a future Rule-Engine-backed implementation.

## Module boundary confirmation

- Purchase -> MasterData.Currency: reuses Sales' own pattern, a new Purchase-owned
  `ICurrencyValidationService`/`HttpCurrencyValidationService` copy (per the established no-shared-library
  convention - Purchase does not reference Sales' copy, it has its own).
- Purchase -> MasterData.Tax: new Purchase-owned `ITaxProfileService`/`HttpTaxProfileService` copy, same
  reasoning.
- Purchase -> MasterData.Supplier: reuses the existing `ISupplierValidationService` from RFQ unchanged (no
  new port needed - Supplier Quotation only needs to confirm Supplier membership in the Rfq's own invitation
  list, which is a Purchase-internal check against the already-loaded `Rfq` aggregate, not a second HTTP
  call to Supplier).
- Purchase -> Rfq: same-module/same-schema plain `Guid` read via the existing `IRfqRepository` - not a
  boundary crossing.
- Purchase -> Attachment: HTTP/public API only, `EntityType = "Purchase.SupplierQuotation"` (new reservation,
  not yet proven in Attachment's own test suite ahead of time the way `Purchase.Rfq`/`Purchase.PurchaseOrder`
  were - Attachment's own `[Theory]` cases will need a follow-up addition, or this feature proves the
  contract directly through its own integration tests calling Attachment's real API, consistent with
  "no code change in Attachment required for a new consuming EntityType string").
- Purchase -> Workflow: existing `IWorkflowService` port reused unchanged.
- No cross-aggregate transaction: Create/Submit/etc. is a single `SupplierQuotation` aggregate save;
  Notification/Attachment/Workflow are reached only through their own public APIs/events.

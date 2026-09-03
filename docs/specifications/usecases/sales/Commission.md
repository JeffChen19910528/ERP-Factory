# Use Case Specification

Version: 1.0

Module: Sales

UseCase: Commission

Priority: Medium

Type: Business Configuration + Automated Calculation

Aggregate Roots:

CommissionPlan

CommissionCalculation

---

# Business Goal

Attribute a computed commission amount to the Salesperson of a Sales Order once that order reaches its
terminal Closed status, using an administratively-configured, tiered commission-rate schedule - without
hardcoding any rate or breakpoint in the Sales module.

Commission Plan configuration and Commission Calculation review must both be permission-gated,
auditable, and reuse the Rule Engine module's own rule/versioning mechanism exactly as Customer Pricing
and Promotion already do, rather than rebuilding a third rules engine inside Sales.

Commission's own scope stops at "Approved, ready for Finance to pay" - actual payment posting belongs to
Finance (Phase 7), which does not exist yet.

---

# Actor

Sales Administrator (configures Commission Plans)

Sales Manager (reviews/approves/rejects Commission Calculations)

System (creates Commission Calculations automatically on Sales Order Close)

API Integration

---

# Preconditions

User authenticated.

User belongs to Company.

User has the relevant Sales.CommissionPlan.* / Sales.CommissionCalculation.* permission.

Rule Engine module exists (Rule Engine Foundation, completed 2026-07-12).

A Sales Order exists and has reached Closed status.

---

# Input (CommissionPlan)

Company

Code

Name

Salesperson (opaque Guid, optional) OR Salesperson Category (opaque string, optional) - mutually
exclusive, both absent means "applies to every Salesperson"

Effective From

Effective To

Priority

Rate Tiers (list of From Amount / To Amount / Rate Percentage)

---

# Input (CommissionCalculation)

None directly - CommissionCalculation is never created via a direct API input. It is derived entirely
from a Closed Sales Order (SalesOrderId, SalespersonId, TotalAmount) plus whichever CommissionPlan's
tiers the Rule Engine evaluation resolves.

---

# Business Rules

## Salesperson reference

HR/Employee does not exist yet (Phase 9). SalespersonId is an opaque Guid on both SalesOrder and
CommissionPlan/CommissionCalculation - there is NO existence validation against an Employee record,
identical in spirit to how other modules reference not-yet-built entities elsewhere in this platform
(e.g. Sales referencing Warehouse/Product before those modules matured). This is an explicitly accepted
scope limitation, not an oversight, and must be revisited once Phase 9 (HR) exists.

## CommissionPlan is administrative configuration, not the runtime decision-maker

A CommissionPlan's Activate transition mirrors a RuleDefinition in the Rule Engine module (Category
"Sales.Commission"), exactly as Promotion/CustomerPrice already do:

- Eligibility (SalespersonId or SalespersonCategory) becomes an Equals Condition; no eligibility scoped
  at all becomes a structurally-always-true NotEquals guard (mirrors Promotion's own fallback).
- Each rate tier becomes one RuleAction (ActionType "CommissionTier", TargetField
  "Commission:{Code}:Tier{n}", Value "{From}:{To|OPEN}:{Rate}") on the same RuleDefinition, rather than
  Promotion's single opaque action, because a Plan's tiered breakpoints are a list, not one scalar. This
  is the one structural difference from Promotion/CustomerPrice's HTTP contract shape - documented here
  and in ICommissionRuleEngineService's own doc comment.
- Priority/Version/CreateNewVersion are reused from Rule Engine exactly like Promotion - Sales never
  rebuilds "only one Active version wins" itself.

## Tier validation

At least one tier is required. Tiers must be contiguous when sorted by From Amount (each tier's From
Amount must equal the previous tier's To Amount) with no gaps or overlaps. Only the last tier may be
open-ended (To Amount null/blank). Every tier's Rate Percentage must be strictly between 0 and 100
(exclusive/inclusive respectively). A Plan cannot be scoped to both a specific SalespersonId and a
SalespersonCategory at once.

## CommissionCalculation creation (event-driven, automatic)

Triggered exclusively by SalesOrderClosedCommissionHandler reacting to the SalesOrderClosed domain event
- mirrors SalesOrderApprovedReservationHandler's own event-subscription pattern exactly. There is
deliberately no direct "Create" API/command for CommissionCalculation.

1. If the closed Sales Order has no SalespersonId at all, no Commission Calculation is created (nothing
   to attribute commission to) - not an error.
2. If a CommissionCalculation already exists for that SalesOrderId, the handler is a no-op (idempotency
   guard against redelivery of the domain event; also enforced by a unique DB index on SalesOrderId).
3. ICommissionResolver asks Rule Engine's EvaluateRulesQuery (Category "Sales.Commission", context built
   from SalespersonId/OrderTotal/ProductCategory/CustomerCategory - the latter two reserved for future
   CommissionPlan eligibility scoping, always empty today) which CommissionPlan (if any) matches.
4. If no CommissionPlan matches, no Commission Calculation is created - the expected "no commission
   earned" case, not an error.
5. If a CommissionPlan matches, its own rate tiers (returned as Rule Engine actions) are used to compute
   a marginal/bracket commission amount over the order's TotalAmount (the portion of TotalAmount within
   each tier's [From, To) range is charged at that tier's own Rate, summed across tiers) - a generic
   algorithm operating on breakpoints/rates that always came from Rule Engine, never hardcoded in Sales.
6. A CommissionCalculation is created in Pending status, snapshotting OrderTotal and the resolved
   CommissionPlanId/ComputedAmount.

## CommissionCalculation lifecycle (independent of the Sales Order)

Pending -> Approved -> Settled (Finance has paid it - a record-keeping marker only; Commission itself
never posts a payment) or Rejected (pre-approval, sales-manager decision) or Voided (administrative
override, e.g. the source order was later cancelled/returned - available from Pending or Approved, never
from Settled).

Approve/Reject/Settle/Void are direct, permission-gated commands (Sales.CommissionCalculation.Approve/
Reject/Settle/Void), NOT full Workflow-module integration. Rationale: a single sales-manager reviewing
one already-computed fact has no branching/parallel/sequential approval chain to model (contrast with
Quotation/SalesReturn/InvoiceRequest, which route through multi-level/parallel SalesOrderApproval-style
chains) - see Sales/README.md's Commission section for the full write-up of this decision.

---

# Constraints

SalespersonId/SalespersonCategory carry no referential integrity to an Employee table - HR does not
exist (Phase 9). Accepted limitation.

CommissionPlan eligibility is scoped to SalespersonId/SalespersonCategory only in this phase; the
evaluation context reserves ProductCategory/CustomerCategory keys for future extension without a
breaking change.

A CommissionCalculation is a fact, not an editable document - there is no Update command; correcting a
wrong computation goes through Reject (pre-approval) or Void (post-approval), never an edit.

Settlement/payment posting is out of scope - Finance (Phase 7) does not exist yet. Settle is a
record-keeping marker only.

---

# Dependencies

Rule Engine Foundation (RuleDefinition, EvaluateRulesQuery, CreateNewVersion) - completed 2026-07-12.

SalesOrder.SalespersonId - already present on the SalesOrder aggregate (added prior to this feature;
verified, not newly introduced by Commission - see CHANGELOG.md).

SalesOrder.Close() / SalesOrderClosed domain event - already present.

---

# Risk

A CommissionPlan misconfigured with overlapping/gapped tiers could silently miscompute commission -
mitigated by CommissionPlan.Create/Update's own tier-contiguity validation rejecting the record before it
can ever be activated.

Multiple Active CommissionPlans matching the same Salesperson could double-count commission if not
resolved deterministically - mitigated by DefaultCommissionResolver only ever using the single
highest-priority matching Plan's own tiers (Rule Engine's Priority-ascending merged action order), never
blending tiers across Plans.

At-least-once domain event delivery could create duplicate Commission Calculations for one order -
mitigated by both an application-level idempotency check (GetBySalesOrderIdAsync) and a unique database
index on CommissionCalculation.SalesOrderId.

---

# Acceptance Criteria

A Sales Administrator can create, update (Draft only), activate, deactivate, expire, archive, and version
a CommissionPlan; Activate mirrors/versions a RuleDefinition in Rule Engine exactly as Promotion does.

Closing a Sales Order with a SalespersonId and at least one matching Active CommissionPlan automatically
produces exactly one Pending CommissionCalculation with the correct ComputedAmount.

Closing a Sales Order with no SalespersonId, or with no matching CommissionPlan, produces no Commission
Calculation and raises no error.

A Sales Manager can Approve or Reject a Pending CommissionCalculation, Settle an Approved one, and Void a
Pending or Approved one, each permission-gated and audited.

Every endpoint enforces its documented permission policy (verified by reflection-based permission tests,
mirroring PromotionPermissionTests' own style).

---

# Edge Cases

Sales Order closed with SalespersonId but zero matching CommissionPlans -> no Commission Calculation
(not an error).

Sales Order TotalAmount of exactly zero -> ComputedAmount of zero if a Plan matches (still creates a
Pending record - a zero-value commission is still a fact worth recording/auditing).

Two Active CommissionPlans both eligible for the same Salesperson (e.g. one scoped to the individual, one
to their category) -> the higher-priority (lower Priority number) Plan's own tiers are used exclusively;
the lower-priority Plan's tiers are never blended in.

CommissionCalculation approved, then the source Sales Order is later cancelled/returned by an unrelated
process -> handled by an administrator calling Void with a reason; Commission does not automatically
react to downstream Sales Order changes after Close in this phase (documented limitation - a future phase
could add a SalesOrderCancelled-after-Close reaction, out of scope today since SalesOrder.Cancel already
excludes Closed orders).

CommissionPlan tiers edited after activation -> must go through CreateNewCommissionPlanVersionCommand
(Draft copy, Version + 1) then Activate again; there is no in-place edit of an Active Plan's tiers,
identical to Promotion/CustomerPrice.

---

# Unit Test

CommissionPlan lifecycle (Create/Update/Activate/Deactivate/Expire/Archive/CreateNewVersion) and tier
validation (contiguity, open-ended-last-tier-only, rate range, eligibility conflict).

CommissionCalculation lifecycle (Create validation, Approve/Reject/Settle/Void transitions and guards).

ActivateCommissionPlanCommandHandler's three activation paths (new Code, new Version, re-activation).

DefaultCommissionResolver's short-circuit, winning-Plan regrouping, and marginal bracket-amount math.

SalesOrderClosedCommissionHandler's four cases (creates, no Salesperson, no matching Plan, idempotent
re-delivery) - driven through a real SalesOrder Create/AddLine/Submit/Approve/Close sequence.

---

# Integration Test

CommissionPlan/CommissionCalculation repository round-trips (including tier CSV round-trip) and
optimistic-concurrency conflict detection.

Permission-policy reflection tests for both controllers.

---

# AI Generation

Claude Code must generate

Aggregates (CommissionPlan, CommissionCalculation)

DTOs

CQRS Commands/Queries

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

Frontend Pages (List/Create/Detail)

No additional business rule may be invented beyond what is written above.

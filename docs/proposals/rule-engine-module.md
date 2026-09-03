# Proposal: Rule Engine Module

Status: **Awaiting decision** — blocks Sales Phase 3's Promotion module.

## Why this is blocking, not a normal next-feature judgment call

Continuing Sales Phase 3 in ROADMAP.md's listed order (Quotation → Sales Order → Shipment →
Sales Return → **Promotion** → ...) would be the next step. But `docs/rules/sales/discount.rule.md`
— the only spec touching Promotion at all — declares itself `Engine: Rule Engine` and its own
"AI Generation Rules" section states, verbatim:

> Business modules must call Rule Engine.
> Business modules must never hardcode discount policy.
> Rule evaluation must occur at runtime.
> **This rule overrides all hardcoded implementations.**

No Rule Engine module exists anywhere in `docs/product/MODULES.md` or `docs/product/ROADMAP.md`, in
any phase — Core Platform, Sales, Purchase, Inventory, Finance, or otherwise. `docs/standards/
definition-of-done.md` and `docs/standards/testing-standard.md` both list "Rule Engine" as a generic,
cross-cutting Definition-of-Done category (alongside Workflow, Metadata, Permission) — the same way
those docs treat Workflow, which *is* a real Core module (built in Phase 1). This strongly implies Rule
Engine was always meant to be comparable Core infrastructure, simply never added to the roadmap
explicitly.

The existing `IDiscountPolicyEvaluator`/`DefaultDiscountPolicyEvaluator` (built for Sales Order) is
already documented as a deliberate, swappable stand-in for exactly this gap — its own doc comment says
it exists "so a real Rule Engine module can later replace it without touching
`CreateSalesOrderCommandHandler`." Promotion is the first feature where that stand-in is no longer
enough: `discount.rule.md`'s Rule 007 requires a `Promotion` input/priority-slot
(`Manual Override → Promotion → Customer Level → Customer Type → Company Policy → System Default`)
that has no aggregate or evaluation mechanism behind it at all today.

Building a second, Promotion-specific hardcoded stand-in would repeat the same shortcut twice in a row
on the one rule document that explicitly forbids hardcoding — worth stopping for a decision rather than
compounding.

## Recommended placement

**Core Platform**, alongside Workflow/Permission/Notification/Audit — not a Sales sub-feature. Every
module that will eventually need conditional business policy (Sales' discount ceilings and Promotion
today; Purchase approval routing, Inventory allocation policy, Finance approval thresholds later) would
consume it the same way they already consume Workflow: an HTTP call to the Rule Engine's own public
API, never a direct repository/DbContext reference (`docs/standards/module-boundary-standard.md`).

Suggested module-boundary-standard.md entry (new "Rule Engine Module" section, Core):

```
Owns
  RuleSet
  Rule
  RuleVersion
  DecisionTable (deferred to a later pass, see Recommended MVP Scope)

Exposes
  Rule Evaluation (given a RuleSet key + a flat input bag, returns Outputs + which Rule fired)
  Rule Administration (Create/Update/Disable/Enable/Publish/Rollback/Clone/Version)

May Read
  Permission (who may administer rules)

Never Updates
  Any other module's own aggregates - a rule evaluation returns a decision, it does not mutate state
  in the calling module.
```

## Recommended MVP scope (not the full spec in one pass)

`discount.rule.md`'s full "Rule Engine Requirements" section (AND/OR/NOT/IN/BETWEEN/formula/nested
rule/Decision Table) plus Simulation (What-If/Historical Replay/Rule Comparison/Impact Analysis) plus a
full Administration UI is a large, multi-feature undertaking in its own right — larger than any single
Sales feature built so far in this platform. Building it all before Promotion can proceed would stall
Sales Phase 3 for a long time. Recommend splitting it the same way Sales Order Approval's own
`IApprovalChainResolver` was explicitly scoped down from a "real Rule Engine" on first pass:

**MVP (unblocks Promotion):**
- `Rule` aggregate: `RuleSetKey` (e.g. `"Sales.Discount"`), `Priority`, a structured condition (field,
  operator, value — AND/OR/NOT/IN/BETWEEN/GT/LT only, no formula/nested-rule/Decision-Table yet), a
  structured outcome (key/value pairs, e.g. `PromotionDiscount = 15`), `EffectiveDate`/`ExpireDate`,
  version metadata (`Version`, `CreatedBy`/`CreatedAt`, `ApprovedBy`/`ApprovedAt`) — "Rule changes never
  overwrite history" satisfied by versioning rows, not mutating them.
- `IRuleEvaluationService`: given a `RuleSetKey` and an input bag, evaluates every enabled, currently-
  effective Rule in that set ordered by Priority, returns the first (or all, for stacking) matching
  outcome(s) plus which Rule fired — satisfies "Audit Record" (Rule Applied) without a separate audit
  subsystem, by reusing the existing cross-module `AuditEntryRequested` contract from Phase 1.
- REST API: Create/Update/Disable/Enable/GetById/Search, `Sales.RuleEngine.*`-style permissions (or
  `RuleEngine.*` — a naming decision for whoever approves this).
- Sales' `DefaultDiscountPolicyEvaluator` is retired; Sales Order/Promotion call
  `IRuleEvaluationService` against a `"Sales.Discount"` RuleSet seeded with the exact Rule 001-007
  ceilings/stacking already implemented in code today, so behavior does not regress.

**Explicitly deferred to a later pass (each is its own feature-sized effort):**
- Decision Tables, Formula expressions, Nested Rules.
- Simulation (What-If/Historical Replay/Rule Comparison/Impact Analysis).
- A dedicated Administration UI (rules manageable via the REST API only, same as every other module's
  current "no admin UI" state).
- Dynamic approval-level routing driven by rule outcomes (already flagged as deferred in Sales Order
  Approval's own README).

## What this unblocks, concretely

Once the MVP above exists, **Promotion** becomes a normal Sales feature: a `SalesPromotion` aggregate
(type, discount value, date range, eligibility) whose Approve/Activate transition registers/enables a
`"Sales.Discount"` Rule row via `IRuleEvaluationService`, and `CreateSalesOrderCommand`/
`SubmitSalesOrderForApprovalCommand` call the same service instead of `DefaultDiscountPolicyEvaluator`
directly — no change to the calling command handlers' shape, exactly as the original stand-in's doc
comment promised.

## Decision needed

1. Approve adding a Rule Engine module to ROADMAP.md (Core Platform), scoped to the MVP above, before
   Sales Phase 3 resumes with Promotion — **or**
2. Reject/defer this proposal and pick a different next feature (Customer Pricing or Sales Dashboard/
   Reports were the two unblocked alternatives already surfaced) while Promotion stays explicitly
   deferred, documented the same way Campaign already is.

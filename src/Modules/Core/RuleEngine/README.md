# Rule Engine Module

Owns `RuleDefinition` — a platform/tenant-level configured business rule (conditions + actions) and its
runtime evaluation, per docs/standards/definition-of-done.md's "Rule Engine" completion section (Rule
Integration, Rule Validation, Decision Engine, Runtime Evaluation, Audit, Version Support). This module
is the "Engine: Rule Engine" seam that Sales' `docs/rules/sales/discount.rule.md` already names but that
no module implemented — see `IDiscountPolicyEvaluator`'s doc comment in
`src/Modules/Sales/ERP.Modules.Sales.Application/SalesOrders/Services/`. It does not itself wire into
Sales; it is the foundation another pass will use to replace `DefaultDiscountPolicyEvaluator`.

## Implemented

- **`RuleDefinition`** (Tenant-owned, mirroring Workflow's `WorkflowDefinition` scope — a rule set is a
  tenant-level configuration, not duplicated per Company): `Code`, `Name`, `Category` (free-text grouping
  key other modules query by, e.g. `"Sales.Discount"`), `Description`, `Priority` (lower evaluates
  first), `Version`, `EffectiveFrom`/`EffectiveTo`, and the state machine
  `Draft → Active ↔ Inactive → Archived` exactly like TaxProfile's shape. Owned child collections
  `RuleCondition` (Field/Operator/Value, AND-combined) and `RuleAction` (ActionType/TargetField/Value).
  Only a Draft rule may have its conditions/actions edited. `Activate()` requires at least one condition
  and one action. `CreateNewVersion()` produces a new Draft with the same `Code`, `Version + 1`, copying
  conditions and actions from an Active/Inactive source.
- **"At most one Active version per Code" invariant** enforced at the Application layer
  (`ActivateRuleDefinitionCommandHandler`): before activating, it looks up the current Active version for
  the same `(TenantId, Code)` and deactivates it in the same unit of work — the same check-then-create
  pattern Warehouse uses for "one default warehouse per company" (`SetDefaultWarehouseCommandHandler`).
  The database only enforces uniqueness on `(TenantId, Code, Version)`, since Draft/Inactive/Archived
  versions of the same Code legitimately coexist.
- **`RuleOperator`**: a closed, fixed enum (`Equals`, `NotEquals`, `GreaterThan`, `GreaterThanOrEqual`,
  `LessThan`, `LessThanOrEqual`, `Contains`, `In`) evaluated via a plain switch statement in
  `RuleEvaluationEngine`. There is deliberately no dynamic expression/scripting mechanism — no
  `System.Linq.Dynamic`, no Roslyn scripting, no `eval` — per docs/standards/security-standard.md /
  OWASP. Numeric operators fail closed: a non-numeric context value never matches.
- **`IRuleEvaluationEngine` / `RuleEvaluationEngine`**: pure, deterministic, no I/O. Given the ordered set
  of currently-Active, effective-dated `RuleDefinition`s for a Category and a `Dictionary<string,string>`
  context, evaluates each rule's conditions (AND) and returns matched rules in Priority order plus the
  merged list of actions. Same shape as Sales' `DefaultDiscountPolicyEvaluator`, generalized to whatever
  rules the caller supplies.
- **Application**: Commands `CreateRuleDefinition`, `UpdateRuleDefinition` (Draft only — replaces
  name/category/description/priority/effective dates and the full conditions/actions set),
  `ActivateRuleDefinition`, `DeactivateRuleDefinition`, `ArchiveRuleDefinition`, `CreateNewRuleVersion`.
  Queries: `GetRuleDefinitionById`, `SearchRuleDefinitions` (filter by Category/Status/Code, paginated),
  `EvaluateRules` (Category + context in, matched rules + actions out — the public "Runtime Evaluation"
  cross-module read, mirroring Tax's `GetRateAsOf` / PriceList's `GetPrice`). All mutating commands are
  `IAuditableCommand`, picked up automatically by the shared `AuditBehavior` pipeline like every other module.
- **Infrastructure**: `RuleEngineDbContext` (schema `ruleengine`), owned-collection configurations for
  `RuleCondition`/`RuleAction` (matching TaxProfile's `TaxRate` owned-collection pattern), repository,
  unit of work, `InitialCreate` migration.
- **Api**: `RuleDefinitionsController` (CRUD + activate/deactivate/archive/new-version) and
  `RuleEvaluationController` (`POST /api/v1/core/rule-engine/evaluate`), both permission-gated via
  `RuleEngine.Read/Create/Update/Activate/Deactivate/Archive/Evaluate`.

## Known deviations / deferred items

- **Not wired into Sales.** `DefaultDiscountPolicyEvaluator`/`IDiscountPolicyEvaluator` in the Sales
  module are untouched — replacing the hardcoded discount-ceiling policy with a call to
  `EvaluateRulesQuery` (Category `"Sales.Discount"`) is explicitly future work, not part of this pass.
- **No dynamic approval-level routing.** Actions are opaque `(ActionType, TargetField, Value)` triples
  interpreted by whatever caller consumes `EvaluateRulesQuery`'s result — this module does not itself
  dispatch or apply actions (e.g. it will not call into Workflow to change an approval level). That
  remains the responsibility of the consuming module.
- **Frontend admin pages, Dashboard, Reports not built** — backend-only for this pass, following the same
  precedent as every other recent module-foundation pass in this repository (see CHANGELOG.md).
- **No background re-evaluation / rule-change notification.** Activating a new version does not notify
  or re-run any in-flight business process; consumers must re-query at evaluation time.
- Numeric comparisons parse both sides as `decimal` with `CultureInfo.InvariantCulture`; there is no
  support for date/time-typed conditions yet (a date comparison must be pre-formatted by the caller into
  a numeric or lexicographically-comparable string).

## Self-review (Definition of Done)

- **Rule Integration**: Category is a free-text key any module can query by; not yet consumed by any
  concrete module (see "Not wired into Sales" above) — foundation only, as scoped.
- **Rule Validation**: `Activate()` requires at least one condition and one action; Draft-only editing is
  enforced on every mutation; effective-date range is validated on Create/Update.
- **Decision Engine**: `RuleEvaluationEngine` is the pure decision engine — AND-combined conditions per
  rule, OR-equivalent via multiple rules sharing Category/Priority, deterministic priority ordering.
- **Runtime Evaluation**: `POST /api/v1/core/rule-engine/evaluate` (`EvaluateRulesQuery`), permission
  `RuleEngine.Evaluate`.
- **Audit**: every mutating command is `IAuditableCommand`; one domain event per lifecycle transition
  (`RuleDefinitionCreated/Updated/Activated/Deactivated/Archived/NewVersionCreated`).
- **Version Support**: `Version` + `CreateNewVersion()` + the "at most one Active version per Code"
  invariant, as described above.
- Architecture: Domain has zero infrastructure references; evaluation logic is pure/deterministic with no
  I/O, living in the Application layer alongside the aggregate's repository interface in Domain.
- Database: `ruleengine` schema, unique index on `(TenantId, Code, Version)`, index on
  `(TenantId, Category, Status)` for evaluation lookups. Soft delete via query filter; RowVersion nullable
  at the DB level for the same cross-provider reason documented in other modules (SQLite test provider).
- Security: every endpoint requires `[Authorize(Policy = "RuleEngine.*")]`; verified by a reflection-based
  permission test (`RuleEnginePermissionTests`) that also asserts no action is left ungated.
- Testing: 38 unit tests (full `RuleDefinition` lifecycle including invalid transitions, and
  `RuleEvaluationEngine` covering every operator, AND-combination, priority ordering, effective-date
  filtering, and the no-match case) + 17 integration tests (SQLite-backed repository round-trip including
  owned collections, the "at most one Active version per Code" invariant, and the permission-policy
  reflection tests) = 55 tests, all passing.
- Migration: `InitialCreate` generated (`RuleDefinition`, `RuleCondition`, `RuleAction` tables under the
  `ruleengine` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

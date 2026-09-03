# Sales Module (Phase 3)

Built per `docs/product/ROADMAP.md`'s Phase 3 scope, `docs/specifications/blueprints/SalesBlueprint.md`,
`docs/specifications/usecases/sales/CreateSalesOrder.md` and `docs/knowledge/sales/sales-domain-knowledge.md`.
Unlike Phase 1/2 (one module per aggregate), Sales follows the Identity module's precedent of
**multiple aggregates sharing one set of four projects** (`ERP.Modules.Sales.{Domain,Application,Infrastructure,Api}`),
since all four are small, tightly related, and share the same `sales` database schema.

## What this phase implements

Four aggregates, each `CompanyOwnedAggregateRoot<Guid>` with the same private-ctor + `Create()` factory,
enum `Status` with explicit transitions, owned child line collection, and one DomainEvent per transition
shape established in Phase 2's Customer module:

- **Quotation** (`Domain/Quotations/`) - "not a legal commitment... does not reserve inventory... can
  generate multiple revisions" (sales-domain-knowledge.md). Lifecycle: `Draft -> Submitted -> Approved
  -> Converted`, or `Rejected`/`Cancelled`/`Expired`. `ConvertQuotationToSalesOrder` copies the header
  and lines into a brand-new SalesOrder (two aggregates, two saves in one handler - not a distributed
  transaction, since both live in the same module/DbContext).
- **SalesOrder** (`Domain/SalesOrders/`) - the flagship, built directly against
  `CreateSalesOrder.md`'s Business Rules (Customer must be Active, Product must be Active + Saleable,
  Products cannot repeat, Delivery Date >= Order Date, Quantity > 0, Price >= 0, Discount 0-100).
  Lifecycle: `Draft -> PendingApproval -> Approved -> Closed`, or `Rejected`/`Cancelled`.
- **ShipmentRequest** (`Domain/ShipmentRequests/`) - Sales owns the *request*; "Inventory owns
  Reservation" (SalesBlueprint.md). Lifecycle stops at `Confirmed` - there is no Picking/Packed/Shipped
  state because that belongs to the Inventory module's own execution, which does not exist yet.
- **SalesReturn** (`Domain/SalesReturns/`) - Sales owns the Return Request only; "Return never modifies
  shipment directly... Inspection -> Inventory Return -> Credit Note -> Accounting" all belong to
  Inventory/Finance. Lifecycle: `Draft -> Submitted -> Approved`, or `Rejected`/`Cancelled`.

## Feature status (per docs/product/ROADMAP.md's Sales development order)

| # | Feature | Status |
|---|---|---|
| 1 | Quotation | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Workflow/Validation/Tests/Docs |
| 2 | Sales Order | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Metadata/Rule-Engine-stand-in/Audit/Localization/Validation/Tests/Docs |
| 3 | Sales Order Approval | **Complete** - Domain/Application/Infrastructure/Workflow/Metadata/Permission/Api/Frontend/Audit/Tests/Docs (this iteration) - supersedes Sales Order's original simple Workflow-instance integration with a dedicated multi-level/parallel/delegation/escalation-capable aggregate |
| 4 | Inventory Reservation | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Event-driven-integration/Audit/Tests/Docs, in a new dedicated Inventory module (see `src/Modules/Inventory/README.md`) |
| 5 | Shipment | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Event-driven-integration/Audit/Tests/Docs, a new `Shipment` aggregate distinct from the existing `ShipmentRequest` (see the Shipment section below) |
| 6 | Invoice Request | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Workflow-integration/Audit/Tests/Docs (this iteration) - stops at Draft/Submitted/Approved/Rejected/Cancelled; Finance's Accounts Receivable, which will consume an Approved request, does not exist yet (Phase 7) |
| 7 | Sales Return | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Workflow-integration/Event-driven-Inventory-integration/Audit/Tests/Docs - closes the "Workflow/Frontend not yet done" gap left by the earlier backend-only pass |
| 8 | Customer Pricing | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Rule-Engine-integration/Tests/Docs (this iteration) - a `CustomerPrice` aggregate whose Activate/Deactivate/Archive mirror a `RuleDefinition` in the Rule Engine module, which is what actually decides the winning override at Sales Order line-pricing time (see the Customer Pricing section below) |
| 9 | Promotion | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Rule-Engine-integration/Tests/Docs - a `Promotion` aggregate mirroring Customer Pricing's own Rule-Engine-backed design (see the Promotion section below) |
| 10 | Commission | **Complete** - Domain/Application/Infrastructure/Api/Frontend/Permission/Rule-Engine-integration/Event-driven-integration/Tests/Docs (this iteration) - two aggregates (`CommissionPlan`, `CommissionCalculation`); see the Commission section below |

## Quotation - Workflow integration (this iteration)

Quotation is the first Sales feature to actually integrate with the Workflow module built in Phase 1,
closing the "Workflow-engine integration is deferred" gap noted below - for Quotation only; SalesOrder/
ShipmentRequest/SalesReturn still use the simpler direct-command approach until their own turn in the
development order.

- **`SubmitQuotationCommand`** calls `IWorkflowService.StartApprovalAsync("QuotationApproval",
  "Sales.Quotation", quotation.Id)` (`Application/Common/Ports/IWorkflowService.cs`, implemented in
  Infrastructure as `HttpWorkflowService` - an HTTP call to Workflow's own `POST /api/v1/core/workflow`,
  mirroring `ICustomerValidationService`). The returned `WorkflowInstanceId` is attached to the
  Quotation (`Quotation.AttachWorkflowInstance`) so it can be matched later.
- **There is no `Quotation.../approve` or `.../reject` REST endpoint anymore** - `QuotationsController`
  only exposes Create/Search/GetById/Submit/Convert/Cancel. Approval decisions go through Workflow's own
  `PATCH /api/v1/core/workflow/{workflowInstanceId}/approve` / `/reject`, using the `workflowInstanceId`
  field now exposed on `QuotationDto`.
- **New shared contract**: `ERP.BuildingBlocks.Application.Workflow.ApprovalOutcomeAnnounced` - published
  by `ApproveWorkflowInstanceCommandHandler`/`RejectWorkflowInstanceCommandHandler` (Workflow module,
  modified this iteration) after saving, alongside their existing internal `WorkflowInstanceApproved`/
  `WorkflowInstanceRejected` domain events. This lives in the shared BuildingBlocks project (like
  `AuditEntryRequested`/`NotificationRequested`) specifically so Sales - or any future module - can
  subscribe without a compile-time reference to `Workflow.Domain`.
- **`QuotationWorkflowOutcomeHandler`** (`Application/Quotations/EventHandlers/`) subscribes to
  `ApprovalOutcomeAnnounced`, filters on `TargetModule == "Sales.Quotation"`, looks the Quotation up by
  `WorkflowInstanceId` (`IQuotationRepository.GetByWorkflowInstanceIdAsync`), and calls
  `Quotation.Approve()`/`Reject()` itself - this is the *only* place those methods are invoked from. A
  non-final `Approved` outcome (an intermediate level in a multi-level workflow) is ignored; only
  `IsFinal` transitions the document, matching `WorkflowInstance.Approve()`'s own level semantics.
- **Configuration, not hardcoding** (CLAUDE.md's Workflow Rules: "Never hardcode workflows"): which
  `WorkflowDefinitionId` backs the `"QuotationApproval"` document type is read from
  `Workflow:Definitions:QuotationApproval` in `appsettings.json` - currently an empty placeholder. An
  administrator must first create the actual `WorkflowDefinition` via the existing
  `POST /api/v1/core/workflow-definitions` API (built in Phase 1) and put its id in that setting before
  Quotation submission will succeed; until then, `HttpWorkflowService` throws
  `WORKFLOW_DEFINITION_NOT_CONFIGURED`.

## Sales Order - full feature completion (this iteration)

Sales Order now has the same Definition of Done as Quotation, plus its own additional integrations
(PriceList/Tax/Warehouse/Currency, a header-level discount, and a real order-numbering service) that
CreateSalesOrder.md and docs/metadata/document-types/sales-order.metadata.md call for.

**Domain**
- New `Percentage` Value Object (`ERP.SharedKernel.ValueObjects.Percentage`) - the platform's second VO
  after Identity's `Email` - replaces the raw `decimal` used for `SalesOrderLine.DiscountPercentage` and
  the new `SalesOrder.DocumentDiscountPercentage`. Mapped via EF Core's `HasConversion` (not `OwnsOne`),
  so it is still a single plain column - no schema impact beyond the new columns below.
- `SalesOrder.DocumentDiscountPercentage` (header-level discount, "Header Discount: Supported" per
  metadata), `SalesOrder.PriceListId`, `SalesOrder.WorkflowInstanceId`, `SalesOrder.ApplyLineTax()` /
  `SalesOrderLine.ApplyTax()` (populates the previously-always-zero `TaxAmount`), and
  `SalesOrder.AttachWorkflowInstance()` (mirrors Quotation's).
- `TotalAmount` now means something real: `LinesSubtotal * (1 - DocumentDiscount%) + Σ(line.TaxAmount)`
  - previously it was just the sum of line totals.

**Application**
- **PriceList integration** (`SalesPricingService`, implemented inline in the new
  `SalesOrderLineResolver`): a line's `UnitPrice` is now nullable in the input - when omitted, it is
  resolved from the order's `PriceListId` via `IPriceListService.GetPriceAsync` (PriceList module's
  `GET /api/v1/master/price-lists/{id}/price`). An explicit `UnitPrice` is treated as the "Manual Price"
  override metadata.md names (permission enforcement for *that specific* override is not implemented -
  documented below).
- **Tax integration** (`ITaxProfileService`/`HttpTaxProfileService`): once a line's `TaxProfileId` is
  given, the rate is resolved via the Tax module's `GetRateAsOf` (already built in Phase 2) at the
  order's `OrderDate`, and `TaxAmount = LineTotal * rate` is applied through `SalesOrder.ApplyLineTax`.
  This closes the "Tax calculation is deferred" gap - for SalesOrder only; Quotation's `TaxAmount` is
  still always `0` (Quotation was never asked to integrate Tax in this pass).
- **Warehouse/Currency integration** (`IWarehouseValidationService`/`ICurrencyValidationService`):
  `CreateSalesOrderCommand` now validates Warehouse (Exists/Active) and Currency (Exists/Active) via
  their own modules' public APIs, the same HTTP-validation pattern as Customer/Product - closing the gap
  explicitly flagged as deferred in this README before this iteration.
- **Discount Rule Engine stand-in** (`IDiscountPolicyEvaluator`/`DefaultDiscountPolicyEvaluator`,
  `Application/SalesOrders/Services/`): enforces docs/rules/sales/discount.rule.md's ceiling checks -
  Line max 30%, Document max 20%, Combined max 35%, and a Customer-Category-keyed ceiling (Standard 10%,
  VIP 20%). **This is not a real Rule Engine** - none exists anywhere in the platform - it is a plain,
  swappable Application-layer service so a real Rule Engine module can replace it later without
  touching `CreateSalesOrderCommandHandler`. It does not implement dynamic approval-level routing
  (discount.rule.md's "Approval = SalesManager" etc.) - every Sales Order follows the same single
  Workflow definition regardless of discount size; routing the *approval level* by discount/customer/
  amount is a materially bigger feature (dynamic Workflow step assignment) and is explicitly deferred.
- **Order numbering** (`ISalesOrderNumberService`/`SalesOrderNumberService`): generates
  `SO-{YYYY}-{000000}` per metadata's Number Sequence (reset yearly) - `Code` is no longer caller input
  on `CreateSalesOrderCommand` (or on `ConvertQuotationToSalesOrderCommand`, updated to match). Counts
  existing orders for the company/year (via `IgnoreQueryFilters()`, since `Close()` soft-deletes and
  would otherwise let the sequence reuse a number already issued to a Closed order). **Known limitation**:
  count-then-increment is not safe under concurrent order creation in the same company/year without a
  real DB sequence or a retry loop - there is no shared platform-wide NumberSequence module (only Sales'
  own local one), and this has no retry logic. Acceptable for now, flagged for a dedicated hardening pass.
- **`AddSalesOrderLineCommand`** (new) - backs the frontend's Edit page: a Draft order can have lines
  added one at a time after creation, going through the exact same `SalesOrderLineResolver` as
  `CreateSalesOrderCommand` so Create and Edit cannot drift on what "a line" means. There is still no
  line-removal command (documented as deferred, same as before).
- **Workflow integration**: superseded by the dedicated Sales Order Approval feature below (this was
  originally a direct `IWorkflowService`/`ApprovalOutcomeAnnounced` integration identical to
  Quotation's; it has since been replaced by the richer `SalesOrderApproval` aggregate - see "Sales
  Order Approval" for the current design and why).

**Infrastructure**: `SalesOrderConfiguration` maps the two new columns (`PriceListId`,
`DocumentDiscountPercentage` via `HasConversion`). Migration `SalesOrderFeatureComplete` applied (a
later migration, `SalesOrderApprovalFeature`, removed `SalesOrder.WorkflowInstanceId` again - see
below).

**API**: `Sales.Order.*` permission policy prefix now used verbatim
(`Sales.Order.Read`/`Create`/`Update`/`Approve`) per metadata.md's Security section - previously this
controller used a shorter `Sales.*` prefix inconsistent with the metadata spec; corrected here (scoped
to this controller only, not a platform-wide rename). `Search` gained a `status` query filter parameter
(List page's Filter requirement). New `POST /{id}/lines` endpoint for `AddSalesOrderLineCommand`.

**Frontend**: `frontend/src/modules/sales/sales-orders/` - List (search + status filter + server-side
pagination via PrimeVue's `lazy` DataTable), Create, Detail (Submit + links to the Approval Detail page
- see below - + Cancel/Close), and Edit (add lines to a Draft order) pages. New:
`useAuthStore.hasPermission()` decodes the JWT's `permission` claims client-side and gates action
buttons on both Sales Order's and (as a follow-up improvement) Quotation's pages - closing the "no
permission-aware UI" gap noted in Quotation's original frontend README; this is a UX improvement only,
the backend was always the real authority.

**Localization**: `frontend/src/i18n/en.ts` - a flat message-key dictionary (not a full vue-i18n setup,
consistent with "minimal Vue 3 app") used by the Sales Order pages. Establishes where strings should live
for a real i18n library later; Quotation's pages were not retrofitted (out of scope, noted as a
follow-up).

## Sales Order Approval (this iteration)

A dedicated, richer approval feature superseding Sales Order's original simple Workflow-instance-only
integration - see the Workflow Review below for exactly why.

### Domain (`Domain/SalesOrderApprovals/`)

- **`SalesOrderApproval`** - Aggregate Root, one per SalesOrder, `CompanyOwnedAggregateRoot<Guid>`.
  Owns two child collections: **`ApprovalStep`** (StepNumber, Level, ApproverRole, Status,
  AssignedApproverId, DecidedByApproverId, DueAt) and **`ApprovalHistoryEntry`** (immutable,
  append-only: StepNumber, ApproverId, Decision, Reason, DecidedAt, PreviousStatus, NewStatus - exactly
  what this feature's Audit requirement calls for).
- **`SalesOrderApprovalStatus`**: Pending/Approved/Rejected/Recalled. **`ApprovalStepStatus`**:
  Pending/Approved/Rejected/Delegated/Skipped. **`ApprovalDecision`** (the History entry's own kind,
  broader than step status): Approved/Rejected/Delegated/Escalated/TimedOut/Recalled/Resubmitted/Overridden.
- **Multi-level approval**: steps are grouped by `Level`; `RecordDecision` only advances
  `CurrentLevel` once every step at that level is Approved.
- **Parallel approval**: multiple steps sharing the same `Level` form a parallel group - all must
  decide (in any order) before the chain advances. A `Rejected` decision at any step, any level,
  immediately rejects the whole chain (a deliberate simplification over full N-of-M partial-rejection
  semantics).
- **Delegation**: `Delegate(stepNumber, fromApproverId, toApproverId)` reassigns a step's
  `AssignedApproverId` and records history: the step stays actionable, now understood to be acted on by
  the delegate.
- **Escalation** and **Timeout**: `Escalate`/`MarkStepTimedOut` record a history entry only - there is
  no scheduler or organization-hierarchy service anywhere in this platform to trigger these
  automatically or compute "the next level up" (the exact same documented gap as Workflow module's own
  "timeout/escalation processor" from Phase 1); both are manually-triggered today.
- **Re-approval after modification**: `Resubmit(newSteps)` - callable only from Rejected/Recalled -
  rebuilds the step list from a freshly-resolved chain (routing may differ if amount/department changed
  while the order was back in Draft) and resets `CurrentLevel`/`Status`, while **preserving** all prior
  History entries, so the Approval Timeline reads as one continuous story across resubmission cycles.
- **Override**: an administrative bypass (`Sales.Order.Override`) that force-concludes the approval,
  marking every remaining Pending/Delegated step Approved (if approving) and jumping straight to
  Approved/Rejected.

### Application (`Application/SalesOrderApprovals/`)

- **`IApprovalChainResolver`/`DefaultApprovalChainResolver`** (interface in Application, HTTP/config-reading
  implementation in Infrastructure - mirrors `IWorkflowService`): resolves the ordered, leveled step
  list for a Sales Order from `ApprovalChainContext` (CompanyId, DepartmentId, TotalAmount,
  CustomerCategory) - this is the feature's "Metadata: Approval definition must be configurable /
  Approval rules must never be hardcoded" requirement.
  - **Amount Approval**: cumulative tiers from `Sales:Approval:AmountTiers` config (default:
    SalesManager >= 0, Finance >= 10000, CFO >= 50000) - a large order collects every tier below it as a
    sequential level, not just the highest one.
  - **Department Approval** / **Company Approval**: `Sales:Approval:DepartmentApprovalEnabled` (default
    true, only fires when the order has a DepartmentId) and `Sales:Approval:CompanyApprovalEnabled`
    (default false) each add one more step - when both fire, they share the same Level (a concrete,
    working example of Parallel Approval Support, not just a theoretical capability).
  - **Role Approval**: every step is named by a configurable role code string, never a hardcoded enum.
  - **Dynamic Approval Chain**: the combination of the above means different orders genuinely get
    different chains at submission time, computed from that order's own attributes.
- **Commands**: `SubmitSalesOrderForApprovalCommand` (resolves the chain, creates or - if a prior cycle
  was Rejected/Recalled - resubmits the `SalesOrderApproval`, starts a Workflow instance),
  `ApproveSalesOrderCommand`/`RejectSalesOrderCommand` (record a step decision; only once the whole
  chain concludes do these call `SalesOrder.Approve()`/`Reject()` - this aggregate never decides
  approval itself), `RecallSalesOrderCommand`, `DelegateApprovalStepCommand`, `EscalateApprovalStepCommand`,
  `OverrideSalesOrderApprovalCommand`. All implement `IAuditableCommand` - audited automatically by the
  existing Phase 1 `AuditBehavior` pipeline.
- **Queries**: `GetSalesOrderApprovalStatusQuery`, `GetSalesOrderApprovalHistoryQuery` (Approval
  History/Timeline), `SearchPendingApprovalsQuery` (Approval Inbox / Pending Approval List),
  `GetApprovalDashboardQuery` (Pending/Approved/Rejected/Recalled counts, pending total amount, average
  approval turnaround in hours).
- **`ActionableStepResolver`**: when a caller does not supply an explicit `StepNumber`, resolves it only
  if exactly one step is actionable at the current level - a parallel group requires the caller to be
  explicit about which step they are deciding.

### Workflow Review - why `SalesOrderApproval` exists alongside the generic Workflow module

The Phase 1 Workflow module's `WorkflowInstance` models a single linear `CurrentLevel`/`MaxLevel`
counter - it has no concept of parallel groups, delegation, or escalation, and this feature explicitly
requires all three. Rather than either (a) reimplementing approval logic inside Sales in a way that
ignores Workflow entirely, or (b) trying to retrofit Workflow's own engine with these concepts (out of
scope - "implement ONLY the next Sales feature"), this feature:

1. Models `SalesOrderApproval`/`ApprovalStep`/`ApprovalHistoryEntry` deliberately in the same *shape*
   Workflow itself uses (a leveled instance with an append-only history) - it is not a bespoke,
   unrelated concept, it is the same idea with the extra structure Workflow's own model lacks.
2. Still integrates with Workflow for cross-cutting visibility: `SubmitSalesOrderForApprovalCommand`
   calls `IWorkflowService.StartApprovalAsync("SALES_APPROVAL", ...)` exactly as before, and once
   `SalesOrderApproval` concludes, the relevant command handler calls the new `IWorkflowService.ApproveAsync`/
   `RejectAsync` (HTTP calls to Workflow's own `/approve`/`/reject`) to synchronize Workflow's instance
   state - best-effort, logged-not-thrown on failure, since it is a visibility aid, not the source of
   truth. **The linked WorkflowDefinition is expected to be configured single-level (MaxLevel=1)** -
   Workflow's own instance is a single yes/no marker mirroring the final SalesOrderApproval outcome, not
   a second copy of the multi-level logic.
3. `WorkflowInstanceId` moved from `SalesOrder` (Phase 3, previous iteration) to `SalesOrderApproval`
   (this iteration) - it belongs to the approval process, not the order header. The
   `SalesOrderApprovalFeature` migration drops the column from `SalesOrder` and creates it on the new
   aggregate instead.

This means `docs/specifications/workflows/ApprovalWorkflow.md`'s "Business modules... never implement
approval state transitions themselves" is honored at the SalesOrder level (SalesOrder.Approve()/Reject()
are only ever called by the Application layer once SalesOrderApproval concludes) while acknowledging
that the *richer* multi-level/parallel/delegation/escalation logic genuinely needed a home, and
Workflow's own engine cannot yet provide one.

## Inventory Reservation (this iteration)

Feature 4 in the development order. Rather than embedding inventory-ledger mechanics (On-Hand/Available
quantity, Lot/Batch/Serial tracking, FIFO/FEFO allocation) inside Sales itself - which would violate
`module-boundary-standard.md`'s "Sales never updates inventory" - a new, separate **Inventory module**
was scaffolded (`src/Modules/Inventory/`, own README with the full Domain/Application/Infrastructure/
Api/Permission/Consistency/Security self-review). Sales' own side of this integration is small:

- **`SalesOrderApprovedReservationHandler`** (`Application/SalesOrders/EventHandlers/`) reacts to the
  existing `SalesOrderApproved` domain event and publishes the shared
  `ERP.BuildingBlocks.Application.Inventory.InventoryReservationRequested` contract via `IPublisher` -
  the same "publish a shared contract, never a compile-time reference to the other module's Domain"
  pattern as `ApprovalOutcomeAnnounced`/Workflow. This closes the gap the previous iteration's README
  explicitly flagged: `SalesOrderApproved` now genuinely starts the "SalesOrderApproved ->
  InventoryReserveRequested -> InventoryReserved" choreography `sales-domain-knowledge.md` describes.
- **`SalesOrderCancelledReservationHandler`** reacts to `SalesOrderCancelled` and publishes
  `InventoryReservationReleaseRequested` - "Cancelled orders automatically release reservations".
- **"Modified orders trigger reservation recalculation" is N/A**, not deferred - no Sales capability
  exists to modify an Approved (and therefore already-reserved) Sales Order; see Inventory's own README
  for the full reasoning.
- Both handlers are pure `INotificationHandler<DomainEventNotification<...>>` subscribers - no change to
  `SalesOrder.Approve()`/`Cancel()` themselves, and no new public API surface on `SalesOrdersController`.

## Shipment (this iteration)

Feature 5 in the development order - the physical fulfilment of an Approved and Reserved Sales Order.
A **new `Shipment` aggregate** (`Domain/Shipments/`), deliberately separate from the existing
`ShipmentRequest` aggregate: `ShipmentRequest` only records that a shipment was *asked for* and stops
at Confirmed (no Picking/Packing/Shipped states); `Shipment` is the execution itself, created directly
against a Sales Order rather than requiring a `ShipmentRequest` first - this feature's own requirements
name the Sales Order as the sole precondition ("Only approved and reserved Sales Orders may create
Shipment"), not `ShipmentRequest`. Both aggregates now coexist; `ShipmentRequest` is untouched.

### Domain

- **`Shipment`** - `CompanyOwnedAggregateRoot<Guid>`. Header: Code, SalesOrderId, WarehouseId, Status,
  CarrierName/CarrierService/TrackingNumber/ShippingCost (assigned at Ship), ShipDate/
  EstimatedDeliveryDate/ActualDeliveryDate, DeliveryNote, Remark. Owns `ShipmentLine` (SalesOrderLineId/
  ProductId/Quantity) and `ShipmentHistoryEntry` (immutable audit trail: Action/Operator/Warehouse/
  Carrier/TrackingNumber/Status/Reason/Timestamp - exactly what this feature's Audit requirement calls
  for).
- **`ShipmentStatus`**: `Draft -> Picking -> Packing -> ReadyToShip -> Shipped -> Delivered`, or
  `Cancelled` (reachable from every status before Shipped - "Draft Can Cancel... Shipped Cannot Cancel"
  applied at the Shipment level, mirroring SalesOrder's own Cancellation Strategy).
- Transitions map directly onto this feature's Application commands: `GeneratePickList` (Draft ->
  Picking - the pick list is simply the Shipment's own lines, no separate PickList entity),
  `ConfirmPicking` (-> Packing), `ConfirmPacking` (-> ReadyToShip), `Ship` (-> Shipped; assigns Carrier/
  Tracking/Cost/Dates, requires CarrierName and TrackingNumber - the single point that triggers
  Inventory's stock issuance, see below), `ConfirmDelivery` (Shipped -> Delivered; ActualDeliveryDate/
  DeliveryNote), `Cancel` (blocked once Shipped, since nothing before that point has touched real
  stock).
- **Partial/Multiple Shipment**: nothing on the aggregate itself enforces "one shipment per order" -
  several `Shipment`s may reference the same `SalesOrderId`, each covering a subset of lines/quantities.
  `IShipmentRepository.GetBySalesOrderIdAsync` lets the Application layer sum what has already shipped
  per `SalesOrderLineId` across every non-Cancelled Shipment.

### Application

- **`CreateShipmentCommand`**: validates the Sales Order is `Approved` (`SALES_ORDER_NOT_APPROVED`),
  that its Inventory Reservation is `Reserved`/`PartiallyReserved` via the new
  `IInventoryReservationValidationService` port (`SALES_ORDER_NOT_RESERVED` - "Only approved and
  reserved Sales Orders may create Shipment"), that the Warehouse is Exists+Active via the existing
  `IWarehouseValidationService` ("Warehouse Validation"), and that each line's requested quantity,
  combined with everything already shipped elsewhere for the same `SalesOrderLineId`, does not exceed
  what was actually ordered (`SHIPMENT_QUANTITY_EXCEEDS_ORDERED` - Partial/Multiple Shipment support).
- **`GeneratePickListCommand`/`ConfirmPickingCommand`/`ConfirmPackingCommand`/`ConfirmDeliveryCommand`/
  `CancelShipmentCommand`**: thin load/mutate/save handlers, the same shape as every prior feature's
  simple transition commands.
- **`ShipOrderCommand`** - the integration point. After `Shipment.Ship(...)` succeeds, computes whether
  this is the *last* shipment the Sales Order needs (sums shipped quantity per `SalesOrderLineId`
  across every Shipment for the order, including this one, and compares against the order's own line
  quantities), then publishes the new shared `ERP.BuildingBlocks.Application.Inventory.
  InventoryStockIssueRequested` notification via `IPublisher` - `Lines` (this shipment's Product/
  Quantity pairs) and `ReleaseRemainingReservation` (true only if fully covered). Sales never touches
  Inventory's repository/DbContext; this is the same "shared contract, no compile-time cross-module
  Domain reference" pattern as `InventoryReservationRequested`.
- **Queries**: `GetShipmentStatusQuery`, `GetShipmentDetailQuery`, `GetShipmentHistoryQuery`,
  `SearchShipmentsQuery` (status filter + pagination), `GetShipmentDashboardQuery` (Pending Shipment,
  Picking Tasks, Packing Tasks, Today's Shipments, Delayed Shipments, Delivered Orders).

### Inventory integration - how a Shipment actually reduces stock

New Inventory-side mechanics, added specifically to support this feature (documented in full in
`src/Modules/Inventory/README.md`):

- **`StockItem.Issue(quantity, actorId)`** - the one operation that permanently removes stock:
  `OnHandQuantity` and `ReservedQuantity` decrease together, by the same amount ("Shipment shall
  decrease On-Hand Quantity. Shipment shall consume Reserved Quantity."), so `AvailableQuantity` is
  unaffected - the stock left the warehouse, it did not become available again.
- **`ReservationAllocation.FulfilledQuantity`/`InventoryReservation.FulfillAllocation`** - tracks how
  much of an allocation a Shipment has actually issued, distinct from `IsReleased` ("given back to
  available stock unshipped").
- **`InventoryReservation.CompleteFulfillment`** - "Shipment shall automatically release remaining
  reservation when shipment is completed": releases whatever remains unfulfilled and marks the
  reservation `Fulfilled`, called only when `ShipOrderCommand` determines this was the final shipment.
- **`InventoryStockIssueRequestedHandler`** consumes the new `InventoryStockIssueRequested` contract,
  finds the reservation by `SourceModule`/`SourceEntityId` (the same correlation
  `InventoryReservationRequestedHandler` established), issues stock from the backing allocations, and -
  if told this was the final shipment - completes fulfillment.

### Frontend

`frontend/src/modules/sales/shipments/` - Shipment List (status filter + pagination), Shipment Create,
and a Shipment Detail page that combines Shipment Timeline, Shipment Status, Picking Screen, Packing
Screen, Carrier Selection, Tracking Number, and Delivery Confirmation into one page (one action button
per available transition, a "Ship Order" dialog capturing Carrier/Service/Tracking/Cost/Dates in one
form, and a "Confirm Delivery" dialog) - the same "fold conceptually-separate pages into one Detail
view" approach the Inventory Reservation frontend already established. Plus a Shipment Dashboard page
(Pending Shipment/Picking Tasks/Packing Tasks/Today's Shipments/Delayed Shipments/Delivered Orders).

## Sales Return (this iteration)

Closes the gap left by an earlier pass that built only the Sales Return backend (Draft -> Submitted ->
Approved/Rejected/Cancelled) with no Workflow integration and no frontend. This iteration adds exactly
those two things, plus closes the "Inventory Return" step now that the Inventory module exists -
without touching the aggregate's already-correct core lifecycle.

### Domain

- **`SalesReturn`** gained `WarehouseId` (required at creation - where the returned goods physically go
  back to) and `WorkflowInstanceId`/`AttachWorkflowInstance` (identical shape to Quotation's own
  Workflow fields) - Approve/Reject are no longer invoked directly from the API; they are now only
  ever called by `SalesReturnWorkflowOutcomeHandler`, the same restructuring Quotation went through
  when its own Workflow integration was added.
- No change to `SalesReturnStatus` or the Draft/Submit/Approve/Reject/Cancel transition rules
  themselves - those were already correct and did not need Workflow integration to work standalone;
  only *how* Approve/Reject get called changed.

### Application

- **`SubmitSalesReturnCommand`** now starts a Workflow approval instance (`IWorkflowService.
  StartApprovalAsync("SalesReturnApproval", "Sales.SalesReturn", ...)`) exactly like
  `SubmitQuotationCommand` - the resulting `WorkflowInstanceId` is attached so
  `SalesReturnWorkflowOutcomeHandler` can later match the Workflow module's `ApprovalOutcomeAnnounced`
  notification back to this return.
- **`SalesReturnWorkflowOutcomeHandler`** (new, `SalesReturns/EventHandlers/`) - the only place
  `SalesReturn.Approve()`/`Reject()` are called from now; a non-final Approved notification is ignored,
  matching `QuotationWorkflowOutcomeHandler`'s own semantics.
- **`ApproveSalesReturnCommand`/`RejectSalesReturnCommand` were removed** - approval decisions go
  through the Workflow module's own API from here on, the same restructuring `QuotationsController`
  underwent.
- **`CreateSalesReturnCommand`** now validates the Warehouse (Exists/Active) via the existing
  `IWarehouseValidationService` - "Warehouse Validation" - before creating the return.
- **`SalesReturnApprovedInventoryReturnHandler`** (new) - closes the "Inventory Return" step of "Return
  Request -> Inspection -> Inventory Return -> Credit Note -> Accounting"
  (docs/knowledge/sales/sales-domain-knowledge.md's Return Strategy) now that Inventory exists.
  Publishes the new shared `InventoryStockReturnRequested` contract (mirroring
  `InventoryReservationRequested`/`InventoryStockIssueRequested`) off the existing
  `SalesReturnApproved` domain event. Inspection has no dedicated concept anywhere in this platform
  (documented as a deliberate simplification); Credit Note/Accounting remain Finance's, which does not
  exist yet.
- **`GetSalesReturnDashboardQuery`** (new) - backs the "Return Dashboard" function named in
  FUNCTIONS.md's Sales Return feature (Pending Approval/Approved/Rejected/Cancelled counts, pending and
  approved total amounts).

### Inventory integration - how a Sales Return actually returns stock

`ERP.BuildingBlocks.Application.Inventory.InventoryStockReturnRequested` - a third shared contract in
the same file as `InventoryReservationRequested`/`InventoryStockIssueRequested`, for the same reason:

- **`InventoryStockReturnRequestedHandler`** (Inventory.Application) receives returned goods as a new,
  distinctly-lotted `StockItem` (`StockItem.Receive`, lot number `RETURN-{SalesReturnId}`) - increasing
  On-Hand Quantity as genuinely new stock, not restoring any prior reservation (the original shipment's
  allocation was already permanently consumed via `StockItem.Issue`, so there is nothing on that side
  of the ledger to "give back"). The lot number also serves as an idempotency key: redelivering the
  same notification is a no-op rather than double-crediting stock.
- Unlike the Reservation/Shipment integrations, this is one-directional and fire-and-forget - Sales
  does not need to know the resulting StockItem's id or query anything back.

### Frontend

`frontend/src/modules/sales/sales-returns/` - Sales Return List (keyword search + pagination), Sales
Return Create, a Sales Return Detail page (Submit/Cancel plus Approve/Reject through the shared
`workflowApi` using this return's own `workflowInstanceId` - the same pattern
`QuotationDetailView.vue` established, not a bespoke approval UI), and a Return Dashboard page.

## Invoice Request (this iteration)

Sales' request that Finance invoice a Shipped/Delivered Sales Order - the source document Finance's
future Accounts Receivable (Phase 7, does not exist yet) will consume, per the Chief Architect roadmap
review recorded in PROGRESS.md. A new `InvoiceRequest` aggregate alongside Quotation/SalesOrder/
ShipmentRequest/Shipment/SalesReturn in the same `ERP.Modules.Sales.*` projects - no new module, per
this platform's existing precedent of one Sales module hosting several aggregates.

### Domain

- **`InvoiceRequest`** - `Code`, `SalesOrderId`, `ShipmentId` (the specific fulfilling Shipment),
  `CustomerId`, `CurrencyId`, an owned `InvoiceRequestLine` collection (`SalesOrderLineId`, `ProductId`,
  `Quantity`, `UnitPrice`, `LineAmount`), `RequestedAmount` (computed, sum of line amounts) and
  `WorkflowInstanceId`/`AttachWorkflowInstance` (identical shape to Quotation/SalesReturn's own Workflow
  fields). Lifecycle: `Draft -> Submitted -> Approved/Rejected/Cancelled` - deliberately stops there; no
  GL posting, invoice-numbering-that-implies-real-invoicing, or payment step exists anywhere in this
  platform yet, so none was invented here. One domain event per transition
  (`InvoiceRequestCreated/Submitted/Approved/Rejected/Cancelled`).
- Approve/Reject are never invoked directly - only `InvoiceRequestWorkflowOutcomeHandler` calls them,
  the same restructuring Quotation/SalesReturn already went through (this feature was built with that
  corrected pattern from the start, not iterated into it).

### Application

- **`CreateInvoiceRequestCommand`** validates: the Sales Order exists; the referenced Shipment belongs
  to that Sales Order and is Shipped or Delivered ("Only a Shipped or Delivered Shipment may back an
  Invoice Request"); the Currency exists and is Active (`ICurrencyValidationService`, the same port
  Sales Order already uses); the code is unique per company. It then enforces the feature's named
  business rule - **the requested quantity per line must not exceed what was actually shipped for that
  line** - by mirroring `CreateShipmentCommandHandler`'s own ceiling check exactly: sum every
  non-Cancelled prior `InvoiceRequest`'s quantity for the same `SalesOrderLineId` (across every
  Shipment raised against the order, via the new `IInvoiceRequestRepository.GetBySalesOrderIdAsync`),
  and reject if that total plus the new request would exceed the quantity actually shipped (summed
  across every non-Cancelled Shipped/Delivered `Shipment` for the order, via the existing
  `IShipmentRepository.GetBySalesOrderIdAsync`) - "ordered quantity" replaced by "shipped quantity" as
  the ceiling, same shape otherwise.
- **`SubmitInvoiceRequestCommand`** starts a Workflow approval instance
  (`IWorkflowService.StartApprovalAsync("InvoiceRequestApproval", "Sales.InvoiceRequest", ...)`) and
  attaches the resulting `WorkflowInstanceId`, exactly like `SubmitSalesReturnCommand`.
- **`InvoiceRequestWorkflowOutcomeHandler`** (new, `InvoiceRequests/EventHandlers/`) - the only place
  `InvoiceRequest.Approve()`/`Reject()` are called from; a non-final Approved notification is ignored,
  matching `SalesReturnWorkflowOutcomeHandler`'s own semantics.
- **`CancelInvoiceRequestCommand`**, **`GetInvoiceRequestByIdQuery`**, **`SearchInvoiceRequestsQuery`**
  (paginated, filterable by `status` and `customerId`) round out the slice. Every mutating command
  implements `IAuditableCommand`, wired into the existing `AuditBehavior` pipeline the same way every
  other Sales command already is - no bespoke audit code was added.

### Infrastructure

- `InvoiceRequestConfiguration` (EF Core) - owned `InvoiceRequestLine` collection, unique
  `(CompanyId, Code)` index, soft-delete query filter, `RowVersion` concurrency token - same shape as
  `SalesReturnConfiguration`.
- 1 EF Core migration (`AddInvoiceRequest`, `sales` schema).
- `InvoiceRequestRepository` adds `GetBySalesOrderIdAsync` (backs the shipped-quantity-ceiling check)
  alongside the standard `CodeExistsAsync`/`GetByWorkflowInstanceIdAsync` every other Sales aggregate's
  repository already has.

### REST API

`InvoiceRequestsController` (`/api/v1/sales/invoice-requests`) - `GET /`, `GET /{id}`, `POST /`,
`PATCH /{id}/submit`, `PATCH /{id}/cancel` - 5 routes, matching `SalesReturnsController`'s own shape.
No Approve/Reject action exists here by design (see the controller's own doc comment) - confirmed by a
reflection-based permission test.

### Frontend

`frontend/src/modules/sales/invoice-requests/` - Invoice Request List (keyword search + status filter +
pagination), Invoice Request Create, and an Invoice Request Detail page (Submit/Cancel plus
Approve/Reject through the shared `workflowApi` using this request's own `workflowInstanceId` - the
same pattern `SalesReturnDetailView.vue` established). No dashboard page - out of scope for this pass
per PROGRESS.md's Phase 3.3 sequencing.

### Known gaps

- **Finance does not exist** (Phase 7) - an Approved Invoice Request is not consumed by anything yet;
  it simply sits Approved as the intended future source document for Accounts Receivable.
- **`Workflow:Definitions:InvoiceRequestApproval`** in appsettings.json is an empty placeholder - same
  provisioning step every other Workflow-integrated Sales feature needs before an administrator
  configures the real WorkflowDefinition.
- **`Sales.InvoiceRequest.Update`** is a documented permission code with no bound endpoint - this
  iteration has no edit-while-Draft use case/command, so nothing currently checks it.
- **No dashboard/report** - `GetInvoiceRequestDashboardQuery` (the pattern SalesReturn's own dashboard
  established) was not built for this pass; deferred to Phase 3.2's shared Dashboard Framework rather
  than a one-off.
- The shipped-quantity ceiling is computed by summing every non-Cancelled Shipped/Delivered `Shipment`
  for the Sales Order, not scoped strictly to the one `ShipmentId` an `InvoiceRequest` references - this
  matches the ceiling semantics `CreateShipmentCommandHandler` already established for its own ordered-
  quantity check (aggregate across all sibling documents for the order), rather than a narrower
  per-Shipment-only interpretation.

## Customer Pricing (this iteration)

Second feature of Phase 3.1. Adds a new `CustomerPrice` aggregate (`Domain/CustomerPrices/`, `sales`
schema) - the administratively-managed record of a per-Customer/Product price override - per
docs/standards/module-boundary-standard.md's "Sales owns... CustomerPrice".

### The design problem this feature had to solve

`CustomerPrice` records the *data*: which Customer, which Product, a fixed `UnitPrice` or a
`DiscountPercentage`, an effective date range, and a `Priority`. But several `CustomerPrice` records
could plausibly compete for the same Sales Order line (a customer-specific price vs. a future
customer-category-wide price vs. PriceList's own quantity breaks), and the user's instruction here was
explicit and non-negotiable: **the decision of which one wins must never be a hardcoded if/else chain in
Sales' own code - it must be delegated to the Rule Engine module.**

### Quantity Break and Currency (added after initial release, same day)

Two requirements were clarified after the initial build: a `CustomerPrice` override must be able to vary
by minimum order quantity (the same quantity-break concept `PriceListItem` already has), and must be
denominated in a specific Currency rather than implicitly assumed to be the order's own.

- **`CurrencyId` (Guid, required)** - validated Exists/Active at `CreateCustomerPriceCommandHandler` time
  via `ICurrencyValidationService`, the exact same port `CreateSalesOrderCommandHandler` already uses for
  its own Currency check (no duplicate port created). `SalesOrderLineResolver`'s customer-pricing
  resolution only considers `CustomerPrice` candidates whose `CurrencyId` matches the Sales Order's own
  `CurrencyId` - enforced both as a cheap repository-level short-circuit in
  `DefaultCustomerPricingResolver` and, authoritatively, as an `Equals` Condition mirrored onto the
  `RuleDefinition` (see below), so Rule Engine's own evaluation decides the match, never a hardcoded
  Sales-side comparison.
- **`MinQuantity` (int, default 0, non-negative)** - mirrors `PriceListItem.MinQuantity`'s exact "highest
  threshold at or below the requested quantity wins" semantics. **Design decision: each tier is a
  separate `CustomerPrice` aggregate instance** (one row per tier - e.g. a customer's 1-9 unit price and
  10-49 unit price are two distinct `CustomerPrice` records with two distinct Ids), not an owned child
  collection on a single aggregate. This was chosen over the child-collection alternative because
  `CustomerPrice` is already a full aggregate root with its own Draft/Active/Inactive/Archived lifecycle
  and its own mirrored `RuleDefinition` per record - every tier needs that same independent lifecycle (a
  customer's 1-9 unit tier can be Activated/Deactivated/Archived on its own schedule, separately from
  their 10-49 unit tier), which a child-collection shape would force to share a single Status/
  RuleDefinitionId across every tier. This mirrors `PriceListItem`'s own "one row per tier" data shape
  while correctly diverging from it at the aggregate-boundary level, since `PriceListItem` itself carries
  no lifecycle of its own (a plain price differentiator owned by the `PriceList` aggregate, not a
  lifecycle-bearing rule mirror).

### The design landed on (and why)

When a `CustomerPrice` is Activated, `ActivateCustomerPriceCommandHandler` calls Rule Engine's own public
HTTP command API - never a compile-time reference to its Domain/Application/Infrastructure assemblies -
to create-and-activate a mirrored `RuleDefinition`:

- Category `"Sales.CustomerPricing"`.
- Conditions: `CustomerId Equals <value>`, `ProductId Equals <value>`, `CurrencyId Equals <value>`,
  `Quantity GreaterThanOrEqual <MinQuantity>`.
- Action: `SetValue` on TargetField `"UnitPrice"` or `"DiscountPercentage"` (matching the
  `CustomerPrice`'s own `PricingType`), Value the numeric override.
- `Priority` and `EffectiveFrom`/`EffectiveTo` copied verbatim onto the `RuleDefinition`'s own fields
  (Rule Engine's own `EvaluateRulesQuery` already filters by effective date and orders matches by
  Priority - no need to duplicate that as Conditions).

`ICustomerPricingRuleEngineService.CreateAndActivateRuleAsync` takes an
`IReadOnlyCollection<CustomerPricingRuleCondition>` (a `Field`/`Operator`/`Value` triple, with a small
`CustomerPricingRuleOperator` enum - `Equals = 1`, `GreaterThanOrEqual = 4` - matching Rule Engine's own
`RuleOperator` ordinals without a compile-time reference to it) rather than an Equals-only dictionary, so
both comparison kinds can be expressed in the same mirrored `RuleDefinition`.

The returned `RuleDefinitionId` is stored on the `CustomerPrice` (`RuleDefinitionId` property) so that a
later Deactivate/Archive can mirror the same transition onto the *same* `RuleDefinition` rather than
creating a duplicate on a subsequent re-Activation - `ActivateCustomerPriceCommandHandler` checks whether
`RuleDefinitionId` is already set and only re-activates the existing one if so.

At Sales Order line-pricing time, `SalesOrderLineResolver.AddResolvedLineAsync` (additive change only -
no unrelated Sales Order behavior touched) calls the new `ICustomerPricingResolver`
(`DefaultCustomerPricingResolver`), which:

1. Cheaply short-circuits via `ICustomerPriceRepository.GetByCustomerAndProductAsync` - if no Active,
   Rule-Engine-linked `CustomerPrice` candidate exists for the Customer/Product pair, no HTTP call is
   made at all and PriceList's own resolved price stands unchanged.
2. Otherwise, calls Rule Engine's own `EvaluateRulesQuery` (`POST /api/v1/core/rule-engine/evaluate`)
   with Category `"Sales.CustomerPricing"` and a context of `CustomerId`/`ProductId`/`CustomerCategory`/
   `ProductCategory`/`Quantity`/`CurrencyId`/`OrderDate`.
3. Applies whichever action the *highest-priority matching* `RuleDefinition` contributed: a `UnitPrice`
   action replaces the PriceList-resolved price outright; a `DiscountPercentage` action is applied on top
   of it (`unitPrice *= 1 - discount/100`).

`CustomerPrice`'s own repository/table remains the human-editable source of truth and audit trail an
administrator works with (create, edit while Draft, activate/deactivate/archive, search/report against);
Rule Engine's `RuleDefinition`/`EvaluateRulesQuery` is the runtime decision engine actually consulted at
pricing time. Neither system is redundant: deleting `CustomerPrice`'s own table would lose the audit
trail and the ability to administer records through a normal CRUD UI; deleting the Rule Engine mirror
would remove the only mechanism that can arbitrate between competing overrides without a hardcoded
comparison.

The design review also offered a fallback ("Sales asks Rule Engine to arbitrate directly among
`CustomerPrice` candidates it looked up itself") for use if Rule Engine's actual command surface made the
recommended per-record-mirrored-`RuleDefinition` design impractical. It was not needed: Rule Engine's own
`POST /api/v1/core/rule-definitions` already accepts Conditions/Actions inline in one call (no separate
add-condition/add-action round trips), making the recommended design cleanly achievable as originally
proposed.

### API

`CustomerPricesController` (`/api/v1/sales/customer-prices`) - `GET /`, `GET /{id}`, `POST /`,
`PUT /{id}`, `PATCH /{id}/activate`, `PATCH /{id}/deactivate`, `PATCH /{id}/archive` - 7 routes. There is
no "set the effective price" endpoint here - Sales Order line pricing consults Rule Engine directly
through `ICustomerPricingResolver`, never this controller.

### Frontend

`frontend/src/modules/sales/customer-pricing/` - Customer Price List (keyword search + status filter +
pagination), Customer Price Create, and Customer Price Detail (Activate/Deactivate/Archive, displaying
the linked Rule Engine `RuleDefinitionId` once activated) pages.

### Tax Integration (verified, not assumed)

A Sales Order line priced via a Customer Pricing override still gets `TaxAmount` computed correctly -
verified with a real test rather than assumed. Reading `SalesOrderLineResolver.AddResolvedLineAsync`
top-to-bottom shows Tax calculation is a separate, later step operating purely on the already-added
line's `LineTotal`: `order.AddLine(...)` is called with whatever `unitPrice` Customer Pricing already
overrode, `SalesOrderLine` computes `LineTotal = Quantity * UnitPrice * (1 - Discount/100)` from that
overridden price, and only afterward does `ITaxProfileService.GetRateAsOfAsync` run and
`order.ApplyLineTax(addedLine.Id, addedLine.LineTotal * rate, actorId)` get called against that line's own
`LineTotal`. Tax never re-reads or re-derives `UnitPrice`/discount logic itself, so a Customer Pricing
override "just works" for Tax with no code change required.
`SalesOrderLineResolverCustomerPricingTests.AddResolvedLineAsync_Should_ComputeTaxAmount_OnTopOfCustomerPricingOverriddenUnitPrice`
exercises this end-to-end (only cross-module ports mocked): a Customer-Pricing-overridden `UnitPrice` of
72 at Quantity 10 produces `LineTotal` 720, and a 10% Tax Profile rate produces `TaxAmount` 72.

### Known gaps

- **`CurrencyId` is immutable once created** - `Update()` (Draft-only) does not allow changing it,
  matching `CustomerId`/`ProductId`'s own existing immutability; correcting a wrong Currency requires
  creating a new record, not an in-place edit.
- **No UI-side lookup/autocomplete for Currency** (or Customer/Product) exists yet - the Create form
  still takes raw Guid text input for all three.
- **`ProductCategory` is always an empty string** in the evaluation context - `IProductValidationService`'s
  existing contract has no category concept to read one from, so no `RuleDefinition` can currently
  condition on it.
- **Draft-only editing** - `Update` mirrors `RuleDefinition`'s own "immutable once Active" shape; amending
  an Active override requires Deactivate → Archive → create a new `CustomerPrice`, not an in-place edit.
- **No additional tie-break** beyond Rule Engine's own Priority-ascending merge order if two Active
  `CustomerPrice` records for the same Customer/Product somehow share a Priority and both match.
- **Deactivate/Archive's Rule Engine calls are logged-and-swallowed on failure** (mirroring
  `HttpWorkflowService`'s own resilience choice, so a transient Rule Engine outage cannot block a
  `CustomerPrice`'s own transition) - meaning the two systems' Status can drift apart until the next
  successful sync; no reconciliation job exists to detect or correct that drift.
- **No dashboard/report** was built for this pass, same reasoning as Invoice Request's own gap.

## Promotion (this iteration)

Third feature of Phase 3.1. Adds a new `Promotion` aggregate (`Domain/Promotions/`, `sales` schema) - the
administratively-managed record of a promotional campaign - per docs/standards/module-boundary-standard.md
("Sales owns... Promotion"; note "Campaign" itself is a CRM concept, tracked under Phase 10, and out of
scope here). Mirrors Customer Pricing's Rule-Engine-backed design exactly, per the user's instruction to
copy that shape rather than invent a new mechanism.

### What a Promotion is

`Name`/`Code`, `PromotionType` (`Percentage`/`FixedAmount`/`BuyXGetY`), `DiscountValue` (Percentage/
FixedAmount) or `BuyQuantity`/`GetQuantity` (BuyXGetY), a campaign period (`EffectiveFrom`/`EffectiveTo`),
`Priority`, Customer eligibility (`CustomerIds` and/or `CustomerCategory`) and Product eligibility
(`ProductIds` and/or `ProductCategory`), and lifecycle `Draft → Active ⇄ Inactive → Expired/Archived`.
`CustomerIds`/`ProductIds` are stored as delimited strings (`CustomerIdsCsv`/`ProductIdsCsv`) rather than a
child table - Rule Engine's own `In` Operator already expects a single delimited Value string, and no
requirement asks Sales to query eligibility members independently of Rule Engine.

### Priority and Rule versioning: reused from Rule Engine, not rebuilt

This is worth stating plainly since it was the user's explicit, non-negotiable instruction:
`RuleDefinition` already has its own `Priority` field (consumed by `RuleEvaluationEngine`'s ordering) and
its own `Version`/`CreateNewVersion` mechanism, with `ActivateRuleDefinitionCommandHandler` already
enforcing "at most one Active `RuleDefinition` per Code" (deactivating any other Active version sharing
that Code on Activate). Promotion's own `Priority`/`Version`/`CreateNewVersion` are therefore thin: Priority
is copied verbatim onto the mirrored `RuleDefinition` exactly like Customer Pricing; Version/CreateNewVersion
exist purely so an administrator has a Draft copy to `Update()` (Draft-only, exactly like `CustomerPrice.Update`)
before Activating it - the actual "only one Active version wins" runtime invariant belongs entirely to Rule
Engine's own Code + Activate mechanism, never re-implemented in Sales.

`ActivatePromotionCommandHandler` has three activation paths:

1. **Version 1 of a brand-new Code** - `CreateAndActivateRuleAsync` creates and activates a new
   `RuleDefinition` (Category `"Sales.Promotion"`), exactly like `CustomerPrice`'s own first activation.
2. **Version > 1** (a Draft produced by `CreateNewPromotionVersionCommand`, `PreviousVersionId` set) -
   calls Rule Engine's own `CreateNewVersion` against the *prior* version's `RuleDefinitionId` (producing a
   new Draft `RuleDefinition` with the same Code, Version + 1, conditions/actions copied verbatim from the
   prior version), then `Update`s that new `RuleDefinition` with this version's *current* field values
   (since the whole point of a new version is that something changed), then `Activate`s it - which, via
   Rule Engine's own Code-based enforcement, automatically deactivates the prior version's `RuleDefinition`.
3. **A plain re-activation** (`RuleDefinitionId` already attached, the record was simply Deactivated
   before) - re-activates that same `RuleDefinition`, exactly like `CustomerPrice`.

### Buy-X-Get-Y encoding

`RuleAction` is an opaque `(ActionType, TargetField, Value)` triple. A single action is used - `ActionType
"BuyXGetY"`, `TargetField "FreeGoods"`, `Value "{BuyQuantity}:{GetQuantity}"` (e.g. `"3:1"` for "buy 3 get
1 free") - over two actions, because Buy/Get quantities are never independently meaningful (a lone "Get 1"
with no matching "Buy 3" is not a valid promotion); splitting them risked one being read without the
other. `DefaultPromotionResolver` parses the Value back into `BuyQuantity`/`GetQuantity`.
`ActivatePromotionCommandHandler` also mirrors a `Quantity GreaterThanOrEqual (BuyQuantity + GetQuantity)`
Condition, so whether a line's quantity even reaches a full bundle is Rule Engine's own evaluation, never a
hardcoded Sales-side comparison.

**Interpretation at order time** (`SalesOrderLineResolver`, Sales' own domain concern per this feature's
spec): `SalesOrder.AddLine` forbids two lines for the same Product, and Buy-X-Get-Y's free units are always
the same Product as the paid units, so a second "free" order line is not possible without a `SalesOrder`
domain change (out of this feature's permitted scope). Instead, the free-goods effect is translated into an
equivalent *blended line-level discount percentage*: `bundles = floor(Quantity / (BuyQuantity+GetQuantity))`,
`freeUnits = bundles * GetQuantity`, `discountPercentage = freeUnits / Quantity * 100`. Buy-3-Get-1 at
Quantity 8 → 2 bundles → 2 free units → a 25% blended discount, applied through the existing
`DiscountPercentage` field `SalesOrderLine` already understands.

### Customer/Product eligibility → Rule Engine Conditions

- `ProductIds` (when non-empty) → `In` Condition (`Field "ProductId"`, comma-joined Value); else
  `ProductCategory` (when set) → `Equals` Condition.
- `CustomerIds` (when non-empty) → `In` Condition (`Field "CustomerId"`); else `CustomerCategory` (when
  set) → `Equals` Condition.
- If **neither** is configured (the Promotion applies to every Customer/Product), a structurally-always-true
  guard - `CustomerId NotEquals` the empty Guid, which every real Sales Order line's Customer always
  satisfies - stands in, since `RuleDefinition.Activate()` requires at least one Condition and `RuleOperator`
  has no dedicated "always true" concept.

### Discount-ceiling bypass found in Customer Pricing (shared fix)

While wiring Promotion's own discount into `IDiscountPolicyEvaluator`'s ceiling check
(`docs/rules/sales/discount.rule.md`), it became clear that Customer Pricing's `DiscountPercentage`
override was **never** subjected to that ceiling at all: only the manually-input `line.DiscountPercentage`
was ever passed to `Evaluate`, while a Customer Pricing discount was applied straight to `UnitPrice` and
never checked against any ceiling. Nothing in Customer Pricing's own code or tests asserts this is an
intentional exemption, so this reads as a genuine, unintentional bypass. Fixed with **no change to
Customer Pricing itself or to `IDiscountPolicyEvaluator`'s interface** - the fix lives entirely inside
`SalesOrderLineResolver.AddResolvedLineAsync` (the one shared integration point this feature's spec
explicitly permitted touching), which now accumulates every discount source - the manual line discount,
Customer Pricing's percentage, and Promotion's Percentage/FixedAmount-as-equivalent-percentage/
BuyXGetY-blended-percentage - into one combined percentage before the ceiling check runs.

**Module Review (Phase 3 completion) correction**: the ceiling-check accumulator above was correct, but a
second, separate variable - `appliedDiscountPercentage`, the value actually stored on the line via
`order.AddLine(..., appliedDiscountPercentage, ...)` - was found to double-discount Promotion's Percentage
and FixedAmount types. Both of those types already bake their discount into `UnitPrice` directly (exactly
like Customer Pricing's own override above), but the code was *also* adding the same percentage into
`appliedDiscountPercentage`, and `SalesOrderLine.LineTotal` independently applies
`Quantity * UnitPrice * (1 - DiscountPercentage / 100)` - so a 20% Promotion on a 200 list price correctly
resolved `UnitPrice` to 160, but then applied a further 20% at `LineTotal` time (1280 instead of the
correct 1600). `BuyXGetY` was never affected (it deliberately never touches `UnitPrice`, only
`DiscountPercentage`, matching how `LineTotal` expects it to be represented). Fixed by not folding
Percentage/FixedAmount into `appliedDiscountPercentage` (mirroring Customer Pricing's own correct
handling) - only `BuyXGetY` still adds to it. Covered by corrected assertions in
`SalesOrderLineResolverPromotionTests` plus a new combined-sources test,
`AddResolvedLineAsync_Should_CombineCustomerPricingAndPromotionDiscounts_IntoCeilingCheck_AndFinalPrice`,
proving Customer Pricing and Promotion discounts compound correctly on `UnitPrice` and that the ceiling
check receives their *combined* percentage when both resolve for the same line. See CHANGELOG.md's "Sales
Module Review (Phase 3 completion)" entry for the full write-up.

### API

`PromotionsController` (`/api/v1/sales/promotions`) - `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`,
`PATCH /{id}/activate`, `PATCH /{id}/deactivate`, `PATCH /{id}/expire`, `PATCH /{id}/archive`,
`POST /{id}/new-version` - 9 routes, gated by `Sales.Promotion.Read/Create/Update/Activate/Deactivate/
Archive` (Expire reuses the Deactivate policy, `new-version` reuses the Create policy - no new permission
codes were minted beyond the feature spec's own list).

### Frontend

`frontend/src/modules/sales/promotions/` - Promotion List (code + status filter, pagination), Promotion
Create, and Promotion Detail (Activate/Deactivate/Expire/Archive/New-Version, permission-gated, displaying
the linked Rule Engine `RuleDefinitionId` and current Version) pages.

### Known gaps

- **No UI-side lookup/autocomplete** for Customer/Product Guids on the Create form (raw Guid text input),
  consistent with Customer Pricing's own already-documented gap.
- **Code is immutable for the lifetime of a version chain** - it is the correlation key into Rule Engine,
  so correcting a wrong Code requires an entirely new Promotion, not a new version of the existing one.
- **No dashboard/report** was built for this pass, same reasoning as Invoice Request's/Customer Pricing's
  own gap.
- **Deactivate/Expire/Archive's Rule Engine calls are logged-and-swallowed on failure**, mirroring
  Customer Pricing's own resilience choice - the two systems' Status can drift apart until the next
  successful sync; no reconciliation job exists to detect or correct that drift.

## Commission (this iteration)

Fourth and last feature of Phase 3.1. No formal spec existed for Commission anywhere in `docs/` before
this iteration - `docs/specifications/usecases/sales/Commission.md` was authored first (Business Goal/
Actors/Business Rules/Constraints/Dependencies/Risk/Acceptance Criteria/Edge Cases), per this platform's
own AI Workflow ("Read Specification" precedes "Generate Implementation").

### Two aggregates, not one

Every other Phase 3.1 feature (Customer Pricing, Promotion) is one aggregate. Commission is two, because
they have genuinely independent lifecycles:

- **`CommissionPlan`** (`Domain/CommissionPlans/`) - the administratively-configured, long-lived template:
  `Code`/`Name`, an optional `SalespersonId` (opaque Guid) OR `SalespersonCategory` (mutually exclusive),
  effective period, `Priority`, and one or more `CommissionRateTier` breakpoints (`FromAmount`/`ToAmount`/
  `RatePercentage`). Lifecycle `Draft → Active ⇄ Inactive → Expired/Archived` plus `Version`/
  `CreateNewVersion`, mirroring `Promotion` exactly.
- **`CommissionCalculation`** (`Domain/CommissionCalculations/`) - the computed, one-per-Sales-Order fact:
  `SalesOrderId`/`SalespersonId`/`CommissionPlanId`/`OrderTotal`/`ComputedAmount`, with its own
  `Pending → Approved → Settled/Rejected/Voided` lifecycle. A Plan is edited over months; a Calculation is
  created once per order and never edited, only reviewed - modeling both as one aggregate would force an
  unrelated concurrency/versioning story onto the Calculation side for no benefit.

### SalespersonId - no existence validation (accepted limitation)

HR/Employee does not exist yet (Phase 9). `SalespersonId` is treated as an opaque `Guid` everywhere in
this feature (`CommissionPlan`, `CommissionCalculation`, and the pre-existing `SalesOrder.SalespersonId`
it reads from) - there is no lookup, no foreign key, no "Salesperson must exist/be Active" check. This
mirrors how other modules already reference not-yet-built entities elsewhere in this platform, and is
documented in Commission.md's Constraints section as an explicit, accepted scope limitation to revisit
once Phase 9 (HR) exists.

### `SalesOrder.SalespersonId` already existed - no migration was added

The task brief anticipated possibly needing to add `SalespersonId` to `SalesOrder`. Investigation found
`SalesOrder` **already** exposes a nullable `SalespersonId` (present since the Sales Order feature's own
original implementation, unrelated to this pass) - Commission only needed to *read* it via
`SalesOrderClosedCommissionHandler`. No `SalesOrder` migration or domain change was made.

### Rule Engine mirroring - one RuleAction per tier

Activating a `CommissionPlan` mirrors a `RuleDefinition` (Category `"Sales.Commission"`) in Rule Engine,
exactly like Promotion/Customer Pricing: `Priority`/`Version`/`CreateNewVersion` are reused from Rule
Engine's own mechanism, never rebuilt in Sales, and `ActivateCommissionPlanCommandHandler` has the same
three activation paths as `ActivatePromotionCommandHandler` (new Code, new Version, re-activation).
Eligibility (`SalespersonId` or `SalespersonCategory`) becomes an `Equals` Condition, or a structurally-
always-true `SalespersonId NotEquals` guard when neither is scoped - mirrors Promotion's own eligibility
Condition pattern exactly.

**One structural difference from Promotion**: a Plan's tiers are a *list* of breakpoints, not one scalar
discount, so each tier becomes its own `RuleAction` on the same `RuleDefinition` -
`ActionType "CommissionTier"`, `TargetField "Commission:{Code}:Tier{n}"`, `Value "{From}:{To|OPEN}:{Rate}"`.
`ICommissionRuleEngineService`'s HTTP contract therefore sends/receives a *collection* of actions per rule
(`CreateAndActivateRuleAsync`/`UpdateAsync` take `IReadOnlyCollection<CommissionRuleActionInput>`) instead
of Promotion's single opaque `(ActionType, TargetField, Value)` triple.

### Event-driven Calculation creation - mirrors the existing Reservation choreography

`SalesOrderClosedCommissionHandler` (`Application/CommissionCalculations/EventHandlers/`) subscribes to
the pre-existing `SalesOrderClosed` domain event exactly the way `SalesOrderApprovedReservationHandler`
subscribes to `SalesOrderApproved`: it re-fetches the full `SalesOrder` (the event itself only carries
`SalesOrderId`), then:

1. No `SalespersonId` on the order → no Calculation, no error (nothing to attribute commission to).
2. A Calculation already exists for this `SalesOrderId` → no-op (idempotency guard against redelivery;
   also enforced by a unique DB index).
3. `ICommissionResolver.ResolveAsync` asks Rule Engine's `EvaluateRulesQuery` (Category
   `"Sales.Commission"`, context `SalespersonId`/`OrderTotal`/`ProductCategory`/`CustomerCategory` - the
   latter two reserved for future `CommissionPlan` eligibility scoping, always empty today) which Plan (if
   any) matches.
4. No matching Plan → no Calculation, no error (the expected "no commission earned" case).
5. A matching Plan → its own tier actions (regrouped out of Rule Engine's Priority-merged evaluation
   result via the `"Commission:{Code}:Tier{n}"` TargetField's Code segment - the *first* action's Code
   identifies the highest-priority matching Plan, exactly generalizing Promotion's own "first action per
   TargetField wins" rule to a whole group of TargetFields) drive a marginal/bracket commission
   computation over `OrderTotal` (the portion of `OrderTotal` within each tier's `[From, To)` range is
   charged at that tier's own Rate, summed) - a generic algorithm over externally-resolved data, never a
   hardcoded percentage in Sales, identical in spirit to how `DefaultPromotionResolver` parses `"3:1"`
   BuyXGetY encodings locally.
6. A `Pending` `CommissionCalculation` is created, snapshotting `OrderTotal` and the resolved
   `CommissionPlanId`/`ComputedAmount`.

### Approve/Reject/Settle/Void - direct command, not Workflow integration

Considered and rejected: routing Commission Calculation review through the Workflow module the way
Quotation/SalesReturn/InvoiceRequest do. Those three model genuinely branching/parallel/sequential
approval chains over a document a submitter is actively trying to get approved. A Commission Calculation
is a single already-computed fact a sales manager reviews once - there is no chain to model, so
`Sales.CommissionCalculation.Approve/Reject/Settle/Void` are direct, permission-gated status changes on
the aggregate itself, mirroring how Promotion's own `Activate`/`Deactivate` are direct commands rather than
Workflow-routed. `Settle` is a record-keeping marker only - actual payment posting is Finance's own scope
(Phase 7, does not exist yet), mirroring how Invoice Request/Sales Return both stop short of a
not-yet-existing Finance step.

### API

`CommissionPlansController` (`/api/v1/sales/commission-plans`) - `GET /`, `GET /{id}`, `POST /`,
`PUT /{id}`, `PATCH /{id}/activate`, `PATCH /{id}/deactivate`, `PATCH /{id}/expire`,
`PATCH /{id}/archive`, `POST /{id}/new-version`, gated by `Sales.CommissionPlan.Read/Create/Update/
Activate/Deactivate/Archive` (Expire reuses Deactivate, new-version reuses Create - same convention as
Promotion).

`CommissionCalculationsController` (`/api/v1/sales/commission-calculations`) - `GET /`, `GET /{id}`,
`PATCH /{id}/approve`, `PATCH /{id}/reject`, `PATCH /{id}/settle`, `PATCH /{id}/void`, gated by
`Sales.CommissionCalculation.Read/Approve/Reject/Settle/Void`. Deliberately **no** `POST /` - see the
event-driven creation section above.

### Frontend

`frontend/src/modules/sales/commission-plans/` - List (code + status filter, pagination), Create (dynamic
tier rows), and Detail (Activate/Deactivate/Expire/Archive/New-Version, permission-gated) pages.
`frontend/src/modules/sales/commission-calculations/` - List (status filter, pagination) and Detail
(Approve/Reject/Settle/Void with a reason field for Reject/Void, permission-gated) pages. No dashboard.

### Known gaps

- **No UI-side lookup/autocomplete** for `SalespersonId` on the Create form (raw Guid text input), same
  pattern as Customer Pricing/Promotion's own already-documented gap.
- **`CommissionPlan` eligibility is scoped to `SalespersonId`/`SalespersonCategory` only** - the Rule
  Engine evaluation context reserves `ProductCategory`/`CustomerCategory` keys for future extension, but
  neither is yet configurable on the Plan itself.
- **No reaction to a Sales Order changing after Close** (e.g. a not-yet-existing post-Close cancellation)
  - an administrator must call `Void` manually today; documented in Commission.md's Edge Cases.
- **Deactivate/Expire/Archive's Rule Engine calls are logged-and-swallowed on failure**, mirroring
  Promotion/Customer Pricing's own resilience choice.

## Permission

No seeding/bootstrap mechanism for the Permission catalog exists anywhere in this codebase (verified: no
module - not Identity, not any Phase 2 Master Data module, not Sales until now - has ever called
`RegisterPermission`). Registering a permission is a `POST /api/v1/core/permissions` call requiring an
authenticated administrator, i.e. a deployment-time action, not something a code change can perform.
This is a pre-existing, platform-wide gap, not something Quotation introduces or can fix alone.

What Quotation and Sales Order *do* need registered in the catalog before their permissions can be
granted to a Role:

| Code (as used in `[Authorize(Policy = "...")]`) | Purpose |
|---|---|
| `Sales.Quotation.Read` | Search / GetById |
| `Sales.Quotation.Create` | Create |
| `Sales.Quotation.Update` | Submit / Convert / Cancel |
| `Sales.Order.Read` | Search / GetById / GetApprovalStatus / GetApprovalHistory |
| `Sales.Order.Create` | Create |
| `Sales.Order.Update` | AddLine / Cancel / Close |
| `Sales.Order.Submit` | Submit for approval / Recall (the submitter withdrawing their own request is treated as the same permission as submitting it) |
| `Sales.Order.Approve` | Approve / Delegate / Escalate a step, and gates the Approval Inbox/Dashboard (`Sales.Order.Approve` doubles as "may act on any pending approval") |
| `Sales.Order.Reject` | Reject a step |
| `Sales.Order.Override` | The administrative bypass endpoint only - `POST .../approval/override`. This is the one permission in this feature that should almost never be granted by default; it exists for a documented emergency escape hatch, not routine use |
| `Sales.Shipment.Read` | Search / GetById / GetStatus / GetHistory / GetDashboard (inferred - this feature only names Create/Update/Cancel/Confirm/Deliver, the same pattern used for every other module's read endpoints) |
| `Sales.Shipment.Create` | Create |
| `Sales.Shipment.Update` | Generate Pick List |
| `Sales.Shipment.Confirm` | Confirm Picking / Confirm Packing / Ship Order (all "confirm this stage is done" actions, including the final Ship Order confirmation) |
| `Sales.Shipment.Deliver` | Confirm Delivery only |
| `Sales.Shipment.Cancel` | Cancel only |
| `Sales.Return.Read` | Search / GetById / GetDashboard (inferred, same pattern as Sales.Shipment.Read) |
| `Sales.Return.Create` | Create |
| `Sales.Return.Submit` | Submit for approval |
| `Sales.Return.Update` | Cancel |
| `Sales.InvoiceRequest.Read` | Search / GetById |
| `Sales.InvoiceRequest.Create` | Create |
| `Sales.InvoiceRequest.Submit` | Submit for approval |
| `Sales.InvoiceRequest.Cancel` | Cancel |
| `Sales.InvoiceRequest.Update` | Reserved for a future edit-while-Draft endpoint - this iteration has no Update command/action to gate; named now so the permission code matches the feature's own spec rather than being invented retroactively later |

`Sales.Order.*` matches docs/metadata/document-types/sales-order.metadata.md's Security section
verbatim ("Permission Prefix: Sales.Order"). `Sales.Return.*` replaced the older bare `Return.*` prefix
(including the now-removed `Return.Approve`, since approval goes through the Workflow module's own
policies from here on) during the Sales Return pass.

**Module Review (Phase 3 completion) update**: `Quotation.*` (on `QuotationsController`) and the bare
`Shipment.*` prefix (on `ShipmentRequestsController`) were the last two holdouts from before the
`Sales.<Resource>.<Action>` convention was established - both were previously kept as-is on the
"don't touch a working feature's permission strings without a reason specific to it" principle, but the
Phase 3 module review made the `Sales.<Resource>.<Action>` convention the review checklist's own explicit
criterion, so both were renamed for consistency with every other controller in this module:
`Quotation.Read/Create/Update` -> `Sales.Quotation.Read/Create/Update`, and `Shipment.Read/Create/Update`
(on `ShipmentRequestsController` only - `ShipmentsController`'s own `Sales.Shipment.*` was unaffected and
unambiguous) -> `Sales.ShipmentRequest.Read/Create/Update`, disambiguating it from the `Shipment`
aggregate's own policy prefix. See CHANGELOG.md's "Sales Module Review (Phase 3 completion)" entry.

## Cross-module integration

Sales Order now validates and integrates with all six modules named in its Definition of Done:

| Module | How | Port / Infrastructure class |
|---|---|---|
| Customer | Exists/Active + Category (for discount ceiling) | `ICustomerValidationService` / `HttpCustomerValidationService` |
| Product | Exists/Active/Saleable, per line | `IProductValidationService` / `HttpProductValidationService` |
| Warehouse | Exists/Active | `IWarehouseValidationService` / `HttpWarehouseValidationService` |
| Currency | Exists/Active | `ICurrencyValidationService` / `HttpCurrencyValidationService` |
| Tax | Exists/Active + rate-as-of, per line | `ITaxProfileService` / `HttpTaxProfileService` |
| Price List | Price resolution when a line's UnitPrice is omitted | `IPriceListService` / `HttpPriceListService` |
| Inventory | Publishes `InventoryReservationRequested`/`InventoryReservationReleaseRequested` on Approve/Cancel, and `InventoryStockIssueRequested` on Ship (all event-driven, not HTTP) | `SalesOrderApprovedReservationHandler`/`SalesOrderCancelledReservationHandler`/`ShipOrderCommandHandler` |
| Inventory (query) | Reads Reservation status before allowing a Shipment to be created ("Only approved and reserved Sales Orders may create Shipment") | `IInventoryReservationValidationService` / `HttpInventoryReservationValidationService` |
| Inventory | Publishes `InventoryStockReturnRequested` on Sales Return Approve (event-driven, not HTTP) | `SalesReturnApprovedInventoryReturnHandler` |
| Workflow | Sales Return submission starts an approval instance the same way Quotation's does | `IWorkflowService` / `HttpWorkflowService` (existing port, no new Infrastructure class) |

All HTTP-validation integrations follow the same pattern established in Phase 1 (`HttpUserPermissionResolver`): an HTTP call to
the owning module's own public REST API, never a direct repository/DbContext reference across modules
(`docs/standards/module-boundary-standard.md`). Quotation still only validates Customer (unchanged this
iteration - it was not part of this pass's scope).

## Known deviations / deferred items

- **No specification file exists for Quotation/ShipmentRequest/SalesReturn** (only SalesOrder has a
  formal use-case spec). Their business rules are inferred from `SalesBlueprint.md` and
  `sales-domain-knowledge.md` and documented here, same gap-handling approach as every previous phase.
- **Workflow-engine integration**: Quotation and Sales Return both use the simple, direct
  `ApprovalOutcomeAnnounced`/`IWorkflowService` integration (Workflow's own instance is the sole
  decision-maker). Sales Order uses the richer `SalesOrderApproval` aggregate (multi-level/parallel/
  delegation/escalation) with Workflow kept only for cross-cutting visibility - see the Workflow Review
  above. `ShipmentRequest` still uses a direct Approve/Reject-style command with no Workflow
  integration at all - out of scope for this iteration; it can adopt either pattern when its turn comes
  (`ShipmentRequest` itself remains superseded by the `Shipment` aggregate for anything beyond the
  initial request).
- **"Inspection" (from Return Request -> Inspection -> Inventory Return -> Credit Note -> Accounting)
  has no dedicated concept anywhere in this platform.** Sales Return's Approve transition goes straight
  to publishing `InventoryStockReturnRequested` - there is no separate inspection step/aggregate to
  pass through first. This is a deliberate simplification, not an oversight.
  `Workflow:Definitions:SalesReturnApproval` in appsettings.json is an empty placeholder - same
  provisioning step as Quotation's own workflow definition.
- **Credit Memo Request and Accounting remain unimplemented** - both are Finance's (Phase 6, does not
  exist yet) per module-boundary-standard.md's ownership split. Sales Return's own scope correctly
  stops at "Inventory Return".
- **Escalation/Timeout have no automation.** `Escalate`/`MarkStepTimedOut` are manually-triggered
  commands - there is no scheduler anywhere in this platform (the same gap Phase 1's Workflow module
  documented for its own timeout/escalation processor) and no organization-hierarchy service to compute
  "the next level up" for a real escalation target.
- **The Approval Inbox is not filtered to the current user's specific role.** `SearchPendingApprovalsQuery`
  shows every pending approval in the company to anyone holding `Sales.Order.Approve` - resolving "which
  roles does the current user hold" requires Identity/Permission integration this feature does not add.
- **Rejection is all-or-nothing, not N-of-M.** A single Rejected decision at any step, in any parallel
  group, immediately rejects the whole `SalesOrderApproval` - there is no partial-rejection/quorum model.
- **`Sales.Order.Override` bypasses the entire chain at once** - there is no per-step override, and no
  audit distinction between "overrode a single stuck step" vs. "overrode the whole approval".
- **Tax calculation is done for Sales Order, still deferred for Quotation.** `SalesOrderLine.TaxAmount`
  is now computed via `ITaxProfileService.GetRateAsOfAsync` when a line has a `TaxProfileId`.
  `QuotationLine.TaxAmount` is still always `0` - Quotation was not asked to integrate Tax in this pass.
- **Inventory Reservation choreography is now implemented** - see the "Inventory Reservation" section
  above and `src/Modules/Inventory/README.md` for the full feature.
- **Promotion, Campaign, Customer Pricing, Sales Dashboard, Sales Reports** (all listed in
  ROADMAP.md's Phase 3 module list) are **not built this phase**:
  - *Promotion* needs a configurable Rule Engine (`docs/rules/sales/discount.rule.md` describes the
    policy but no Rule Engine module exists anywhere in the platform yet) - flagged as a genuine
    blocking architectural gap rather than built as a second hardcoded stand-in; see
    `docs/proposals/rule-engine-module.md` for the concrete proposal and MVP scope awaiting a decision.
  - *Campaign* is actually owned by **CRM**, not Sales, per `module-boundary-standard.md`'s own CRM
    section ("CRM Module Owns... Campaign") - building it under Sales would itself be a boundary
    violation, so it is correctly out of scope here regardless of ROADMAP.md's phase grouping.
  - *Customer Pricing*: Phase 2's PriceList module already provides quantity-break base pricing via
    `PriceListItem`/`GetPrice`; a customer-specific override on top of that (the `CustomerPrice`
    aggregate named in `SalesBlueprint.md`) has no formal spec beyond a passing mention and was not
    built.
  - *Sales Dashboard*/*Sales Reports* - no Frontend, Dashboard, or Reports have been built for any
    module in any phase so far (documented the same way in every Phase 1/2 module's README).
- **Cancellation rules are looser than the eventual target.** `sales-domain-knowledge.md`'s
  Cancellation Strategy is "Draft Can Cancel, Approved Require Approval, Shipped Cannot Cancel" -
  `SalesOrder.Cancel()` still allows cancellation from every non-terminal status regardless of whether
  a `Shipment` for that order has actually shipped, since `SalesOrderStatus` was deliberately not
  extended with shipment-progress states this iteration (see the Shipment section's own known
  deviations below for why). Must be tightened to check for an active/Shipped `Shipment` once that
  becomes a real business requirement.
- **`SalesOrderStatus` was not extended with `InventoryReserved`/`PartiallyShipped`/`FullyShipped`
  states** despite `sales-domain-knowledge.md` describing that full lifecycle - shipment progress is
  tracked entirely on the new `Shipment` aggregate (query `GetBySalesOrderIdAsync` to see what has
  shipped so far) rather than mirrored onto the SalesOrder itself, avoiding a breaking change to an
  already-shipped aggregate's enum for a convenience projection that can be computed on demand.
- **Shipment does not validate Product existence/Saleable status** the way `CreateSalesOrderCommand`
  does - only Warehouse is validated ("Warehouse Validation" is this feature's explicit business rule;
  Product validation was not named). A line's `ProductId` is trusted to already be valid because it was
  validated once when the Sales Order itself was created.
- **No specification/metadata document exists for Shipment** (`docs/specifications`/`docs/metadata`
  have none), same gap-handling approach as ShipmentRequest/SalesReturn/Quotation before it - business
  rules are inferred from this feature's own explicit instructions plus `sales-domain-knowledge.md`.
- **Per-line Warehouse override (`LineWarehouseId`) is not validated.** Metadata.md lists "Warehouse
  Editable: Yes" at the line level; the order's own `WarehouseId` is validated (Exists/Active) but a
  line's optional override is not - same HTTP-validation call, just not wired to this second field yet.
- **"Manual Price" permission enforcement is not implemented.** Metadata.md's Pricing Rules say
  "Manual Price: Permission Required" - an explicit line `UnitPrice` is accepted from anyone who can
  create/edit a Sales Order at all; there is no separate `Sales.Order.OverridePrice`-style check.
- Not yet implemented: RemoveLine on any aggregate, Quotation revision/versioning, Attachment
  (`SalesOrderAttachment` from `CreateSalesOrder.md`'s Aggregate section), scheduled `ExpireIfPastDue`
  sweep (the method exists on Quotation but nothing calls it on a timer yet - same pattern as Phase 1's
  Workflow timeout/escalation processor, which also has the command but no scheduler).

## Self-review (Definition of Done) - Sales Order Approval

### DDD Review

- `SalesOrderApproval` is a genuine Aggregate Root with real invariants (`EnsurePending`,
  `GetActionableStep`'s level/status checks) - not an anemic data holder. Child entities (`ApprovalStep`,
  `ApprovalHistoryEntry`) have `internal` constructors/mutators, only ever called from within the
  aggregate, matching every prior aggregate's shape (Customer's `CustomerAddress`, SalesOrder's
  `SalesOrderLine`).
- `ApprovalStepDefinition` is the Domain-layer input shape to `Create`/`Resubmit` - a small, immutable
  record, not a primitive-obsessed parameter list.
- One Aggregate, one transaction is relaxed only where module-boundary-standard.md's own precedent
  already allows it (same module/DbContext, e.g. `ConvertQuotationToSalesOrderCommand`): `SalesOrder`
  and `SalesOrderApproval` are saved together in `ApproveSalesOrderCommand`/`RejectSalesOrderCommand`/
  `OverrideSalesOrderApprovalCommand` - this is not a cross-module transaction.

### CQRS Review

- Commands (`SubmitSalesOrderForApproval`, `ApproveSalesOrder`, `RejectSalesOrder`, `RecallSalesOrder`,
  `DelegateApprovalStep`, `EscalateApprovalStep`, `OverrideSalesOrderApproval`) never return query-shaped
  data beyond an id; Queries (`GetSalesOrderApprovalStatus`, `GetSalesOrderApprovalHistory`,
  `SearchPendingApprovals`, `GetApprovalDashboard`) never mutate. Read stores
  (`IPendingApprovalReadStore`, `IApprovalDashboardReadStore`) bypass the aggregate for list/aggregate
  projections, same pattern as every Search query since Phase 2.
- All 7 new commands implement `IAuditableCommand` and flow through the existing shared
  `LoggingBehavior -> ValidationBehavior -> AuditBehavior` MediatR pipeline - no bespoke audit code was
  written for this feature.

### Workflow Review

See the dedicated "Workflow Review" subsection above (under "Sales Order Approval") for the full
rationale on why `SalesOrderApproval` exists alongside, not instead of, the Phase 1 Workflow module.

### Security Review

- Every new endpoint requires `[Authorize]` plus one of exactly the four policies this feature names
  (`Sales.Order.Submit/Approve/Reject/Override`), verified by
  `SalesOrderApprovalPermissionTests` (reflection over `[Authorize(Policy = ...)]` attributes - a
  regression here fails a test, not just a code review). `Sales.Order.Override` is confirmed to gate
  exactly one action.
- No new secrets, no new cross-module direct DB access - `IWorkflowService.ApproveAsync`/`RejectAsync`
  are additive HTTP calls through the existing port, same trust boundary as `StartApprovalAsync`.

### Definition of Done Review

- **Database**: `SalesOrderApproval`/`ApprovalStep`/`ApprovalHistoryEntry` tables in the `sales` schema;
  unique `(SalesOrderId)` on `SalesOrderApproval` (one approval per order); unique `(SalesOrderApprovalId,
  StepNumber)` on `ApprovalStep`; indexes on `CompanyId`/`Status`/`WorkflowInstanceId`. Soft delete via
  query filter, consistent with every other Sales aggregate.
- **Testing**: +33 tests this iteration (17 `SalesOrderApproval` domain unit tests, 8 repository
  integration tests, 5 `DefaultApprovalChainResolver` tests, 2 `SubmitSalesOrderForApprovalCommandHandler`
  workflow-orchestration tests with Moq, and permission-policy reflection tests covering all 8 approval
  endpoints). Solution-wide test count is now **283**, zero regressions, zero failures.
- **Migration**: `SalesOrderApprovalFeature` (creates the three new tables; drops `SalesOrder.WorkflowInstanceId`
  and its index, moving that concern to `SalesOrderApproval` where it now belongs).
- **Runtime verification**: `ERP.WebHost` boots cleanly with all 14 modules; `/health` returns Healthy;
  Swagger confirms all 8 `SalesOrderApprovalsController` routes plus the 2 `ApprovalsController` routes
  (inbox/dashboard) are registered. `frontend/` type-checks (`vue-tsc -b`) and builds (`vite build`)
  cleanly with the new Approval Inbox/Detail/Dashboard pages.
- No TODO/FIXME/stub left in source; every deferred item is listed above, not hidden.

## Self-review (Definition of Done) - Shipment

### DDD Review

- `Shipment` is a genuine Aggregate Root with real invariants (`EnsureStatus`, `EnsureEditable`,
  Carrier/TrackingNumber required-at-Ship checks) - not an anemic data holder. Child entities
  (`ShipmentLine`, `ShipmentHistoryEntry`) have `internal` constructors, only ever called from within
  the aggregate, matching every prior aggregate's shape.
- Deliberately modeled as a **new, separate aggregate** from `ShipmentRequest` rather than extending
  the existing one - `ShipmentRequest`'s own Definition of Done ("stops at Confirmed") was already met
  and shipped; retrofitting Picking/Packing/Carrier/Tracking onto it would have been a breaking change
  to a working feature for a fundamentally different concern (request vs. execution).
- Cross-module coordination follows the established pattern exactly: `Shipment` never mutates
  `StockItem`/`InventoryReservation` directly (different module, different aggregate) - it publishes a
  shared notification and lets Inventory's own aggregates decide how to apply it, the same boundary
  `SalesOrderApprovedReservationHandler` already established for Reservation.

### CQRS Review

- Commands (`CreateShipment`, `GeneratePickList`, `ConfirmPicking`, `ConfirmPacking`, `ShipOrder`,
  `CancelShipment`, `ConfirmDelivery`) never return query-shaped data beyond an id/void; Queries
  (`GetShipmentStatus`, `GetShipmentDetail`, `GetShipmentHistory`, `SearchShipments`,
  `GetShipmentDashboard`) never mutate. `IShipmentSearchReadStore`/`IShipmentDashboardReadStore` bypass
  the aggregate for list/aggregate projections, the same pattern as every Search/Dashboard query since
  Phase 2.
- All 7 commands implement `IAuditableCommand` and flow through the existing shared
  `LoggingBehavior -> ValidationBehavior -> AuditBehavior` MediatR pipeline - no bespoke audit code was
  written for this feature.

### Inventory Consistency Review

- **Stock only ever leaves the warehouse at the `Ship` transition** - every earlier status (Draft/
  Picking/Packing/ReadyToShip) is purely local to Sales, so `Cancel` before Shipped never needs an
  Inventory-side rollback; this is enforced structurally by `Shipment.Cancel()`'s own guard
  (`SHIPMENT_INVALID_TRANSITION` once Shipped), not by a separate compensating command.
- **`StockItem.Issue` decreases On-Hand and Reserved together, by the same amount** - `AvailableQuantity`
  (the computed On-Hand minus Reserved) is unaffected by a shipment, exactly matching "Shipment shall
  decrease On-Hand Quantity. Shipment shall consume Reserved Quantity." as two effects of one atomic
  domain operation, not two separately-sequenced steps that could partially fail.
- **Partial/Multiple Shipment cannot oversell an order line**: `CreateShipmentCommand` sums every
  non-Cancelled Shipment's quantity per `SalesOrderLineId` before accepting a new one
  (`SHIPMENT_QUANTITY_EXCEEDS_ORDERED`), and `InventoryStockIssueRequestedHandler` only ever issues up
  to what a Reservation's allocations actually cover (`StockItem.Issue` still throws
  `STOCK_ISSUE_EXCEEDS_RESERVED` if that were ever violated) - two independent checks at the Sales and
  Inventory boundary respectively.
- **"Release remaining reservation" fires only on the shipment that completes the order** - computed by
  summing shipped quantity across every Shipment for the Sales Order (including the one currently being
  shipped) against the order's own line quantities, not by assuming a single shipment always covers the
  whole order.

### Shipment Workflow Review

- The seven statuses (`Draft/Picking/Packing/ReadyToShip/Shipped/Delivered/Cancelled`) map one-to-one
  onto this feature's own required workflow list; each forward transition is its own domain method with
  an explicit `EnsureStatus` guard, so a skipped stage (e.g. calling `Ship` from `Picking`) fails loudly
  with `SHIPMENT_INVALID_TRANSITION` rather than silently succeeding.
  `Sales.Shipment.Confirm` deliberately gates three different transitions (Confirm Picking/Confirm
  Packing/Ship Order) rather than one, since all three are "confirm this stage is complete" actions at
  the same trust level - only Cancel and Deliver get their own dedicated policy, matching how the
  Sales Order Approval feature reserved `Sales.Order.Override` for exactly one action.
- No Workflow-module integration exists for Shipment (unlike Quotation/Sales Order Approval) - a
  Shipment's progression is warehouse-floor execution, not a multi-person approval decision, so the
  Workflow module's approval-instance model does not apply here; this is a deliberate non-integration,
  not a gap.

### Security Review

- Every new endpoint requires `[Authorize]` plus one of exactly the five policies this feature names
  (`Sales.Shipment.Create/Update/Cancel/Confirm/Deliver`) or the inferred Read policy, verified by
  `ShipmentPermissionTests` (reflection over `[Authorize(Policy = ...)]` attributes - a regression here
  fails a test, not just a code review). `Sales.Shipment.Deliver` and `Sales.Shipment.Cancel` are each
  confirmed to gate exactly one action.
- No new secrets; the new `IInventoryReservationValidationService` HTTP call goes through Inventory's
  own public REST API, the same trust boundary as every other cross-module validation port in this
  module.

### Definition Of Done Review

- **Database**: `Shipment`/`ShipmentLine`/`ShipmentHistoryEntry` tables in the `sales` schema; unique
  `(CompanyId, Code)` on `Shipment`; indexes on `TenantId`/`SalesOrderId`/`Status`/`TrackingNumber`. Soft
  delete via query filter, consistent with every other Sales aggregate. Inventory's own `inventory`
  schema gained `ReservationAllocation.FulfilledQuantity` (migration `AddStockIssueAndReservationFulfillment`).
- **Testing**: +39 tests this iteration (13 `Shipment` domain unit tests, 8 `StockItem`/
  `InventoryReservation` fulfillment unit tests in the Inventory module, 5 `ShipmentRepositoryTests`
  repository/round-trip tests including a genuine RowVersion-based Concurrency Test, and 13 permission-
  policy reflection tests covering every Shipment endpoint). Solution-wide test count is now **361**,
  zero regressions, zero failures.
- **Migration**: `AddShipment` (Sales, creates the three new tables) and
  `AddStockIssueAndReservationFulfillment` (Inventory, adds `FulfilledQuantity`).
- **Runtime verification**: `ERP.WebHost` boots cleanly with all 15 modules; `/health` returns Healthy;
  Swagger confirms all 12 `ShipmentsController` routes are registered (`GET /`, `GET /{id}`,
  `GET /{id}/status`, `GET /{id}/history`, `GET /dashboard`, `POST /`, `POST /{id}/pick-list`,
  `PATCH /{id}/confirm-picking`, `PATCH /{id}/confirm-packing`, `PATCH /{id}/ship`,
  `PATCH /{id}/confirm-delivery`, `PATCH /{id}/cancel`). `frontend/` type-checks (`vue-tsc -b`) and
  builds (`vite build`) cleanly with the new Shipment List/Create/Detail/Dashboard pages.
- No TODO/FIXME/stub left in source; every deferred item is listed above, not hidden.

## Self-review (Definition of Done) - Sales Return

### DDD Review

- `SalesReturn`'s core invariants (`EnsureEditable`, status-guarded transitions, reject-reason-required)
  were already correct from the earlier backend-only pass and were not touched - only the new
  `WarehouseId`/`WorkflowInstanceId` fields and `AttachWorkflowInstance` were added, the same minimal,
  additive change Quotation's own Workflow retrofit made.
- Cross-module coordination follows the established boundary: `SalesReturn` never mutates `StockItem`
  directly - `SalesReturnApprovedInventoryReturnHandler` publishes a shared notification and lets
  Inventory's own aggregate decide how to apply it.

### CQRS Review

- Commands (`CreateSalesReturn`, `SubmitSalesReturn`, `CancelSalesReturn`) never return query-shaped
  data beyond an id/void; `ApproveSalesReturn`/`RejectSalesReturn` were removed entirely rather than
  left dangling, since Workflow's own API now owns that decision. Queries (`GetSalesReturnById`,
  `SearchSalesReturns`, `GetSalesReturnDashboard`) never mutate.
- All 3 remaining commands implement `IAuditableCommand` and flow through the existing shared
  `LoggingBehavior -> ValidationBehavior -> AuditBehavior` MediatR pipeline.

### Security Review

- Every endpoint requires `[Authorize]` plus one of exactly the four policies this feature now uses
  (`Sales.Return.Read/Create/Submit/Update`), verified by `SalesReturnPermissionTests` (reflection over
  `[Authorize(Policy = ...)]` attributes, plus an explicit assertion that no Approve/Reject action
  exists on the controller at all - a regression here fails a test, not just a code review).
- No new secrets; the Warehouse validation call goes through the existing `IWarehouseValidationService`
  HTTP port, the same trust boundary as every other cross-module validation in this module.

### Definition Of Done Review

- **Database**: `SalesReturn` gained `WarehouseId` and `WorkflowInstanceId` columns plus an index on
  the latter (migration `AddSalesReturnWorkflowAndWarehouse`). No schema change was needed in Inventory
  - `InventoryStockReturnRequestedHandler` reuses `StockItem.Receive` as-is.
- **Testing**: +12 tests this iteration (2 `SalesReturn` domain unit tests for `AttachWorkflowInstance`,
  1 repository integration test for `GetByWorkflowInstanceIdAsync`, 7 permission-policy reflection
  tests including the no-Approve/Reject-action assertion, and 2 `InventoryStockReturnRequestedHandler`
  integration tests covering both the happy path and its lot-number idempotency guard). Solution-wide
  test count is now **373**, zero regressions, zero failures.
- **Migration**: `AddSalesReturnWorkflowAndWarehouse` (Sales). No Inventory-side migration was needed.
- **Runtime verification**: `ERP.WebHost` boots cleanly; `/health` returns Healthy; Swagger confirms
  `SalesReturnsController` now exposes exactly 6 routes (`GET /`, `GET /{id}`, `GET /dashboard`,
  `POST /`, `PATCH /{id}/submit`, `PATCH /{id}/cancel`) with Approve/Reject correctly absent.
  `frontend/` type-checks (`vue-tsc -b`) and builds (`vite build`) cleanly with the new Sales Return
  List/Create/Detail/Dashboard pages.
- No TODO/FIXME/stub left in source; every deferred item is listed above, not hidden.

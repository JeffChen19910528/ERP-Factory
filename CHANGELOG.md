# Changelog

All notable changes to this platform are recorded here, per docs/product/ROADMAP.md ("Update CHANGELOG.md after every phase").

## Security & performance assessment (2026-12-06)

See `docs/security/assessment-2026-12.md`: tenant isolation (global query filter), composite unit of work (fixes lost writes outside Finance), host startup fixes, JWT key validation, dependency CVE pins, storage path hardening, timing-safe login, read-side indexes/AsNoTracking/N+1 fixes.

## Phase 1 — Core Platform (2026-07-11)

Built per the Phase 1 scope in docs/product/ROADMAP.md, restricted to the 6 modules explicitly requested: **Identity, Permission, Role, Company, Department, Organization, Workflow, Notification, Audit**. Sales/Purchase/Inventory (Phase 3+) were explicitly excluded from this pass.

### Added

- **Solution foundation**: Clean Architecture skeleton (`ERP.SharedKernel`, `ERP.BuildingBlocks.Application/Api/Security`), CQRS pipeline (Logging → Validation → Audit), JWT + permission-based dynamic authorization, standardized API response envelope and exception handling.
- **Identity module**: Tenant, User (with Companies/Roles/Sessions), authentication (JWT login + refresh token rotation), PBKDF2 password hashing.
- **Permission module**: Role (with granted permissions), platform-wide PermissionDefinition catalog, cross-module permission resolution API.
- **Organization module**: Company (full Draft→PendingApproval→Active⇄Suspended→Inactive→Archived lifecycle per docs/specifications/core/Company.md), Department (unlimited-depth hierarchy).
- **Workflow module**: WorkflowDefinition (multi-level approval configuration), WorkflowInstance (the runtime approval state machine per docs/specifications/workflows/ApprovalWorkflow.md, with immutable history).
- **Notification module**: Notification (Pending/Sent/Failed-with-retry/DeadLettered), cross-module `NotificationRequested` event contract, Webhook delivery (real), Email/SMS/Push/Teams/Slack (logging placeholders pending real provider credentials).
- **Audit module**: immutable AuditLog, cross-module `AuditEntryRequested` event contract subscribed by every other module's command pipeline.
- **ERP.WebHost**: composes all 6 modules; verified to boot cleanly and serve all 50 REST endpoints (confirmed via Swagger) plus a `/health` endpoint.
- 6 EF Core migrations (`InitialCreate` per module, one schema each: `identity`, `permission`, `organization`, `workflow`, `notification`, `audit`).
- 110 automated tests (92 unit + 18 integration), all passing. One real bug (`WorkflowInstance.Resubmit()` not updating its own state) was caught and fixed by a unit test before merge.

### Known gaps (see each module's README for the full list)

- Formal specifications are missing for Tenant, Role/Permission, Department, Notification, and Audit — Phase 1 proceeded on inferred minimal shapes per the user's explicit instruction to continue; these should be authored and reconciled against what was actually built.
- No Frontend, Dashboard, Reports, or Excel/CSV import-export for any module — this pass was backend-only by request.
- No background job infrastructure (Workflow's timeout/escalation processor, Notification's retry sweep) — both have ready commands but nothing schedules them yet.
- No real SQL Server instance was available to run `dotnet ef database update` against; migrations were generated and validated via SQLite-backed integration tests instead.
- Currency/Language/Country/Timezone existence validation on Company is deferred to Phase 2 (Master Data), when those modules will actually exist.

## Phase 2 — Master Data (2026-07-11)

Built per the Phase 2 scope in docs/product/ROADMAP.md, restricted to the 7 modules explicitly requested: **Customer, Supplier, Product, Warehouse, Currency, Tax, Price List**. Customer was built first and established as the reference architecture — every other module in this phase follows its exact shape (private-ctor + `Create()` factory, enum-backed `Status` with explicit transition methods, owned child collections, one DomainEvent per transition, identical Domain/Application/Infrastructure/Api layering, identical test structure).

### Added

- **Customer module (reference)**: Draft→Active⇄Blocked, Active→Inactive→Archived lifecycle; CustomerType/CustomerCategory classification consumed by Sales' future credit/discount rules; CustomerAddress/CustomerContact owned collections; CreditLimit/CreditRating stored (not evaluated — Finance owns the credit decision per docs/knowledge/decision-tree/customer-credit-check.md).
- **Supplier module**: mirrors Customer; PaymentTermDays/SupplierRating replace CreditLimit/CreditRating (the AP side of the same relationship shape).
- **Product module**: ProductType (Inventory/Service/Digital), independent capability flags (IsSaleable/IsPurchasable/TrackInventory — orthogonal, not a state machine), ProductAlternateCode owned collection (barcodes/SKUs/aliases).
- **Warehouse module**: WarehouseZone owned collection, single default-warehouse-per-company invariant enforced across aggregate instances in one transaction, deactivation blocked while a warehouse is the default.
- **Currency module**: the first Tenant-owned (not Company-owned) module in Master Data — currency codes and rates are shared across a Tenant's Companies. Append-only CurrencyExchangeRate ("never overwrite historical rate" per docs/knowledge/finance/accounting-principles.md), `GetRateAsOf` public cross-module read.
- **Tax module**: TaxProfile with effective/expiry-ranged TaxRate (not point-in-time like Currency), `GetRateAsOf` public cross-module read.
- **PriceList module**: PriceListItem keyed on (ProductId, MinQuantity) for quantity-break pricing, `GetPrice` public cross-module read.
- **ERP.WebHost**: now composes all 13 modules (6 Core + 7 Master Data); verified to boot cleanly and serve all endpoints (confirmed via Swagger, 192KB spec) plus `/health`.
- 7 EF Core migrations (`InitialCreate` per module, all sharing the `master` schema, distinguished by table name per docs/standards/database-standard.md's schema list).
- 79 additional automated tests (61 unit + 18 integration) — solution total now 189, all passing.

### Known gaps (see each module's README for the full list)

- No specification files exist for any of the 7 modules (same gap pattern as Phase 1's Tenant/Role/Notification/Audit) — every business rule is inferred from docs/product/PRODUCT.md, docs/product/MODULES.md, and docs/standards/ plus the existing Sales knowledge docs (customer-credit-check.md, sales-domain-knowledge.md, discount.rule.md), documented per-module.
- **No cross-module existence validation between the 7 Master Data modules themselves** — Customer's PreferredCurrencyId/PreferredTaxProfileId, Product's CategoryId, PriceList's ProductId/CurrencyId are all unvalidated opaque Guids. Phase 1 established the pattern (Identity → Permission via HTTP) for validating cross-module references; it was not applied within Phase 2 and should be closed before Sales/Purchase (Phase 3+) start relying on this data.
- Product Category, Brand, and Unit (listed in docs/product/MODULES.md's Master Data group) were not built — out of the 7 modules explicitly requested.
- No Frontend, Dashboard, Reports, or Excel/CSV import-export for any module — backend-only by request.
- No real SQL Server instance was available to run `dotnet ef database update` against; migrations were generated and validated via SQLite-backed integration tests instead, same as Phase 1.

## Phase 3 — Sales (2026-07-11)

Built per the Phase 3 scope in docs/product/ROADMAP.md. Unlike Phase 1/2, Sales composes **four aggregates
(Quotation, SalesOrder, ShipmentRequest, SalesReturn) into one module** (`ERP.Modules.Sales.*`), following
Identity's precedent from Phase 1 rather than the one-module-per-aggregate shape used throughout Phase 2.

### Added

- **Quotation**: Draft→Submitted→Approved→Converted lifecycle (or Rejected/Cancelled/Expired); "not a legal commitment, does not reserve inventory" per docs/knowledge/sales/sales-domain-knowledge.md. `ConvertQuotationToSalesOrder` creates a new SalesOrder from an Approved quotation's header and lines.
- **SalesOrder** (the flagship): built directly against docs/specifications/usecases/sales/CreateSalesOrder.md's Business Rules — Customer must be Active, Product must be Active+Saleable, Products cannot repeat, Delivery Date >= Order Date, Quantity > 0, Price >= 0, Discount 0-100. Draft→PendingApproval→Approved→Closed lifecycle (or Rejected/Cancelled).
- **ShipmentRequest**: Sales owns the request only; "Inventory owns Reservation" — lifecycle stops at Confirmed since the Inventory module (Phase 5+) does not exist yet.
- **SalesReturn**: Sales owns the Return Request only; Inspection/Inventory Return/Credit Note belong to Inventory/Finance (not yet built).
- **Closed the Phase 2 cross-module validation gap**: `ICustomerValidationService`/`IProductValidationService`, implemented as HTTP calls to the Customer and Product modules' own public REST APIs (mirroring Identity's `HttpUserPermissionResolver`), validate Customer (Exists/Active) and every line's Product (Exists/Active/Saleable) before a SalesOrder is created — the first Master Data cross-reference validation built since Phase 1 established the pattern.
- **ERP.WebHost**: now composes all 14 modules (6 Core + 7 Master Data + Sales); verified to boot cleanly, serve `/health`, and register all 22 Sales REST endpoints (confirmed via Swagger).
- 1 EF Core migration (`InitialCreate`, dedicated `sales` schema — Quotation, QuotationLine, SalesOrder, SalesOrderLine, ShipmentRequest, ShipmentRequestLine, SalesReturn, SalesReturnLine).
- 42 additional automated tests (33 unit + 9 integration) — solution total now 231, all passing.

### Known gaps (see src/Modules/Sales/README.md for the full list)

- Workflow-engine integration is deferred — Approve/Reject are direct permission-gated commands rather than delegating to the Workflow module built in Phase 1; a cross-cutting integration pass is needed across every approval-bearing aggregate in the platform, not just Sales.
- Tax calculation is deferred — `TaxProfileId` is stored per line but `TaxAmount` is always 0 pending a call to the Tax module's `GetRateAsOf` API.
- Inventory Reservation choreography is not implemented — `SalesOrderApproved` is raised but no `InventoryReserveRequested` event is published, since Inventory (Phase 5+) does not exist and its consumption contract is unknown.
- Promotion, Customer Pricing, Sales Dashboard, and Sales Reports (listed in ROADMAP.md's Phase 3 module list) were not built — Promotion needs a Rule Engine that doesn't exist anywhere in the platform; Campaign was excluded entirely because module-boundary-standard.md assigns it to CRM, not Sales; Customer Pricing beyond Phase 2's PriceList has no formal spec; Dashboard/Reports follow the same "backend-only" gap as every prior phase.
- Warehouse/Currency/Tax Profile existence validation (also named in CreateSalesOrder.md's Preconditions) is not yet wired — only Customer/Product validation was closed this phase.

## Sales — Quotation feature complete (2026-07-11)

Continuing Phase 3 feature-by-feature per docs/product/ROADMAP.md's Sales development order (1. Quotation, 2. Sales Order, 3. Sales Order Approval, 4. Inventory Reservation, 5. Shipment, 6. Invoice Request, 7. Sales Return). This iteration completes feature 1 (Quotation) end-to-end — Domain, Application, Infrastructure, API, Frontend, Permission, Workflow, Validation, Tests, Documentation — and stops; features 2–7 are untouched.

### Added

- **Workflow integration for Quotation**: `SubmitQuotationCommand` now starts a real approval instance in the Workflow module (`IWorkflowService`/`HttpWorkflowService`, an HTTP call to `POST /api/v1/core/workflow`, mirroring the Customer/Product HTTP validation pattern) instead of a direct in-module Approve/Reject. `Quotation.WorkflowInstanceId` correlates the document to its running instance.
- **New shared contract** `ERP.BuildingBlocks.Application.Workflow.ApprovalOutcomeAnnounced`, published by Workflow's `ApproveWorkflowInstanceCommandHandler`/`RejectWorkflowInstanceCommandHandler` after saving — lets any module react to a final approval outcome without a compile-time reference to Workflow.Domain (same pattern as `AuditEntryRequested`/`NotificationRequested`). `QuotationWorkflowOutcomeHandler` consumes it and is now the *only* place `Quotation.Approve()`/`Reject()` are called from.
- **`QuotationsController` no longer exposes Approve/Reject** — those decisions go through Workflow's own `PATCH /api/v1/core/workflow/{id}/approve|reject`, using the `workflowInstanceId` field now on `QuotationDto`. Removed `ApproveQuotationCommand`/`RejectQuotationCommand`.
- **First frontend in the repository**: `frontend/` — Vue 3 + TypeScript + PrimeVue + Pinia + Axios (Vite). Login view, JWT-based auth store, a shared Axios client, and Quotation List/Create/Detail pages (Submit/Approve/Reject/Convert/Cancel). Established as the pattern for every subsequent Sales feature's UI, not a one-off. Type-checks and builds cleanly (`vue-tsc -b`, `vite build`).
- **Permission documentation**: confirmed no module in this codebase (including every Phase 1/2 module) has ever called `RegisterPermission` — this is a pre-existing, platform-wide gap, not something Quotation could fix alone. Documented the exact `Quotation.Read`/`Create`/`Update` codes that need registering via the existing Permission API before they can be granted to a Role.
- 1 additional EF Core migration (`AddQuotationWorkflowInstanceId`).
- 2 additional automated tests (1 unit, 1 integration, covering `AttachWorkflowInstance` and `GetByWorkflowInstanceIdAsync`) — solution total now 233, all passing, zero regressions.

### Known gaps (see src/Modules/Sales/README.md for the full list)

- `Workflow:Definitions:QuotationApproval` in appsettings.json is an empty placeholder — an administrator must create the actual WorkflowDefinition via Workflow's existing API and configure its id before Quotation submission will succeed.
- Frontend has no permission-aware UI (buttons key off document status only), no refresh-token rotation, no company-switch UI, and no test suite of its own yet (documented in frontend/README.md).
- SalesOrder/ShipmentRequest/SalesReturn still use direct Approve/Reject commands — their own Workflow integration is deferred to their turn in the development order (features 3, 5, 7).

## Sales — Sales Order feature complete (2026-07-11)

Continuing Phase 3 feature-by-feature. This iteration completes feature 2 (Sales Order) end-to-end — Domain, Application, Infrastructure, API/Swagger, Frontend, Permission, Workflow, Metadata, Rule-Engine stand-in, Audit, Localization, Validation, Tests, Documentation — per the user's explicit request, folding former feature 3 ("Sales Order Approval") into this pass since Workflow integration is part of Sales Order's own Definition of Done. Explicitly excluded (per instruction): Shipment, Inventory Reservation, Invoice, Sales Return, Credit Memo, Purchase, Inventory Module.

### Added

- **New `Percentage` Value Object** (`ERP.SharedKernel.ValueObjects.Percentage`, the platform's second VO after Identity's `Email`) replaces the raw `decimal` on `SalesOrderLine.DiscountPercentage` and the new `SalesOrder.DocumentDiscountPercentage`, mapped via EF Core's `HasConversion`.
- **Header-level discount** (`SalesOrder.DocumentDiscountPercentage`) alongside the existing line-level discount, per docs/metadata/document-types/sales-order.metadata.md's Discount Rules; `TotalAmount` now applies it and sums line tax, rather than just summing line totals.
- **Automatic order numbering**: `ISalesOrderNumberService`/`SalesOrderNumberService` generates `SO-{YYYY}-{000000}` (reset yearly, per metadata) — `Code` is no longer caller input on `CreateSalesOrderCommand` or `ConvertQuotationToSalesOrderCommand`.
- **Warehouse/Currency/Tax/PriceList integration**: `CreateSalesOrderCommand` now validates Warehouse (Exists/Active) and Currency (Exists/Active) via their own modules' APIs; resolves a line's `UnitPrice` from the order's `PriceListId` via the PriceList module's `GetPrice` when omitted; resolves and applies real per-line `TaxAmount` via the Tax module's `GetRateAsOf`. All four follow the same HTTP-validation pattern as Customer/Product, closing every remaining Preconditions gap from CreateSalesOrder.md for this feature.
- **Discount Rule Engine stand-in**: `IDiscountPolicyEvaluator`/`DefaultDiscountPolicyEvaluator` enforces docs/rules/sales/discount.rule.md's ceilings (Line 30%, Document 20%, Combined 35%, Customer-Category-keyed 10%/20%) — explicitly documented as not a real Rule Engine (none exists in the platform), but a swappable interface ready for one.
- **Workflow integration for Sales Order** (mirrors Quotation): `SubmitSalesOrderCommand` starts an approval instance (document type `SALES_APPROVAL`, metadata's literal Workflow Code); `SalesOrderWorkflowOutcomeHandler` consumes `ApprovalOutcomeAnnounced` and is the only place `SalesOrder.Approve()`/`Reject()` are called from. `SalesOrdersController` no longer exposes Approve/Reject — removed `ApproveSalesOrderCommand`/`RejectSalesOrderCommand`.
- **`AddSalesOrderLineCommand`** (new): lets a Draft order have lines added after creation, via the same `SalesOrderLineResolver` `CreateSalesOrderCommand` uses — backs the frontend's new Edit page.
- **Permission alignment**: `SalesOrdersController` policies corrected to the `Sales.Order.*` prefix verbatim from sales-order.metadata.md's Security section (previously a shorter, inconsistent `Sales.*`).
- **List filtering**: `SearchSalesOrdersQuery` gained a `status` parameter; the frontend List page filters by status alongside keyword search, with server-side pagination.
- **Frontend**: `frontend/src/modules/sales/sales-orders/` — List (search + status filter + pagination), Create, Detail (Submit/Approve/Reject via the shared `workflowApi`/Cancel/Close), and Edit (add lines to a Draft order) pages.
- **Permission-aware UI**: `useAuthStore` now decodes the JWT's `permission` claims client-side (`hasPermission`) and gates action buttons on Sales Order's pages and (retrofitted) Quotation's "New Quotation" button.
- **Localization scaffold**: `frontend/src/i18n/en.ts`, a flat message dictionary used by the Sales Order pages — establishes where strings should live for a real i18n library later.
- 1 additional EF Core migration (`SalesOrderFeatureComplete`).
- 11 additional automated tests (5 unit, 6 integration, covering `AttachWorkflowInstance`/`SetDocumentDiscount`/`ApplyLineTax`/`GetByWorkflowInstanceIdAsync`/`CountForYearAsync`) — solution total now **244**, all passing, zero regressions.

### Known gaps (see src/Modules/Sales/README.md for the full list)

- `Workflow:Definitions:SALES_APPROVAL` in appsettings.json is an empty placeholder — same provisioning step as Quotation's own workflow definition.
- Discount ceilings are hardcoded constants in `DefaultDiscountPolicyEvaluator`, not admin-configurable — a real Rule Engine module would make them so.
- Order numbering (`SalesOrderNumberService`) uses count-then-increment, which is not safe under concurrent order creation in the same company/year without a real DB sequence or retry loop.
- "Manual Price" permission enforcement (metadata.md: an explicit line `UnitPrice` should require a specific permission) is not implemented — any caller who can create a Sales Order can override the price.
- ShipmentRequest/SalesReturn still use direct Approve/Reject commands; their Workflow integration remains deferred to their own turn in the development order.

## Sales — Sales Order Approval feature complete (2026-07-11)

Implements a configurable, metadata-driven, multi-level/parallel-capable approval workflow for Sales Orders, superseding the simple Workflow-instance-only integration built in the previous iteration. Domain, Application, Infrastructure, Workflow integration, Metadata-driven chain resolution, Permission, REST API/Swagger, Frontend (Inbox/Detail/Timeline/Dialog/Dashboard), Audit, and Tests are all in scope for this pass; Shipment, Inventory Reservation, Invoice, Sales Return, Credit Memo, Purchase, and the Inventory module remain explicitly untouched.

### Added

- **New `SalesOrderApproval` aggregate** (`Domain/SalesOrderApprovals/`) — a dedicated, Sales-owned approval process per Sales Order, with `ApprovalStep` (StepNumber/Level/ApproverRole/Status/AssignedApproverId) and `ApprovalHistoryEntry` (immutable audit trail: Approver/Decision/Reason/Timestamp/PreviousStatus/NewStatus) as owned child collections.
- **Multi-level approval**: steps grouped by `Level`; the chain only advances once every step at the current level is Approved.
- **Parallel Approval Support**: steps sharing a `Level` form a parallel group — all must decide before the chain advances. Demonstrated concretely: Department and Company approval steps share a level when both are enabled.
- **Delegation**: `Delegate(stepNumber, toApproverId)` reassigns a step's approver and records history.
- **Escalation and Timeout**: `Escalate`/`MarkStepTimedOut` record history entries — manually triggered, since no scheduler or org-hierarchy service exists anywhere in this platform (same documented gap as Workflow module's own Phase 1 timeout/escalation processor).
- **Re-approval after modification**: `Resubmit(newSteps)` rebuilds the chain from a freshly-resolved routing while preserving all prior history, so the Approval Timeline reads as one continuous story across cycles.
- **Administrative Override**: `Sales.Order.Override`-gated bypass that force-concludes an approval, skipping remaining steps.
- **Metadata-driven, configurable chain resolution**: `IApprovalChainResolver`/`DefaultApprovalChainResolver` — Amount Approval (cumulative tiers from `Sales:Approval:AmountTiers`, default SalesManager≥0/Finance≥10000/CFO≥50000), Department Approval, Company Approval, and Role Approval (every step named by a configurable role code, never hardcoded), composing a genuinely Dynamic Approval Chain per order. Explicitly documented as a swappable stand-in for a real Rule Engine/Metadata module, not hardcoded business logic.
- **New Application commands**: `SubmitSalesOrderForApprovalCommand` (replaces the old direct `SubmitSalesOrderCommand`), `ApproveSalesOrderCommand`, `RejectSalesOrderCommand`, `RecallSalesOrderCommand`, `DelegateApprovalStepCommand`, `EscalateApprovalStepCommand`, `OverrideSalesOrderApprovalCommand`. New queries: `GetSalesOrderApprovalStatusQuery`, `GetSalesOrderApprovalHistoryQuery`, `SearchPendingApprovalsQuery` (Inbox), `GetApprovalDashboardQuery`.
- **Workflow Review**: `SalesOrderApproval` still integrates with the Phase 1 Workflow module for cross-cutting visibility (`IWorkflowService.StartApprovalAsync`, plus new `ApproveAsync`/`RejectAsync` to synchronize the outcome) — the linked WorkflowDefinition is expected to be single-level, since the real multi-level/parallel/delegation/escalation logic now lives in Sales. `SalesOrder.Approve()`/`Reject()` are still only ever called once `SalesOrderApproval` concludes — never decided by SalesOrder itself.
- **`SalesOrder.Recall()`**: new domain method (Pending Approval or Rejected → Draft) backing the submitter-withdrawal and reopen-for-editing flows.
- **`WorkflowInstanceId` moved from `SalesOrder` to `SalesOrderApproval`** — it belongs to the approval process, not the order header.
- **Permissions**: `Sales.Order.Submit`, `Sales.Order.Approve`, `Sales.Order.Reject`, `Sales.Order.Override` — verified by reflection-based permission tests against every approval endpoint.
- **REST API**: `SalesOrderApprovalsController` (`/api/v1/sales/orders/{id}/approval/{approve|reject|recall|delegate|escalate|override|status|history}`) and `ApprovalsController` (`/api/v1/sales/approvals/{pending|dashboard}`).
- **Frontend**: `frontend/src/modules/sales/approvals/` — Approval Inbox (Pending Approval List), Approval Detail (Steps + Timeline + Approve/Reject/Delegate/Escalate/Recall/Override dialogs), and Approval Dashboard (Pending/Approved/Rejected/Recalled counts, pending amount, average approval turnaround) pages.
- 1 additional EF Core migration (`SalesOrderApprovalFeature` — creates `SalesOrderApproval`/`ApprovalStep`/`ApprovalHistoryEntry` tables; drops `SalesOrder.WorkflowInstanceId`).
- 39 additional automated tests (17 `SalesOrderApproval` domain unit tests, 8 repository integration tests, 5 `DefaultApprovalChainResolver` tests, 2 Moq-based workflow-orchestration tests, 7 permission-policy reflection tests) — solution total now **283**, all passing, zero regressions.

### Known gaps (see src/Modules/Sales/README.md for the full list)

- Escalation/Timeout have no automation — manually-triggered only, same gap as Workflow module's own Phase 1 processor.
- The Approval Inbox is not filtered to the current user's specific role — visible to anyone with `Sales.Order.Approve`.
- Rejection is all-or-nothing (any single Rejected decision rejects the whole chain) — no N-of-M/quorum model.
- `Sales.Order.Override` bypasses the entire chain at once — no per-step override.
- ShipmentRequest/SalesReturn still have no Workflow integration at all — deferred to their own turn in the development order.

## Sales — Inventory Reservation feature complete (2026-07-11)

Implements feature 4 (Inventory Reservation) in a new, dedicated **Inventory module** rather than embedding inventory-ledger mechanics inside Sales — the user was explicitly asked how to scope this, since the literal requirements (On-Hand/Available quantity, Lot/Batch/Serial tracking, FIFO/FEFO allocation) belong to a separate module per `docs/standards/module-boundary-standard.md`, and chose "stand up a minimal Inventory module first". Domain, Application, Infrastructure, event-driven Sales integration, REST API/Swagger, Frontend (List/Detail/Dashboard), Permission, Audit, and Tests are all in scope; Shipment, Invoice Request, Sales Return, Purchase remain untouched.

### Added

- **New Inventory module** (`ERP.Modules.Inventory.{Domain,Application,Infrastructure,Api}`, `inventory` schema) — follows Sales' own precedent of multiple aggregates sharing one set of four projects.
- **`StockItem` aggregate** — one on-hand stock record per Product/Warehouse/Lot/Batch. `AvailableQuantity` is a computed property (`OnHandQuantity - ReservedQuantity`), never stored, so "Reservation shall decrease Available Quantity, shall NOT decrease On-Hand Quantity" holds structurally.
- **`InventoryReservation` aggregate** — `RequestLines` (what was asked), `Allocations` (what was actually reserved, possibly split across lots/warehouses — Multiple Warehouse Reservation), `History` (immutable audit trail). Supports Full and Partial Reservation, and two levels of reversibility: `Release`/`Cancel`/`Expire` (whole reservation) and `RollbackAllocation` (single allocation).
- **`IStockAllocationStrategy`/`FifoFefoAllocationStrategy`** — FIFO by default, FEFO whenever any candidate lot has an `ExpirationDate` (no per-Product perishability flag exists in this platform).
- **Event-driven Sales integration**: new shared contracts `ERP.BuildingBlocks.Application.Inventory.InventoryReservationRequested`/`InventoryReservationReleaseRequested` (same "shared contract, no compile-time cross-module Domain reference" pattern as `ApprovalOutcomeAnnounced`). `SalesOrderApprovedReservationHandler`/`SalesOrderCancelledReservationHandler` (new, in `Sales.Application`) publish them off the existing `SalesOrderApproved`/`SalesOrderCancelled` domain events — closing the "Inventory Reservation choreography is not implemented" gap flagged in every prior Sales README.
- **`IReservationAllocationService`** — one shared allocation loop used by both the direct `ReserveInventoryCommand` and the event-driven handler, so the two entry points cannot drift.
- **Cross-module HTTP validation**: `IProductValidationService`/`IWarehouseValidationService` (Inventory's own copies, HTTP calls to Product's/Warehouse's public APIs).
- **REST API**: `ReservationsController` (`/api/v1/inventory/reservations/*`) and `StockController` (`/api/v1/inventory/stock/*`, `/api/v1/inventory/dashboard`) — 10 routes, confirmed via Swagger after wiring `AddInventoryModule` into `ERP.WebHost`.
- **Permissions**: `Sales.Inventory.Read`/`Reserve`/`Release`/`Override` — verified by reflection-based permission tests against every endpoint.
- **Frontend**: `frontend/src/modules/inventory/reservations/` — Reservation List (status filter + pagination), Reservation Detail (combines Detail/Status/Warehouse-Allocation-View/Lot-Batch-Selection/Timeline into one page), and Inventory Dashboard (Reserved/Available/On-Hand Stock, Expired Reservations, Utilization, Warehouse Statistics).
- **ERP.WebHost**: now composes all 15 modules (6 Core + 7 Master Data + Sales + Inventory); verified to boot cleanly and serve `/health`. One real startup bug was caught and fixed: `AddHttpClient<TClient,TImpl>` keys registrations by type name only (ignoring namespace) — Inventory's own `IProductValidationService`/`IWarehouseValidationService` collided with Sales' identically-named ports, fixed by giving Inventory's HTTP clients explicit unique names.
- 1 EF Core migration (`InitialCreate`, dedicated `inventory` schema).
- 39 additional automated tests (20 unit — `StockItem`, `InventoryReservation`, `FifoFefoAllocationStrategy` — + 19 integration — repository round-trips, a RowVersion-based optimistic-concurrency test, and reflection-based permission tests) — solution total now **322**, all passing, zero regressions.

### Known gaps (see src/Modules/Inventory/README.md for the full list)

- No real Goods Receipt/Transfer/Adjustment workflow — `StockItem.Receive`/`ReceiveStockCommand` are a minimal, `Sales.Inventory.Override`-gated placeholder.
- "Modified orders trigger reservation recalculation" is N/A, not deferred — no Sales capability exists to modify an Approved (already-reserved) Sales Order.
- Reservation `Priority` is stored but not used to arbitrate between competing reservations for the same scarce stock — allocation is first-come-first-served.
- No background sweep expires reservations past their `ExpiresAt` — `Expire()` exists as a command but nothing schedules it, the same gap as Workflow's timeout/escalation processor and Sales' Quotation `ExpireIfPastDue`.
- Serial Number tracking is a plain string list, not a separate Serial Number aggregate/module.

## Sales — Shipment feature complete (2026-07-11)

Implements feature 5 (Shipment) — the physical fulfilment of an Approved and Reserved Sales Order — as a new `Shipment` aggregate distinct from the existing `ShipmentRequest` (which only records that a shipment was asked for and stops at Confirmed). Domain, Application, Infrastructure, event-driven Inventory integration, REST API/Swagger, Frontend (List/Create/Detail/Dashboard), Permission, Audit, and Tests are all in scope; Invoice Request, Sales Return, Purchase remain untouched.

### Added

- **New `Shipment` aggregate** (`Domain/Shipments/`, `sales` schema) — Draft → Picking → Packing → ReadyToShip → Shipped → Delivered, or Cancelled (reachable from every status before Shipped). Owns `ShipmentLine` (SalesOrderLineId/ProductId/Quantity) and `ShipmentHistoryEntry` (immutable audit trail: Action/Operator/Warehouse/Carrier/TrackingNumber/Status/Reason/Timestamp).
- **`Ship(carrierName, carrierService, trackingNumber, shippingCost, shipDate, estimatedDeliveryDate, actorId)`** — assigns Carrier/Tracking/Shipping Cost information and is the single point that triggers Inventory's stock issuance; every earlier status is purely local to Sales, so Cancel before Shipped never needs an Inventory-side rollback.
- **Partial/Multiple Shipment support**: `CreateShipmentCommand` sums every non-Cancelled Shipment's quantity per SalesOrderLine before accepting a new one, rejecting only if the combined total would exceed what was actually ordered.
- **New Inventory-side mechanics** (added specifically for this feature): `StockItem.Issue(quantity, actorId)` — decreases On-Hand and Reserved Quantity together, by the same amount ("Shipment shall decrease On-Hand Quantity. Shipment shall consume Reserved Quantity."); `ReservationAllocation.FulfilledQuantity`/`InventoryReservation.FulfillAllocation` — tracks how much of an allocation a Shipment has actually issued; `InventoryReservation.CompleteFulfillment` — "Shipment shall automatically release remaining reservation when shipment is completed".
- **New shared contract** `ERP.BuildingBlocks.Application.Inventory.InventoryStockIssueRequested` (same pattern as `InventoryReservationRequested`) — published by `ShipOrderCommandHandler` once Sales computes whether this is the final shipment for the order; consumed by the new `InventoryStockIssueRequestedHandler` in Inventory.Application.
- **New `IInventoryReservationValidationService` port** (Sales' own HTTP call to Inventory's `GET /reservations/by-source`) — backs "Only approved and reserved Sales Orders may create Shipment".
- **REST API**: `ShipmentsController` (`/api/v1/sales/shipments/*`) — 12 routes, confirmed via Swagger. Permission policies use the `Sales.Shipment.*` prefix (Create/Update/Confirm/Deliver/Cancel, plus inferred Read), following the dominant `Sales.Order.*`/`Sales.Inventory.*` convention rather than the older bare `Shipment.*` prefix already on `ShipmentRequestsController`.
- **Frontend**: `frontend/src/modules/sales/shipments/` — Shipment List (status filter + pagination), Shipment Create, Shipment Detail (combines Timeline/Status/Picking-Screen/Packing-Screen/Carrier-Selection/Tracking-Number/Delivery-Confirmation into one page), and Shipment Dashboard (Pending Shipment/Picking Tasks/Packing Tasks/Today's Shipments/Delayed Shipments/Delivered Orders).
- 2 EF Core migrations (`AddShipment` in Sales; `AddStockIssueAndReservationFulfillment` in Inventory).
- 39 additional automated tests (13 `Shipment` domain unit tests, 8 `StockItem`/`InventoryReservation` fulfillment unit tests, 5 repository/round-trip tests including a RowVersion-based Concurrency Test, 13 permission-policy reflection tests) — solution total now **361**, all passing, zero regressions.

### Known gaps (see src/Modules/Sales/README.md's Shipment section for the full list)

- `SalesOrderStatus` was not extended with `InventoryReserved`/`PartiallyShipped`/`FullyShipped` states — shipment progress is tracked entirely on the new `Shipment` aggregate rather than mirrored onto the SalesOrder itself.
- `SalesOrder.Cancel()` still does not check for an active/Shipped Shipment before allowing cancellation — the Cancellation Strategy tightening flagged in every prior Sales README remains open.
- Shipment does not validate Product existence/Saleable status (only Warehouse, this feature's named business rule) — a line's ProductId is trusted from Sales Order creation.
- No specification/metadata document exists for Shipment, same gap-handling approach as ShipmentRequest/SalesReturn/Quotation before it.

## Sales — Sales Return feature complete (2026-07-11)

Per docs/product/ROADMAP.md's actual Phase 3 module order (Quotation → Sales Order → Shipment → **Sales Return** → Promotion → Campaign → Customer Pricing → Sales Dashboard → Sales Reports), this iteration completes Sales Return — closing the gap left by an earlier backend-only pass (Draft→Submitted→Approved/Rejected/Cancelled with no Workflow integration and no frontend). Adds Workflow integration (mirroring Quotation), Frontend (List/Create/Detail/Dashboard), and closes the "Inventory Return" step of "Return Request → Inspection → Inventory Return → Credit Note → Accounting" now that Inventory exists. Promotion, Campaign, Customer Pricing, Sales Dashboard, Sales Reports, and Finance's Credit Memo/Accounting remain untouched.

### Added

- **`SalesReturn` gained `WarehouseId`** (required at creation, validated via the existing `IWarehouseValidationService` — "Warehouse Validation") **and `WorkflowInstanceId`/`AttachWorkflowInstance`** (identical shape to Quotation's own Workflow fields) — the aggregate's already-correct Draft/Submit/Approve/Reject/Cancel lifecycle was not otherwise touched.
- **Workflow integration**: `SubmitSalesReturnCommand` now starts an approval instance (`IWorkflowService.StartApprovalAsync("SalesReturnApproval", "Sales.SalesReturn", ...)`); `SalesReturnWorkflowOutcomeHandler` (new) consumes `ApprovalOutcomeAnnounced` and is the only place `SalesReturn.Approve()`/`Reject()` are called from. `ApproveSalesReturnCommand`/`RejectSalesReturnCommand` and their controller actions were removed — approval now goes through the Workflow module's own API, the same restructuring Quotation underwent.
- **Permission rename**: `Sales.Return.Read/Create/Submit/Update` replaces the older bare `Return.*` prefix (including the now-removed `Return.Approve`), matching the dominant `Sales.Order.*`/`Sales.Shipment.*` convention.
- **New Inventory-side integration**: `ERP.BuildingBlocks.Application.Inventory.InventoryStockReturnRequested` (third shared contract alongside `InventoryReservationRequested`/`InventoryStockIssueRequested`) — published by `SalesReturnApprovedInventoryReturnHandler` off the existing `SalesReturnApproved` domain event; consumed by the new `InventoryStockReturnRequestedHandler` (Inventory.Application), which receives returned goods as a new, distinctly-lotted `StockItem` (`StockItem.Receive`, lot number `RETURN-{SalesReturnId}` doubling as an idempotency key). Inspection has no dedicated concept anywhere in this platform (documented simplification); Credit Note/Accounting remain Finance's, which does not exist yet.
- **`GetSalesReturnDashboardQuery`** (new) — Pending Approval/Approved/Rejected/Cancelled counts and pending/approved total amounts, backing FUNCTIONS.md's "Return Dashboard" function.
- **REST API**: `SalesReturnsController` now exposes 6 routes (`GET /`, `GET /{id}`, `GET /dashboard`, `POST /`, `PATCH /{id}/submit`, `PATCH /{id}/cancel`) with Approve/Reject correctly absent — confirmed via Swagger.
- **Frontend**: `frontend/src/modules/sales/sales-returns/` — Sales Return List (keyword search + pagination), Sales Return Create, Sales Return Detail (Submit/Cancel plus Approve/Reject via the shared `workflowApi`, the same pattern `QuotationDetailView` established), and a Return Dashboard page.
- 1 EF Core migration (`AddSalesReturnWorkflowAndWarehouse`, Sales schema). No Inventory-side migration was needed.
- 12 additional automated tests (2 `SalesReturn` domain unit tests for `AttachWorkflowInstance`, 1 repository integration test for `GetByWorkflowInstanceIdAsync`, 7 permission-policy reflection tests including an explicit no-Approve/Reject-action assertion, 2 `InventoryStockReturnRequestedHandler` integration tests covering the happy path and its lot-number idempotency guard) — solution total now **373**, all passing, zero regressions.

### Known gaps (see src/Modules/Sales/README.md's Sales Return section for the full list)

- "Inspection" has no dedicated concept anywhere in this platform — Approve publishes `InventoryStockReturnRequested` directly, with no separate inspection step/aggregate to pass through first.
- Credit Memo Request and Accounting remain unimplemented — both are Finance's (Phase 6, does not exist yet); Sales Return's own scope correctly stops at "Inventory Return".
- `Workflow:Definitions:SalesReturnApproval` in appsettings.json is an empty placeholder — same provisioning step as Quotation's own workflow definition.
- `ShipmentRequest` still has no Workflow integration and remains superseded by `Shipment` for anything beyond the initial request — out of scope for this iteration.

## Platform — Rule Engine Foundation complete (2026-07-12)

PROGRESS.md's Platform Modules "Pending" list and Technical Debt both named "Rule Engine Foundation" as the top unresolved platform item — required before Sales' Promotion feature and named by BACKLOG.md's #1 High Priority entry. This iteration builds the foundation module end to end (Domain/Application/Infrastructure/Api, tests, Host wiring, documentation). It deliberately does not wire the engine into Sales, does not build Promotion/Customer Pricing, and does not add any dynamic expression/scripting evaluation mechanism — see Known gaps.

### Added

- **New Core module `ERP.Modules.RuleEngine`** (`src/Modules/Core/RuleEngine/`, schema `ruleengine`) — mirrors Tax's aggregate-root-plus-owned-child-collections structure and Workflow's Tenant-owned scope.
- **`RuleDefinition` aggregate** — `Code`/`Name`/`Category`/`Description`/`Priority`/`Version`/`EffectiveFrom`/`EffectiveTo`, state machine `Draft → Active ↔ Inactive → Archived`, owned collections `RuleCondition` (Field/Operator/Value, AND-combined) and `RuleAction` (ActionType/TargetField/Value). `Activate()` requires at least one condition and one action. `CreateNewVersion()` produces a new Draft with `Version + 1`, copying conditions/actions from an Active/Inactive source.
- **Closed operator set**: `RuleOperator` enum (`Equals`/`NotEquals`/`GreaterThan`/`GreaterThanOrEqual`/`LessThan`/`LessThanOrEqual`/`Contains`/`In`), evaluated via a plain switch statement in the new `RuleEvaluationEngine` — no dynamic expression evaluation, no `System.Linq.Dynamic`, no Roslyn scripting, no `eval` (security-standard.md/OWASP).
- **"At most one Active version per Code" invariant** — enforced at the Application layer in `ActivateRuleDefinitionCommandHandler` (check-then-deactivate-then-activate within one unit of work), the same pattern as Warehouse's "one default warehouse per company" invariant. The database only enforces uniqueness on `(TenantId, Code, Version)`.
- **`IRuleEvaluationEngine`** — pure, deterministic, no-I/O evaluator generalizing the same shape as Sales' `DefaultDiscountPolicyEvaluator`: given Active, effective-dated `RuleDefinition`s for a Category and a runtime context, returns matched rules in Priority order plus the merged actions.
- **Application**: Commands `CreateRuleDefinition`, `UpdateRuleDefinition` (Draft only), `ActivateRuleDefinition`, `DeactivateRuleDefinition`, `ArchiveRuleDefinition`, `CreateNewRuleVersion`; Queries `GetRuleDefinitionById`, `SearchRuleDefinitions` (paginated), `EvaluateRules` (the public cross-module "Runtime Evaluation" read, mirroring Tax's `GetRateAsOf`/PriceList's `GetPrice`). Every mutating command is `IAuditableCommand`.
- **REST API**: `RuleDefinitionsController` (`/api/v1/core/rule-definitions/*`, CRUD + activate/deactivate/archive/new-version) and `RuleEvaluationController` (`POST /api/v1/core/rule-engine/evaluate`), gated by `RuleEngine.Read/Create/Update/Activate/Deactivate/Archive/Evaluate`.
- 1 EF Core migration (`InitialCreate`, `ruleengine` schema, `RuleDefinition`/`RuleCondition`/`RuleAction` tables).
- **ERP.WebHost**: composes the new module (`AddRuleEngineModule`, controller `AddApplicationPart`); verified to build cleanly with 0 warnings, 0 errors alongside all 16 existing modules.
- 55 new automated tests (38 unit — full `RuleDefinition` lifecycle including invalid transitions, and `RuleEvaluationEngine` covering every operator, AND-combination, priority ordering, effective-date filtering, and the no-match case — + 17 integration — SQLite-backed repository round-trip including owned collections, the "at most one Active version per Code" invariant, and reflection-based permission-policy tests) — solution total now **428**, all passing, zero regressions.
- Fixed a pre-existing PROGRESS.md staleness bug: Phase 3's "Remaining Features" checklist still listed "Sales Return" as unchecked even though this file already documents it complete (2026-07-11); moved it into "Completed Features" with a note.

### Known gaps (see src/Modules/Core/RuleEngine/README.md for the full list)

- **Not wired into Sales** — `DefaultDiscountPolicyEvaluator`/`IDiscountPolicyEvaluator` are untouched; replacing the hardcoded discount-ceiling policy with `EvaluateRulesQuery` calls is future work, not part of this pass.
- **No dynamic action dispatch** — `RuleAction` is an opaque `(ActionType, TargetField, Value)` triple; this module does not itself apply actions to any business document, only returns them for the caller to interpret.
- **Frontend admin pages, Dashboard, Reports not built** — backend-only, following the same precedent as every other recent module-foundation pass.
- **No background re-evaluation or rule-change notification** — consumers must re-query `EvaluateRulesQuery` at evaluation time; activating a new version does not push to any in-flight process.
- **No date/time-typed conditions** — numeric operators parse both sides as `decimal`; a date comparison must be pre-formatted by the caller into a numeric or lexicographically-comparable string.

## Platform Hardening — Production Infrastructure (2026-07-12)

PROGRESS.md's Phase 3.4 ("Platform Foundation Wave 2: Production Readiness") was `Not Started` with a Chief
Architect review (2026-07-12) noting the platform had zero deployment artifacts, no real message bus, no
scheduler, and only a bare Serilog-console + `/health` endpoint. This pass is pure platform/infrastructure
work — no business module was touched. Scope, per the explicit request: Dockerfile, Docker Compose, RabbitMQ,
Redis, Background Scheduler, OpenTelemetry, Prometheus metrics, Health Checks, structured logging, GitHub
Actions CI/CD, and a repo-root solution file. Nothing under `src/Modules/**` or `tests/**` was modified; every
change lives in `src/Host/ERP.WebHost`, three new `src/Shared` projects, or repo-root tooling files.

### Added

- **`ERP.slnx`** (repo root, already existed from an earlier pass) extended with the 6 `RuleEngine`
  src/test projects it was missing — now covers all 101 existing `src/`+`tests/` `.csproj` files, one command
  for build/test/CI.
- **`ERP.BuildingBlocks.Messaging`** (new shared project) — `IIntegrationEvent`/`IIntegrationEventPublisher`
  abstraction backed by MassTransit + RabbitMQ, wired via `services.AddErpMessaging(configuration)` (matches
  the `AddErpSecurity` naming convention). Adds a RabbitMQ health check (`ready` tag). Deliberately does not
  migrate any existing in-process MediatR cross-module event (`ApprovalOutcomeAnnounced`,
  `InventoryReservationRequested`, etc.) — those are untouched; this is new, additive infrastructure for
  future adoption.
- **`ERP.BuildingBlocks.Caching`** (new shared project) — `IDistributedCache` via StackExchange.Redis, wired
  via `services.AddErpCaching(configuration)`. Adds a Redis health check (`ready` tag). No module's queries
  were changed to use this cache.
- **`ERP.BuildingBlocks.Observability`** (new shared project) — `services.AddErpObservability(configuration)`
  wires OpenTelemetry tracing (ASP.NET Core, HttpClient, EF Core instrumentation) and metrics (+ runtime
  instrumentation), exporting via OTLP when `OpenTelemetry:OtlpEndpoint` is configured, otherwise falling back
  to the console exporter so local dev never needs a collector. `AddErpEnrichers` (Serilog extension) adds
  machine name, environment name, and OpenTelemetry trace/span correlation (`Serilog.Enrichers.Span`, reading
  `Activity.Current`) so a log line and a distributed trace can be cross-referenced by TraceId, plus an
  optional CLEF/compact-JSON console format (`Logging:JsonConsole`). `MapErpObservability()` exposes the
  Prometheus scrape endpoint (`/metrics`).
- **Background Scheduler**: Hangfire (chosen over Quartz — SQL-Server-backed storage matches the platform's
  existing SQL Server target with zero new infrastructure, and its dashboard gives free operational
  visibility Quartz doesn't ship out of the box), reusing `ConnectionStrings:Default` with its own `hangfire`
  schema. Dashboard at `/hangfire`, gated by a new `HangfireDashboardAuthorizationFilter` requiring the
  existing JWT-authenticated permission claim `Scheduler.Dashboard.View` (`Module.Resource.Action` format per
  security-standard.md — no module change needed since `PermissionPolicyProvider` resolves any permission
  string dynamically). One demonstration recurring job (`HeartbeatJob`, 5-minute cadence, logs and returns) is
  registered to prove the scheduler runs — it does not call into Workflow/Notification/Inventory's
  escalation/retry/expiry commands, which remain unscheduled.
- **Health Checks**: `/health` (backward compatible, now includes every registered check), plus new
  `/health/ready` (SQL Server, RabbitMQ, Redis — `ready`-tagged) and `/health/live` (process self-check) split,
  using `AspNetCore.HealthChecks.SqlServer`/`.Rabbitmq`/`.Redis` and `AspNetCore.HealthChecks.UI.Client`'s
  response writer for consistent JSON.
- **`Dockerfile`** (repo root) — multi-stage build (`mcr.microsoft.com/dotnet/sdk:10.0` → `.../aspnet:10.0`),
  runs as the runtime image's built-in unprivileged `$APP_UID` user (not root). **`.dockerignore`** excludes
  `bin/`/`obj/`/`node_modules/`/tests/docs/etc.
- **`docker-compose.yml`** (repo root) — `webhost` (built from the new Dockerfile), `sqlserver`
  (`mssql/server:2022-latest`), `rabbitmq` (management image), `redis`, `prometheus` (scraping `webhost:8080/metrics`
  per the new `prometheus.yml`), and `jaeger` (all-in-one, OTLP receiver on 4317, UI on 16686) for local trace
  visualization. Secrets come from a new `.env` (gitignored pattern — `.env.example` is the checked-in
  template) via `${VAR:?must be set}` interpolation, never hardcoded.
- **`.github/workflows/ci.yml`** — on push/PR to `main`: restore + build `ERP.slnx`, `dotnet test` across it
  (fails the workflow on any failure, uploads `.trx` results), then a second job doing `docker build` against
  the new Dockerfile to catch Dockerfile breakage independently.

### Verified

- `dotnet build ERP.slnx` — 0 warnings, 0 errors (all 101 projects, including the 3 new shared projects).
- `dotnet test ERP.slnx` — **428/428 passing**, 0 failures, 0 regressions (unchanged from before this pass —
  no module or existing test was touched, and nothing in this pass is exercised by `dotnet test` since no
  module code changed).
- Docker was available in this sandbox: `docker build` on the new Dockerfile succeeded; `docker compose config`
  validated the compose file; `docker compose up` was run for `sqlserver`/`rabbitmq`/`redis` and all three
  reached a healthy state.
- **Real SQL Server migration run**: `dotnet ef database update` was executed against the containerized SQL
  Server 2022 for the Identity module and succeeded — confirmed via `INFORMATION_SCHEMA.TABLES` that the
  `identity` schema and its `Tenant`/`User`/`UserCompany`/`UserRole`/`UserSession`/`__EFMigrationsHistory`
  tables were created. This closes the "SQLite-only validated" risk repeated in every prior phase's
  changelog, at least for one module. Every module's `IDesignTimeDbContextFactory` hardcodes
  `Trusted_Connection=True` (Windows Integrated Auth), which the Linux SQL Server container doesn't support;
  the run used `dotnet ef database update --connection "<sql-auth connection string>"` to override it without
  touching any module file (out of scope). All verification containers/images/volumes were torn down
  afterward; nothing was left running.

### Known gaps

- **RabbitMQ/Redis are wired and health-checked but fully demonstration-only** — no existing module's
  cross-module event or query has been migrated onto either. `IIntegrationEventPublisher` and
  `IDistributedCache` are available for future adoption, not yet adopted.
- **The scheduler runs nothing business-real** — the Workflow escalation sweep, Notification retry sweep, and
  Inventory reservation-expiry logic named in PROGRESS.md's original gap list are still not scheduled; only
  the infra-proving `HeartbeatJob` is registered. Wiring a real job to a business command was explicitly
  out of scope for this pass.
- **`Scheduler.Dashboard.View` is not seeded into the Permission module's `PermissionDefinition` catalog** —
  the dynamic `PermissionPolicyProvider` accepts it as-is (no pre-registration required), but no Role has been
  granted it yet; an operator must grant it manually via the existing Permission API before anyone can reach
  `/hangfire`.
- **No lint or dependency/security-scan CI gate** — `ci.yml` covers restore/build/test/docker-build only, per
  the DevOps Baseline's CI/CD sub-scope; static analysis and CVE scanning were not added.
- **Attachment/Document Storage and Security Hardening (MFA/OIDC/Argon2id/rate limiting/CORS/security
  headers)** — both explicitly out of scope for this pass, remain unchecked in PROGRESS.md's Phase 3.4.
- **`docker-compose.yml`'s Redis has no authentication configured** — acceptable for local/dev compose, not
  representative of a hardened production deployment (which would front it with a managed/authenticated
  Redis instance).
- Existing modules' `IDesignTimeDbContextFactory` implementations still hardcode `Trusted_Connection=True`;
  making them container-friendly (e.g. reading from environment/args) would need module-file edits and was
  correctly left untouched per this task's scope boundary.

## Sales — Invoice Request feature complete (2026-07-12)

First feature of Phase 3.1 ("Sales Completion"), now that Rule Engine Foundation is done. Implements a new
`InvoiceRequest` aggregate — Sales' request for Finance to invoice a Shipped/Delivered Sales Order, and the
source document Finance's future Accounts Receivable (Phase 7, does not exist yet) will consume, per the
Chief Architect roadmap review recorded in PROGRESS.md. Domain, Application, Infrastructure, Api, Frontend,
Permission, Workflow integration, Audit, and Tests are all in scope; this aggregate's own lifecycle
deliberately stops at Draft → Submitted → Approved/Rejected/Cancelled — no GL posting, invoice-numbering-
that-implies-real-invoicing, or payment step was invented. Customer Pricing, Promotion, and Commission
(the remaining three Phase 3.1 features) are untouched.

### Added

- **New `InvoiceRequest` aggregate** (`Domain/InvoiceRequests/`, `sales` schema) alongside Quotation/
  SalesOrder/ShipmentRequest/Shipment/SalesReturn in the same `ERP.Modules.Sales.*` projects — no new
  module, following this platform's existing precedent. Fields: `SalesOrderId`, `ShipmentId` (the
  specific fulfilling Shipment), `CustomerId`, `CurrencyId`, an owned `InvoiceRequestLine` collection
  (`SalesOrderLineId`/`ProductId`/`Quantity`/`UnitPrice`/`LineAmount`), computed `RequestedAmount`, and
  `WorkflowInstanceId`/`AttachWorkflowInstance` (identical shape to Quotation/SalesReturn's own Workflow
  fields). One domain event per transition.
- **Workflow integration, built correctly from the start** (the pattern Quotation/SalesReturn had to be
  retrofitted into): `SubmitInvoiceRequestCommand` starts an approval instance
  (`IWorkflowService.StartApprovalAsync("InvoiceRequestApproval", "Sales.InvoiceRequest", ...)`);
  `InvoiceRequestWorkflowOutcomeHandler` (new) consumes `ApprovalOutcomeAnnounced` and is the only place
  `InvoiceRequest.Approve()`/`Reject()` are called from — there is no Approve/Reject command or
  controller action anywhere in this feature.
- **Shipped-quantity ceiling**: `CreateInvoiceRequestCommand` validates that the requested quantity per
  line, combined with everything already requested by prior non-Cancelled Invoice Requests for the same
  Sales Order line, does not exceed the quantity actually shipped for that line — the same ceiling
  pattern `CreateShipmentCommandHandler` already established against the *ordered* quantity, applied
  here against the *shipped* quantity instead. New `IInvoiceRequestRepository.GetBySalesOrderIdAsync`
  and reuse of the existing `IShipmentRepository.GetBySalesOrderIdAsync` back the check.
- **"Only a Shipped or Delivered Shipment may back an Invoice Request"** — validated via the existing,
  in-module `IShipmentRepository` (direct repository access, same aggregate group — no HTTP hop needed).
- **Currency validation** via the existing `ICurrencyValidationService` (the same port Sales Order
  already uses) — Exists/Active, before a request can be created.
- **REST API**: `InvoiceRequestsController` (`/api/v1/sales/invoice-requests`) — `GET /`, `GET /{id}`,
  `POST /`, `PATCH /{id}/submit`, `PATCH /{id}/cancel` — 5 routes, matching `SalesReturnsController`'s
  own shape, with Approve/Reject correctly absent.
- **Permissions**: `Sales.InvoiceRequest.Read/Create/Submit/Cancel`, plus a reserved
  `Sales.InvoiceRequest.Update` for a future edit-while-Draft endpoint that does not exist in this pass.
- **Frontend**: `frontend/src/modules/sales/invoice-requests/` — Invoice Request List (keyword search +
  status filter + pagination), Invoice Request Create, and Invoice Request Detail (Submit/Cancel plus
  Approve/Reject via the shared `workflowApi`, the same pattern `SalesReturnDetailView` established). No
  dashboard page for this pass, per PROGRESS.md's Phase 3.3 sequencing.
- 1 EF Core migration (`AddInvoiceRequest`, `sales` schema).
- 29 additional automated tests (14 `InvoiceRequest` domain unit tests covering the full lifecycle and
  every invalid transition, 4 `CreateInvoiceRequestCommandHandler` Moq-based tests covering the happy
  path and the shipped-quantity-ceiling/shipment-status rules, 5 repository integration tests including
  a RowVersion-based concurrency test, 6 permission-policy reflection tests including an explicit
  no-Approve/Reject-action assertion) — solution total now **457**, all passing, zero regressions.

### Known gaps (see src/Modules/Sales/README.md's Invoice Request section for the full list)

- Finance does not exist (Phase 7) — an Approved Invoice Request is not consumed by anything yet; it
  simply sits Approved as the intended future AR source document.
- `Workflow:Definitions:InvoiceRequestApproval` in appsettings.json is an empty placeholder — same
  provisioning step every other Workflow-integrated Sales feature needs.
- `Sales.InvoiceRequest.Update` is a documented permission code with no bound endpoint in this pass.
- No dashboard/report query was built for this pass — deferred to Phase 3.2's shared Dashboard Framework
  rather than a one-off, per that sub-phase's own stated purpose.
- The shipped-quantity ceiling aggregates across every Shipment for the Sales Order, not scoped strictly
  to the one `ShipmentId` an Invoice Request references — matching `CreateShipmentCommandHandler`'s own
  aggregate-across-siblings ceiling semantics rather than a narrower per-Shipment interpretation.
- Customer Pricing, Promotion, and Commission — the remaining three Phase 3.1 features — are untouched.

## Sales — Customer Pricing feature complete (2026-07-12)

Second feature of Phase 3.1. Implements a new `CustomerPrice` aggregate — the administratively-managed
record of a per-Customer/Product price override (a fixed `UnitPrice` or a `DiscountPercentage`) — and,
per the user's explicit, non-negotiable requirement ("do not hardcode business rules... use Rule Engine
Foundation for configurable pricing rules"), delegates the runtime decision of *which* override actually
wins when a Sales Order line is priced to the Rule Engine module rather than a hardcoded comparison.
Domain, Application, Infrastructure, Api, Frontend, Permission, and Tests are all in scope; Invoice
Request (feature 1, done) was not touched, and Promotion/Commission (features 3/4) remain untouched.

### Added

- **New `CustomerPrice` aggregate** (`Domain/CustomerPrices/`, `sales` schema) alongside the other Sales
  aggregates in the same `ERP.Modules.Sales.*` projects — no new module, per
  docs/standards/module-boundary-standard.md's "Sales owns... CustomerPrice". Fields: `CustomerId`,
  `ProductId`, `PricingType` (FixedPrice/DiscountPercentage), `UnitPrice` or `DiscountPercentage` (the
  latter using the shared `Percentage` value object Sales Order introduced), `EffectiveFrom`/`EffectiveTo`,
  `Priority`, `Status` (Draft → Active ⇄ Inactive → Archived, matching PriceList/TaxProfile's own shape),
  and `RuleDefinitionId` — the linchpin of this feature's Rule Engine integration (see below). One domain
  event per transition.
- **The Rule Engine integration design landed on** (the "recommended design" from the design review,
  confirmed achievable after reading Rule Engine's actual command surface): Activating a `CustomerPrice`
  calls Rule Engine's own public HTTP command API (`POST /api/v1/core/rule-definitions` with inline
  Conditions/Actions, then `PATCH .../activate`) to create-and-activate a mirrored `RuleDefinition`
  (Category `"Sales.CustomerPricing"`, one `Equals` Condition each on `CustomerId`/`ProductId`, one
  `SetValue` Action on `TargetField` `"UnitPrice"` or `"DiscountPercentage"`, `Priority` and
  `EffectiveFrom`/`EffectiveTo` copied verbatim onto the `RuleDefinition`'s own fields). The returned
  `RuleDefinitionId` is recorded on the `CustomerPrice` so Deactivate/Archive can mirror the same
  transition onto the same `RuleDefinition` (never creating a duplicate on re-Activation). At Sales Order
  line-pricing time, `SalesOrderLineResolver` (additive change only) calls the new
  `ICustomerPricingResolver`, which asks Rule Engine's own `EvaluateRulesQuery`
  (`POST /api/v1/core/rule-engine/evaluate`) with a context of `CustomerId`/`ProductId`/
  `CustomerCategory`/`ProductCategory`/`Quantity`/`OrderDate` for Category `"Sales.CustomerPricing"` — the
  highest-priority matching rule's action (a `UnitPrice` override replaces the PriceList-resolved price
  outright; a `DiscountPercentage` action is applied on top of it) is the *only* mechanism that decides
  the winner. `CustomerPrice`'s own repository/table remains the human-editable source of truth and audit
  trail an administrator works with; Rule Engine is the runtime decision engine. This is documented in
  detail in `CustomerPrice.cs`'s own doc comment, `ActivateCustomerPriceCommandHandler`'s doc comment, and
  `src/Modules/Sales/README.md`'s new Customer Pricing section. The fallback design the review also
  permitted (Sales asking Rule Engine to arbitrate directly among `CustomerPrice` candidates) was **not**
  needed — Rule Engine's `Create` endpoint already accepts inline Conditions/Actions in one call, making
  the per-record-mirrored-`RuleDefinition` design cleanly achievable as originally recommended.
- **New Application commands**: `CreateCustomerPriceCommand` (validates `CustomerId`/`ProductId` via the
  existing HTTP validation services Sales Order already uses), `UpdateCustomerPriceCommand` (Draft only),
  `ActivateCustomerPriceCommand` (the Rule Engine integration point), `DeactivateCustomerPriceCommand`,
  `ArchiveCustomerPriceCommand` (both mirror their transition onto the linked `RuleDefinition`). New
  queries: `GetCustomerPriceByIdQuery`, `SearchCustomerPricesQuery` (keyword/status/customer/product
  filters, paginated).
- **New Sales-owned HTTP port**: `ICustomerPricingRuleEngineService`/`HttpCustomerPricingRuleEngineService`
  — a cross-module *command* call against another module's API (mirroring `IWorkflowService
  .StartApprovalAsync`'s shape, not just a read like `IPriceListService.GetPriceAsync`), never a
  compile-time reference to Rule Engine's Domain/Application assemblies.
- **`ICustomerPricingResolver`/`DefaultCustomerPricingResolver`**: short-circuits (no HTTP call at all)
  when no Active, Rule-Engine-linked `CustomerPrice` candidate exists for the Customer/Product pair,
  otherwise delegates the winner-selection entirely to Rule Engine's evaluation.
- **REST API**: `CustomerPricesController` (`/api/v1/sales/customer-prices`) — `GET /`, `GET /{id}`,
  `POST /`, `PUT /{id}`, `PATCH /{id}/activate`, `PATCH /{id}/deactivate`, `PATCH /{id}/archive` — 7 routes.
- **Permissions**: `Sales.CustomerPricing.Read/Create/Update/Activate/Deactivate/Archive`.
- **Frontend**: `frontend/src/modules/sales/customer-pricing/` — Customer Price List (search + status
  filter + pagination), Customer Price Create, and Customer Price Detail (Activate/Deactivate/Archive,
  showing the linked Rule Engine `RuleDefinitionId` once activated) pages, plus a new nav link.
- 1 EF Core migration (`AddCustomerPrice`, `sales` schema).
- 40 additional automated tests (19 `CustomerPrice` domain unit tests covering the full lifecycle,
  invalid-transition rejection, and re-activation reusing the same `RuleDefinitionId`; 2
  `ActivateCustomerPriceCommandHandler` Moq-based tests proving first-activation creates-and-activates a
  new rule while re-activation only re-activates the existing one; 4 `DefaultCustomerPricingResolver`
  tests covering the no-candidate short-circuit, context construction, and both action-type translations;
  3 `SalesOrderLineResolver` tests — the true end-to-end-style proof that a Customer Pricing rule changes
  the actual computed `UnitPrice` stored on a Sales Order line, not merely that the resolver was called;
  4 repository integration tests including a RowVersion-based concurrency test; 7 permission-policy
  reflection tests) — solution total now **497**, all passing, zero regressions.

### Known gaps (see src/Modules/Sales/README.md's Customer Pricing section for the full list)

- `ProductCategory` is always sent to Rule Engine's evaluation context as an empty string — no
  Product-side "category" concept was found on `IProductValidationService`'s existing contract, so no
  RuleDefinition can currently condition on it until Product's own API exposes one.
- `Update` is Draft-only by design (mirroring `RuleDefinition`'s own "immutable once Active" shape) —
  editing an Active `CustomerPrice` requires Deactivate → Archive → create a new record, not an in-place
  edit; there is no "amend an Active override" flow.
- If two Active `CustomerPrice` records for the same Customer/Product somehow share a Priority and both
  match, `RuleEvaluationEngine`'s own merge order (stable sort by Priority ascending) decides the
  practical winner — there is no additional tie-break rule beyond what Rule Engine itself provides.
- `HttpCustomerPricingRuleEngineService.DeactivateAsync`/`ArchiveAsync` log-and-swallow HTTP failures
  (mirroring `HttpWorkflowService`'s own resilience choice) so a transient Rule Engine outage cannot block
  a `CustomerPrice`'s own Deactivate/Archive — this means the two systems' Status can drift apart until
  the next successful sync; no reconciliation job exists to detect or correct that drift.
- No dashboard/report query was built for this pass, same reasoning as Invoice Request's own gap list.

## Sales — Customer Pricing: Quantity Break, Currency, Tax verification (2026-07-12)

Enhancement pass on the same-day Customer Pricing feature above, closing two requirements the user
clarified were missed (Quantity Break, Currency) and verifying a third (Tax integration) rather than
assuming it.

### Added

- **`CurrencyId` (Guid, required)** on `CustomerPrice` — the Currency the override's `UnitPrice`/
  `DiscountPercentage` is denominated in. Validated Exists/Active at `CreateCustomerPriceCommandHandler`
  time via `ICurrencyValidationService` — the exact same port `CreateSalesOrderCommandHandler` already
  uses for its own Currency check, not a duplicate. `SalesOrderLineResolver`'s customer-pricing
  resolution now only considers `CustomerPrice` candidates whose `CurrencyId` matches the Sales Order's
  own `CurrencyId` (`DefaultCustomerPricingResolver`'s short-circuit check), and `CurrencyId` is mirrored
  onto the `RuleDefinition` as a new `Equals` Condition so Rule Engine's own evaluation — not a hardcoded
  Sales-side comparison — is what actually enforces the match.
- **`MinQuantity` (int, default 0, required non-negative)** on `CustomerPrice` — a quantity-break tier
  threshold mirroring `PriceListItem.MinQuantity`'s exact "highest threshold at or below the requested
  quantity wins" semantics. **Design decision: each tier is a separate `CustomerPrice` aggregate instance**
  (one row per tier, e.g. a customer's 1-9 unit price and 10-49 unit price are two distinct `CustomerPrice`
  records), not an owned child collection on a single aggregate — chosen over the child-collection
  alternative because `CustomerPrice` is already a full aggregate root with its own Draft/Active/
  Inactive/Archived lifecycle and its own mirrored `RuleDefinition` per record; every tier needs that same
  independent lifecycle (one tier can be Activated/Deactivated/Archived on its own schedule, separately
  from a sibling tier), which a child-collection shape would force to share a single Status/
  RuleDefinitionId. This mirrors `PriceListItem`'s own "one row per tier" shape at the data-modeling level
  while correctly diverging from it at the aggregate-boundary level, since `PriceListItem` itself carries
  no lifecycle of its own (it is a plain price differentiator owned by the `PriceList` aggregate).
  `MinQuantity` is mirrored onto the `RuleDefinition` as a new `GreaterThanOrEqual` Condition on
  `Quantity` — which tier wins at order time is, like Currency and CustomerId/ProductId, decided entirely
  by Rule Engine's own evaluation, never a hardcoded Sales-side comparison.
- **`ICustomerPricingRuleEngineService.CreateAndActivateRuleAsync`** now accepts an
  `IReadOnlyCollection<CustomerPricingRuleCondition>` (replacing the old Equals-only
  `IReadOnlyDictionary<string,string>`) so `ActivateCustomerPriceCommandHandler` can mirror both `Equals`
  (CustomerId/ProductId/CurrencyId) and `GreaterThanOrEqual` (Quantity vs. MinQuantity) conditions onto
  the `RuleDefinition` in one call. New `CustomerPricingRuleOperator` enum (`Equals = 1`,
  `GreaterThanOrEqual = 4`, matching Rule Engine's own `RuleOperator` ordinals) keeps this translation
  out of Rule Engine's own assembly per module-boundary-standard.md.
- **`ICustomerPricingResolver.ResolveAsync`/`DefaultCustomerPricingResolver`** now take/forward a
  `CurrencyId` parameter; the Rule Engine evaluation context Category `"Sales.CustomerPricing"` receives
  now includes both `Quantity` (already present) and `CurrencyId` (new) so Rule Engine's own
  `EvaluateRulesQuery` — not Sales — resolves both the winning quantity tier and the matching currency.
- **API/DTO/Frontend**: `CreateCustomerPriceRequest`/`UpdateCustomerPriceRequest`/`CustomerPriceDto` gained
  `CurrencyId`/`MinQuantity`; `frontend/src/modules/sales/customer-pricing/` Create/Detail/List views
  gained matching fields and a `MinQuantity`/`Currency` column on the list.
- 1 EF Core migration (`AddCustomerPriceQuantityBreakAndCurrency`, `sales` schema) adding the two columns
  plus a `(CustomerId, ProductId, CurrencyId, MinQuantity)` composite index.
- 6 additional automated tests (4 `CustomerPrice` domain tests: `CurrencyId` required, `MinQuantity`
  non-negative on both Create and Update, and a tier/currency round-trip assertion; 1
  `DefaultCustomerPricingResolver` test proving a Currency-mismatched candidate never reaches Rule Engine
  at all; 1 new `SalesOrderLineResolver` test, see Tax verification below) — solution total now **503**,
  all passing, zero regressions against the prior **497**.

### Verified (no change required)

- **Tax Integration**: confirmed — not merely assumed — that a Sales Order line priced via a Customer
  Pricing override still gets `TaxAmount` computed correctly. Reading
  `SalesOrderLineResolver.AddResolvedLineAsync` top-to-bottom shows Tax calculation is a separate, later
  step operating purely on the already-added line's `LineTotal`: `order.AddLine(...)` is called with
  whatever `unitPrice` Customer Pricing already overrode, `SalesOrderLine` computes
  `LineTotal = Quantity * UnitPrice * (1 - Discount/100)` from that overridden price, and only afterward
  does `ITaxProfileService.GetRateAsOfAsync` run and `order.ApplyLineTax(addedLine.Id, addedLine.LineTotal
  * rate, actorId)` get called — Tax never re-reads or re-derives `UnitPrice`/discount logic itself, so a
  Customer Pricing override "just works" for Tax with no code change needed. Added
  `AddResolvedLineAsync_Should_ComputeTaxAmount_OnTopOfCustomerPricingOverriddenUnitPrice` in
  `SalesOrderLineResolverCustomerPricingTests.cs` to prove this end-to-end (only cross-module ports
  mocked) rather than leaving it as an unverified assumption: a Customer-Pricing-overridden `UnitPrice`
  of 72 with Quantity 10 produces `LineTotal` 720, and a 10% Tax Profile rate produces `TaxAmount` 72.

### Known gaps (in addition to the prior entry's list)

- `CurrencyId` is immutable once a `CustomerPrice` is created — `Update()` (Draft-only) does not allow
  changing it, matching `CustomerId`/`ProductId`'s own existing immutability; correcting a wrong Currency
  requires creating a new record, not an in-place edit.
- No UI-side lookup/autocomplete for Currency (or Customer/Product) exists yet — the Create form still
  takes raw Guid text input for all three, consistent with the original Customer Pricing pass's own gap.

## Sales — Promotion feature complete (2026-07-12)

Third of Phase 3.1's three Sales features (after Invoice Request and Customer Pricing). `Promotion` is a
new Sales-owned aggregate (`Promotions/`) that mirrors Customer Pricing's Rule-Engine-backed design
exactly: a Promotion is the administratively-managed, human-editable record; activating it mirrors a
`RuleDefinition` (Category `"Sales.Promotion"`) in the Rule Engine module, and `SalesOrderLineResolver`
asks Rule Engine's `EvaluateRulesQuery` (via a new `IPromotionResolver`/`DefaultPromotionResolver`, sibling
to `ICustomerPricingResolver`) which Promotion, if any, wins for a Sales Order line.

### Added

- **`Promotion` aggregate** (`ERP.Modules.Sales.Domain.Promotions`): `Code`/`Name`, `PromotionType`
  (`Percentage`/`FixedAmount`/`BuyXGetY`), `DiscountValue` (Percentage/FixedAmount) or `BuyQuantity`/
  `GetQuantity` (BuyXGetY), campaign period (`EffectiveFrom`/`EffectiveTo`), `Priority`, Customer
  eligibility (`CustomerIds` and/or `CustomerCategory`) and Product eligibility (`ProductIds` and/or
  `ProductCategory`), lifecycle `Draft → Active ⇄ Inactive → Expired/Archived` plus `CreateNewVersion`.
  `CustomerIds`/`ProductIds` are stored as delimited (`CustomerIdsCsv`/`ProductIdsCsv`) rather than a
  child table, since Rule Engine's own `In` Operator already expects a single delimited Value string.
- **Priority and Rule versioning are deliberately reused from Rule Engine, not rebuilt in Sales** — this
  was the user's explicit instruction and is worth stating plainly: `Promotion.Priority` is copied
  verbatim onto the mirrored `RuleDefinition.Priority` exactly like Customer Pricing; `Promotion.Version`/
  `CreateNewVersion()` exist purely so an administrator has a Draft copy to edit (`Promotion.Update` is
  Draft-only), while the actual "only one Active version per a given Code wins" invariant belongs entirely
  to Rule Engine's own `RuleDefinition.Code` + `ActivateRuleDefinitionCommandHandler` (which already
  deactivates any other Active `RuleDefinition` sharing that Code). `ActivatePromotionCommandHandler`
  therefore has three activation paths: (1) Version 1 of a brand-new Code creates-and-activates a new
  `RuleDefinition`; (2) Version > 1 (a Draft produced by `CreateNewPromotionVersionCommand`) calls Rule
  Engine's own `CreateNewVersion` against the prior version's `RuleDefinitionId`, `Update`s it to the new
  version's current field values, then `Activate`s it — Rule Engine's own versioning does the rest; (3) a
  plain re-activation (a Deactivated record with an already-attached `RuleDefinitionId`) simply
  re-activates that same `RuleDefinition`. No second versioning or priority concept was built in Sales.
- **Buy-X-Get-Y encoding**: `RuleAction` is an opaque `(ActionType, TargetField, Value)` triple. This
  feature uses a single action — `ActionType "BuyXGetY"`, `TargetField "FreeGoods"`, `Value
  "{BuyQuantity}:{GetQuantity}"` (e.g. `"3:1"` for "buy 3 get 1 free") — chosen over two actions because
  Buy/Get quantities are never meaningful independently of each other (a lone "Get 1" action with no
  matching "Buy 3" is not a valid promotion), so splitting them into two actions risked one being read
  without the other. `DefaultPromotionResolver` parses this back into `BuyQuantity`/`GetQuantity`.
  `ActivatePromotionCommandHandler` also mirrors a `Quantity GreaterThanOrEqual (BuyQuantity+GetQuantity)`
  Condition onto the `RuleDefinition`, so Rule Engine's own evaluation — not a hardcoded Sales-side
  comparison — decides whether a given line quantity even qualifies for a full bundle.
  **Interpretation at order time**: because `SalesOrder.AddLine` forbids two lines for the same Product,
  and Buy-X-Get-Y's free units are always the same Product as the paid units, the free-goods effect is
  translated into an equivalent *blended line-level discount percentage* rather than a second order line:
  `bundles = floor(Quantity / (BuyQuantity+GetQuantity))`, `freeUnits = bundles * GetQuantity`,
  `discountPercentage = freeUnits / Quantity * 100`. E.g. Buy-3-Get-1 at Quantity 8 → 2 bundles → 2 free
  units → a 25% blended discount, applied via the existing `DiscountPercentage` field `SalesOrderLine`
  already understands — no `SalesOrder` domain change was needed or made.
- **Customer/Product eligibility → Rule Engine Conditions**: `ProductIds`/`CustomerIds` (when non-empty)
  become an `In` Condition (`Field "ProductId"`/`"CustomerId"`, comma-joined Value); otherwise
  `ProductCategory`/`CustomerCategory` (when set) become an `Equals` Condition; if neither is configured
  at all (the Promotion applies to every Customer/Product), a structurally-always-true guard —
  `CustomerId NotEquals the empty Guid`, which every real Sales Order line's Customer always satisfies —
  stands in, since `RuleDefinition.Activate()` requires at least one Condition and `RuleOperator` has no
  dedicated "always true" concept.
- **Discount-ceiling bypass found and fixed (shared fix, `SalesOrderLineResolver` only)**: while wiring
  Promotion's own discount into `IDiscountPolicyEvaluator`'s ceiling check
  (`docs/rules/sales/discount.rule.md`), it became clear Customer Pricing's `DiscountPercentage` override
  was **never** subjected to that ceiling at all — only the manually-input `line.DiscountPercentage` was
  ever passed to `Evaluate`, and a Customer Pricing discount was applied straight to `UnitPrice` and never
  checked. Nothing in Customer Pricing's own code or tests asserts this exemption is intentional, so this
  reads as a genuine bypass rather than a deliberate design choice. Fixed with **no change to Customer
  Pricing itself or to `IDiscountPolicyEvaluator`'s interface** — only by accumulating every discount
  source (manual line discount, Customer Pricing percentage, and now Promotion
  Percentage/FixedAmount-as-equivalent-percentage/BuyXGetY-blended-percentage) into one combined
  percentage inside `SalesOrderLineResolver.AddResolvedLineAsync` before the ceiling check runs — the one
  shared integration point this feature's spec explicitly permitted touching.
- **Application**: `CreatePromotionCommand`, `UpdatePromotionCommand` (Draft-only), `ActivatePromotionCommand`,
  `DeactivatePromotionCommand`, `ExpirePromotionCommand`, `ArchivePromotionCommand`,
  `CreateNewPromotionVersionCommand`, `GetPromotionByIdQuery`, `SearchPromotionsQuery`.
  `IPromotionRuleEngineService`/`HttpPromotionRuleEngineService` mirror
  `ICustomerPricingRuleEngineService`/`HttpCustomerPricingRuleEngineService` exactly, plus
  `CreateNewVersionAsync`/`UpdateAsync` against Rule Engine's own `new-version`/`PUT` endpoints.
- **Infrastructure**: `PromotionConfiguration`, `PromotionRepository`, `PromotionSearchReadStore`,
  `AddPromotion` migration (`sales` schema).
- **Api**: `PromotionsController` — CRUD + `activate`/`deactivate`/`expire`/`archive`/`new-version`,
  gated by `Sales.Promotion.Read/Create/Update/Activate/Deactivate/Archive` (Expire reuses the Deactivate
  policy and `new-version` reuses the Create policy — no new permission codes were minted beyond the
  feature spec's own list).
- **Frontend**: `frontend/src/modules/sales/promotions/` — List/Create/Detail views (Detail exposes
  Activate/Deactivate/Expire/Archive/New-Version actions, permission-gated), routes and nav link added.
- **Tests**: 55 new automated tests (32 unit + 23 integration) — full `Promotion` lifecycle including
  versioning, Percentage/FixedAmount/BuyXGetY validation, `ActivatePromotionCommandHandler`'s three
  activation paths (mocked Rule Engine port), `DefaultPromotionResolver` context-building and
  action-translation (mocked Rule Engine port), a true end-to-end-style suite
  (`SalesOrderLineResolverPromotionTests`) proving a Promotion actually changes a computed Sales Order
  line's `UnitPrice`/`DiscountPercentage` — Percentage, FixedAmount, both BuyXGetY branches (bundle met /
  not met), and the discount-ceiling-bypass fix itself — repository round-trip + optimistic-concurrency
  test, and a reflection-based permission test. Sales suite grew from 503 to 558 passing (169 unit + 94
  integration under `tests/Sales`), zero regressions; full solution `dotnet test ERP.slnx` also green.

### Known gaps

- No UI-side lookup/autocomplete for Customer/Product Guids on the Create form (raw Guid text input),
  consistent with Customer Pricing's own already-documented gap.
- `Update()` is Draft-only exactly like `CustomerPrice.Update()` — correcting an Active/Inactive
  Promotion's Code itself is not supported at all (Code is immutable for the lifetime of a version
  chain, by design, since it is the correlation key into Rule Engine); only Name/DiscountValue/
  BuyQuantity/GetQuantity/dates/Priority/eligibility can change, and only via `CreateNewPromotionVersion`
  once the record has left Draft.
- Commission remains unstarted per Phase 3.1 (out of scope for this pass, requires its own Business
  Analysis first).

## Sales — Commission feature complete (2026-07-12)

Fourth and last of Phase 3.1's four Sales features. No formal spec existed anywhere in `docs/` for
Commission (PROGRESS.md flagged it as blocked on a Business Analysis pass) — this pass first authored
`docs/specifications/usecases/sales/Commission.md` (Business Goal/Actors/Business Rules/Constraints/
Dependencies/Risk/Acceptance Criteria/Edge Cases, in `CreateSalesOrder.md`'s style) before any
implementation, per this platform's own AI Workflow ("Read Specification" precedes "Generate
Implementation").

### Two-aggregate design

Unlike Customer Pricing/Promotion (one aggregate each), Commission introduces **two** aggregates because
they have genuinely independent lifecycles:

- **`CommissionPlan`** (`ERP.Modules.Sales.Domain.CommissionPlans`) — the administratively-configured,
  long-lived template: `Code`/`Name`, an optional `SalespersonId` (opaque Guid, no existence validation —
  HR/Employee does not exist yet, Phase 9) OR an optional `SalespersonCategory` (mutually exclusive with
  `SalespersonId`), effective period, `Priority`, and one or more tiered rate breakpoints
  (`CommissionRateTier`: `FromAmount`/`ToAmount`/`RatePercentage`, validated contiguous and non-
  overlapping, only the last tier open-ended). Lifecycle mirrors `Promotion` exactly: `Draft → Active ⇄
  Inactive → Expired/Archived`, plus `Version`/`CreateNewVersion` for editing an Active plan. Activating a
  Plan mirrors a `RuleDefinition` (Category `"Sales.Commission"`) in Rule Engine — eligibility becomes an
  `Equals`/`NotEquals` Condition exactly like Promotion's Customer eligibility, and `Priority`/`Version`/
  `CreateNewVersion` are reused from Rule Engine's own mechanism rather than rebuilt in Sales, per the
  same rationale as Promotion/Customer Pricing. **One structural difference from Promotion**: because a
  Plan's tiers are a *list* of breakpoints rather than one scalar discount, each tier becomes its own
  `RuleAction` (`ActionType "CommissionTier"`, `TargetField "Commission:{Code}:Tier{n}"`, `Value
  "{From}:{To|OPEN}:{Rate}"`) on the same `RuleDefinition`, so `ICommissionRuleEngineService`'s HTTP
  contract sends/receives a collection of actions per rule instead of Promotion's single opaque action.
- **`CommissionCalculation`** (`ERP.Modules.Sales.Domain.CommissionCalculations`) — the computed,
  one-per-Sales-Order fact: `SalesOrderId`/`SalespersonId`/`CommissionPlanId`/`OrderTotal` (snapshot)/
  `ComputedAmount`, with its own `Pending → Approved → Settled/Rejected/Voided` lifecycle, independent of
  whatever happens to the Sales Order afterwards. There is deliberately **no Create command** — a
  Calculation is only ever produced by `SalesOrderClosedCommissionHandler`
  (`ERP.Modules.Sales.Application.CommissionCalculations.EventHandlers`) reacting to the existing
  `SalesOrderClosed` domain event, mirroring `SalesOrderApprovedReservationHandler`'s own event-
  subscription shape exactly: it re-fetches the full `SalesOrder` (the event itself only carries
  `SalesOrderId`), and if the order has a `SalespersonId`, asks the new `ICommissionResolver`/
  `DefaultCommissionResolver` (Rule Engine `EvaluateRulesQuery`, Category `"Sales.Commission"`) which Plan
  matches. **No Salesperson on the order, or no matching Plan, both produce no Calculation and no error**
  — the expected "no commission earned" case, exactly as the feature spec calls for. An application-level
  idempotency check (`GetBySalesOrderIdAsync`) plus a unique DB index on `SalesOrderId` both guard against
  duplicate Calculations from redelivered domain events.

### `SalesOrder.SalespersonId`

**No migration was added.** While investigating "where does SalespersonId come from on the order itself",
`SalesOrder` was found to **already** expose a nullable `SalespersonId` field (present since the Sales
Order feature's own original implementation) — this feature only needed to *read* it, not add it. The
task brief's "add it if genuinely needed" branch turned out not to apply; documented here explicitly so
the absence of a new migration for this field is understood as verified, not overlooked.

### Approve/Reject — direct command, not Workflow integration

Commission Calculation review (`Sales.CommissionCalculation.Approve/Reject/Settle/Void`) is a direct,
permission-gated status change — **not** routed through the Workflow module the way Quotation/
SalesReturn/InvoiceRequest are. Reasoning: those three model genuinely branching/parallel/sequential
approval chains over a document a submitter is actively trying to get approved; a Commission Calculation
is a single already-computed fact one sales manager reviews once, with no chain to model. `Settle` is a
record-keeping marker only — actual payment posting is Finance's own scope (Phase 7, does not exist yet),
mirroring how Invoice Request/Sales Return both stop short of a not-yet-existing Finance step.

### Added

- **`CommissionPlan` aggregate**, `CommissionRateTier` value record (CSV-encoded on `TiersCsv`, mirroring
  `Promotion.CustomerIdsCsv`'s own rationale — parsed live via a computed `Tiers` property, no cached
  backing field), `CommissionPlanStatus`, `ICommissionPlanRepository`.
- **`CommissionCalculation` aggregate**, `CommissionCalculationStatus`, `ICommissionCalculationRepository`
  (including `GetBySalesOrderIdAsync` for the idempotency guard).
- **Application**: `CreateCommissionPlanCommand`, `UpdateCommissionPlanCommand` (Draft-only),
  `ActivateCommissionPlanCommand`, `DeactivateCommissionPlanCommand`, `ExpireCommissionPlanCommand`,
  `ArchiveCommissionPlanCommand`, `CreateNewCommissionPlanVersionCommand`, `GetCommissionPlanByIdQuery`,
  `SearchCommissionPlansQuery`; `ApproveCommissionCalculationCommand`, `RejectCommissionCalculationCommand`,
  `SettleCommissionCalculationCommand`, `VoidCommissionCalculationCommand`, `GetCommissionCalculationByIdQuery`,
  `SearchCommissionCalculationsQuery`; `SalesOrderClosedCommissionHandler`; `ICommissionRuleEngineService`/
  `ICommissionResolver`/`DefaultCommissionResolver` (the resolver also performs the marginal/bracket
  commission-amount computation — a generic algorithm over breakpoints/rates that always came from Rule
  Engine, never a hardcoded percentage in Sales — and regroups the winning Plan's own tier actions back
  out of Rule Engine's Priority-merged evaluation result via the `"Commission:{Code}:Tier{n}"` TargetField
  encoding, so a lower-priority matching Plan's tiers are never blended in).
- **Infrastructure**: `CommissionPlanConfiguration`, `CommissionCalculationConfiguration` (unique index on
  `CommissionCalculation.SalesOrderId`), `CommissionPlanRepository`, `CommissionCalculationRepository`,
  `CommissionPlanSearchReadStore`, `CommissionCalculationSearchReadStore`,
  `HttpCommissionRuleEngineService`, `AddCommission` migration (`sales` schema).
- **Api**: `CommissionPlansController` (CRUD + `activate`/`deactivate`/`expire`/`archive`/`new-version`,
  gated by `Sales.CommissionPlan.Read/Create/Update/Activate/Deactivate/Archive`) and
  `CommissionCalculationsController` (read + `approve`/`reject`/`settle`/`void`, gated by
  `Sales.CommissionCalculation.Read/Approve/Reject/Settle/Void`; deliberately no Create endpoint).
- **Frontend**: `frontend/src/modules/sales/commission-plans/` (List/Create/Detail, Detail exposing
  Activate/Deactivate/Expire/Archive/New-Version) and `frontend/src/modules/sales/commission-calculations/`
  (List/Detail, Detail exposing Approve/Reject/Settle/Void with a reason field for Reject/Void); routes,
  nav links, and i18n strings added.
- **Tests**: 64 new automated tests — full `CommissionPlan`/`CommissionCalculation` lifecycle including
  tier-contiguity/rate-range/eligibility-conflict validation, `ActivateCommissionPlanCommandHandler`'s
  three activation paths (one-RuleAction-per-tier), `DefaultCommissionResolver`'s short-circuit/winning-
  Plan-regrouping/bracket-math (mocked Rule Engine port), an end-to-end-style suite
  (`SalesOrderClosedCommissionHandlerTests`) driving a real `SalesOrder` through
  `Create → AddLine → Submit → Approve → Close` and proving the resulting `SalesOrderClosed` event
  produces a correctly-computed `CommissionCalculation` (plus the no-Salesperson/no-matching-Plan/
  already-exists no-op cases), repository round-trip + optimistic-concurrency tests, and reflection-based
  permission tests for both controllers. Full solution grew from 558 to 622 passing tests, zero
  regressions; `dotnet test ERP.slnx` green.

### Known gaps

- No UI-side lookup/autocomplete for `SalespersonId` on the Create form (raw Guid text input) — same
  already-documented gap pattern as Customer Pricing/Promotion.
- `CommissionPlan` eligibility is scoped to `SalespersonId`/`SalespersonCategory` only; the Rule Engine
  evaluation context reserves `ProductCategory`/`CustomerCategory` keys for future extension but neither
  is yet configurable on the Plan itself.
- Commission does not react to a Sales Order being modified by some future process after Close (e.g. a
  not-yet-existing post-Close cancellation) — an administrator must `Void` the Calculation manually today;
  documented as an accepted limitation in Commission.md's Edge Cases.
- With this feature complete, **Phase 3.1 — Sales Completion is now fully done** (Invoice Request,
  Customer Pricing, Promotion, Commission) — see PROGRESS.md.

## Sales Module Review (Phase 3 completion) (2026-07-12)

Full architectural review pass over all 9 Sales aggregates (Quotation, SalesOrder, ShipmentRequest,
Shipment, SalesReturn, InvoiceRequest, CustomerPrice, Promotion, CommissionPlan/CommissionCalculation)
and `frontend/src/modules/sales/**`, per this platform's own review checklist. Findings and fixes below,
by checklist item. Test baseline before this pass: 622 passing, 0 failures.

1. **DDD compliance**: No issue found. `CommissionPlan`, `CommissionCalculation`, `Promotion`,
   `CustomerPrice` (the four newest, fastest-built aggregates) all have a private constructor + `Create()`
   factory, explicit named transition methods (`Activate`/`Deactivate`/`Expire`/`Archive`/`Approve`/
   `Reject`/`Settle`/`Void`/etc. - no generic `SetStatus`), and exactly one `RaiseDomainEvent` per
   transition, verified by reading each aggregate's full source.
2. **CQRS compliance**: Partial issue found, not fixed in this pass (see rationale). Commands never return
   domain entities (spot-checked - all return `Guid`/`Unit`/void), queries never mutate, and every command
   flows through the shared `LoggingBehavior -> ValidationBehavior -> AuditBehavior` pipeline. However, no
   FluentValidation validator classes exist anywhere in `ERP.Modules.Sales.Application` (0 across 54
   command types) - this is a pre-existing, platform-wide gap (only `Identity.Application` has any
   validators at all, 2 total, across every module built so far), not something Sales specifically
   introduced or regressed. Retrofitting 54 validators is a large, cross-cutting effort disproportionate
   to this pass's "minimal, targeted fixes" instruction and belongs in its own dedicated hardening pass
   (ideally platform-wide, not Sales-only, since every other module has the identical gap) rather than
   being partially patched here.
3. **Rule Engine integration consistency**: No meaningful drift found. `ICustomerPricingRuleEngineService`,
   `IPromotionRuleEngineService`, `ICommissionRuleEngineService` and their `Http*` implementations were
   compared line-by-line: identical endpoint shapes, identical `EnsureSuccessStatusCode`/catch-log-swallow
   resilience pattern on Deactivate/Archive/Evaluate, and their differences (Commission's list-of-tier-
   actions vs. Promotion's single opaque action; Promotion's extra `In` operator and versioning methods)
   are genuine, documented domain differences, not accidental drift - extracting a shared base was
   considered and rejected as forcing an abstraction across three sites whose real differences make it
   awkward, consistent with each feature's own CHANGELOG rationale. Traced `SalesOrderLineResolver`
   end-to-end: it calls Customer Pricing, then Promotion, in that fixed, documented order, both additive to
   the PriceList/manual price. Found and fixed a real bug: Promotion's `Percentage`/`FixedAmount` types
   baked their discount into `UnitPrice` and also folded the same percentage into the line's
   `DiscountPercentage`, which `SalesOrderLine.LineTotal` (`Quantity * UnitPrice * (1 - DiscountPercentage /
   100)`) then applied a second time - a genuine double-discount (e.g. a 20% Promotion on a 200 list price
   produced `LineTotal` 1280 instead of the correct 1600). `BuyXGetY` was unaffected (it never touches
   `UnitPrice`). Fixed in `SalesOrderLineResolver.AddResolvedLineAsync` by no longer folding
   Percentage/FixedAmount into `appliedDiscountPercentage` (mirroring how Customer Pricing already handled
   this correctly) - only `BuyXGetY` still contributes to it. Corrected the existing
   `SalesOrderLineResolverPromotionTests` assertions to match, and added a new test proving Customer
   Pricing and Promotion compound correctly when both resolve for the same line and that the discount
   ceiling check receives their combined percentage
   (`AddResolvedLineAsync_Should_CombineCustomerPricingAndPromotionDiscounts_IntoCeilingCheck_AndFinalPrice`)
   - no such combined-sources test existed before.
4. **API consistency**: Found and fixed two minor drifts across all 12 Sales controllers. (a)
   `ShipmentsController.GetDashboard` and `SalesReturnsController.GetDashboard` used an absolute
   `[HttpGet("/api/v1/sales/.../dashboard")]` route override instead of the relative
   `[HttpGet("dashboard")]` every other sub-resource action (including `ApprovalsController.GetDashboard`)
   uses - fixed to relative routes (identical resulting URL, no behavior change). (b)
   `[ProducesResponseType(... 400 BadRequest)]` Swagger documentation is present on
   `SalesOrdersController`/`ShipmentsController`'s mutating actions but absent from the other 10
   controllers' equivalents despite all going through the same validation pipeline - flagged as a
   documentation-completeness gap; left as-is rather than mass-editing every mutating action across 10
   controllers in this pass, since it is cosmetic (Swagger doc only, no runtime effect) and a larger,
   uniform sweep of it belongs with item 2's validator work. Response envelope (`ApiResponse<T>.Ok(...)`
   everywhere), route/versioning pattern, pagination/filter/sort parameters, and exception handling (no
   controller has its own try/catch; all rely on shared middleware) all confirmed consistent with no
   drift.
5. **Permission consistency**: Found and fixed the last two hold-outs from the `Sales.<Resource>.<Action>`
   convention (the same class of drift already caught once before for `Return.*` -> `Sales.Return.*`):
   `QuotationsController` used bare `Quotation.Read/Create/Update` (also referenced once in
   `frontend/src/modules/sales/quotations/views/QuotationListView.vue`), and `ShipmentRequestsController`
   used bare `Shipment.Read/Create/Update` (colliding in spirit with `Shipment.*`'s own now-`Sales.Shipment.*`
   prefix). Renamed to `Sales.Quotation.Read/Create/Update` and `Sales.ShipmentRequest.Read/Create/Update`
   respectively, across the controllers and the one frontend reference. No other permission string in any
   of the 12 controllers deviated from `Sales.<Resource>.<Action>`, and Action names are consistent
   (Read/Create/Update/Activate/Deactivate/Archive/Approve/Reject/Submit/Cancel, plus Commission
   Calculation's domain-specific Settle/Void - no stray synonyms like "Delete" or "Disable" found).
6. **Workflow consistency**: No issue found. Confirmed by grepping every reference to `IWorkflowService`/
   `ApprovalOutcomeAnnounced` across `ERP.Modules.Sales.Application`: exactly Quotation, SalesOrder
   (Approval), SalesReturn, and InvoiceRequest integrate with Workflow; Promotion, CustomerPrice,
   CommissionPlan, and CommissionCalculation all use direct administrative commands. Commission
   Calculation's own CHANGELOG entry gives a coherent, specific reason (a single already-computed fact
   reviewed once, no branching/parallel/sequential chain to model) rather than reusing Promotion/Customer
   Pricing's own rationale wholesale - the split is deliberate and still correct; nothing was changed.
7. **Event consistency**: No orphaned publisher or subscriber found for `SalesOrderClosed`,
   `SalesOrderApproved`, `SalesOrderCancelled`, or `ApprovalOutcomeAnnounced` - each has exactly one raise
   site and one handler, confirmed by tracing `SalesOrder.cs`'s `RaiseDomainEvent` calls against
   `SalesOrderReservationEventHandlers`/`SalesOrderClosedCommissionHandler`. `PromotionActivated` and
   `CommissionPlanActivated` are structurally identical (`Id, Code, Version, Priority`), confirming
   Commission deliberately mirrored Promotion's event shape. `CustomerPriceActivated` carries
   `CustomerId, ProductId, Priority` instead of `Code, Version` - a genuine domain difference (CustomerPrice
   has no versioning concept and is keyed by Customer+Product rather than Code), not a bug, so this was
   left as-is; documented here since it means only 2 of the 3 "Activated" events are truly parallel, not
   all 3.
8. **Test coverage**: Found and fixed a real gap. Every Promotion/Customer Pricing resolver test exercised
   its own discount source with the other one mocked out to null - no test exercised Customer Pricing and
   Promotion both resolving for the same line simultaneously, which is exactly the scenario item 3's bug
   was hiding in. Added
   `SalesOrderLineResolverPromotionTests.AddResolvedLineAsync_Should_CombineCustomerPricingAndPromotionDiscounts_IntoCeilingCheck_AndFinalPrice`
   covering both the compounded final price and the combined ceiling-check percentage. All other
   aggregates' test density was checked against their own CHANGELOG-reported counts (Promotion 55,
   Commission 64, Invoice Request 29, etc.) and found proportionate to their business-rule complexity; no
   other aggregate was flagged as thin.

### Fixed (summary)

- `SalesOrderLineResolver.AddResolvedLineAsync`: removed a double-discount bug for Promotion
  Percentage/FixedAmount types (item 3).
- `QuotationsController`, `ShipmentRequestsController`, and one frontend permission check: renamed
  `Quotation.*` / `Shipment.*` to `Sales.Quotation.*` / `Sales.ShipmentRequest.*` (item 5).
- `ShipmentsController.GetDashboard`, `SalesReturnsController.GetDashboard`: absolute route overrides
  changed to relative, matching every other sub-resource action (item 4).
- Added 1 new automated test (combined Customer Pricing + Promotion discount-ceiling coverage, item 8)
  and corrected 2 existing test assertions that had been (unknowingly) encoding the double-discount bug
  as expected behavior.

### Test results

Before this pass: 622 passing, 0 failures. After: **623 passing, 0 failures** (`dotnet test ERP.slnx`,
0 build warnings/errors). Net +1 test (one new combined-discount-source test; two existing assertions
corrected in place, not counted as new).

With this review complete, **Phase 3 - Sales is now fully done** (Phase 3.1 feature build-out plus this
review-and-fix pass). See PROGRESS.md.

## Platform — Reporting Engine complete (2026-07-12)

PROGRESS.md's Phase 3.2 ("Platform Foundation Wave 1: Reporting & Dashboard") named the Reporting Engine
as the first of three shared platform capabilities to build once, generically, instead of deferring a
one-off version into every future module. This pass builds the Reporting Engine end to end
(Domain/Application/Infrastructure/Api, frontend admin shell, tests, Host wiring, documentation). It
deliberately does not build the Dashboard Framework or Import/Export Engine (Phase 3.2's other two
capabilities — separate future passes) and does not implement any Sales/Inventory/RuleEngine-specific
report — its one demonstration report queries Audit Log, a Core/platform capability, not a business
module.

### Added

- **New Core module `ERP.Modules.Reporting`** (`src/Modules/Core/Reporting/`, schema `reporting`).
- **Provider-registry architecture**: `IReportDataProvider` (`ProviderKey`, `GetSchemaAsync` declaring
  columns/parameters, `GetDataAsync` returning a generic `ReportDataResult`) plus `IReportDataProviderRegistry`
  resolving registered providers via plain DI (`IEnumerable<IReportDataProvider>`) — the extension point
  any current or future module uses to register its own provider from its own `AddXModule` extension
  without Reporting ever referencing that module. This module implements exactly one provider itself,
  `AuditLogReportDataProvider`, to prove the pattern end-to-end; it takes a direct Application-layer
  reference to `ERP.Modules.Audit.Application` and dispatches Audit's existing `SearchAuditLogsQuery`
  through the shared MediatR `ISender` (Audit is a Core module "referenced by all modules" per
  module-boundary-standard.md) — never SQL, never Audit's DbContext/repository directly.
- **`ReportDefinition` aggregate** — `Code` (unique per tenant), `Name`, `Description`, `ProviderKey`, an
  owned `ReportParameter` collection (validated at Create/Update against the provider's declared parameter
  schema — never trusted blindly), and a `ReportTemplate` value object (columns/labels/order/format,
  optional grouping, sort) persisted as a single JSON column per database-standard.md's "JSON allowed only
  for Configuration/Metadata" exception. Standard `Draft → Active ↔ Inactive → Archived` lifecycle.
- **`ReportExecution` aggregate** (separate from `ReportDefinition`, mirroring Workflow's
  `WorkflowInstance`/`WorkflowDefinition` split) — one record per run: parameters used, requester,
  `Pending → Running → Completed`/`Failed` status, output format, result file reference, error message.
- **`ReportSchedule` aggregate** — CRON expression, fixed parameters, output format, recipient; registered
  as a Hangfire recurring job (`reporting-schedule-{id}`) reusing the scheduler already wired into
  `src/Host/ERP.WebHost/Program.cs` — no second scheduler was built.
- **Export pipeline**: `IReportExporter` per format, all consuming the same `ReportDataResult` +
  `ReportTemplate` via a shared `ReportTemplateProjection` helper. **CSV** (plain, RFC 4180). **Excel** via
  **ClosedXML** (MIT licensed — chosen over EPPlus, whose 5.x+ releases require a paid commercial license
  for for-profit use). **PDF** via **PdfSharpCore** (MIT licensed) — explicitly **not QuestPDF**: QuestPDF's
  actively maintained releases carry a dual Community/Commercial license gated on the adopting company's
  annual revenue, an unacceptable risk for a platform sold to "medium and large enterprises" per CLAUDE.md;
  PdfSharpCore has no such clause. Trade-off documented: PdfSharpCore's rendering here is a simple
  fixed-width paginated grid, not a rich fluent layout. Known gap: PdfSharpCore pulls in
  `SixLabors.ImageSharp` 1.0.4 transitively, which carries several NuGet advisories in image-decoding paths
  this module never exercises (text/table rendering only) — flagged for a future dependency bump rather
  than hidden.
- **Async/scheduled execution**: `RunReportCommand` (synchronous, returns bytes directly, never notifies)
  and `RunReportAsyncCommand` (creates a Pending `ReportExecution`, enqueues via
  `IBackgroundJobClient.Enqueue<IReportExecutionJob>`, notifies via `NotificationRequested` on
  completion/failure — only for background/scheduled runs, never for the synchronous path).
- **REST API**: `ReportDefinitionsController` (CRUD + activate/deactivate/archive), `ReportExecutionsController`
  (search/status/download + `run`/`run-async`), `ReportSchedulesController` (CRUD), gated by
  `Reporting.Definition.*`/`Reporting.Execution.*`/`Reporting.Schedule.*`.
- **Frontend**: `frontend/src/modules/core/reporting/` — report-definitions (list/create/detail with a
  raw-JSON template/parameter editor), report-executions (history list with download links),
  report-schedules (list/create), routed under `/core/reporting/*`, following Sales' existing
  Vue 3/PrimeVue/Axios conventions.
- 1 EF Core migration (`InitialCreate`, `reporting` schema: `ReportDefinition`/`ReportParameter`/
  `ReportExecution`/`ReportExecutionParameter`/`ReportSchedule`/`ReportScheduleParameter` tables).
- **ERP.WebHost**: composes the new module (`AddReportingModule`, controller `AddApplicationPart`,
  `Reporting:Storage:RootPath` configuration section); verified to build cleanly with 0 errors alongside
  every existing module.
- 73 new automated tests (42 unit — full lifecycle for all 3 aggregates, `ReportParameterSchemaValidator`
  Create/Update-time and runtime-value validation, `ReportTemplateProjection` behavior, `ReportTemplate`
  JSON round-trip — + 31 integration — SQLite-backed repository round-trip and concurrency,
  `AuditLogReportDataProvider` returning mapped/filtered data, all three exporters producing well-formed
  non-empty output (CSV checked exactly, Excel reopened via ClosedXML, PDF reopened via `PdfReader` and
  page-counted), an end-to-end `IReportExecutionRunner` test proving definition → provider → template
  render → exported bytes → storage round-trip for both success and provider-failure paths, and
  permission-policy reflection tests) — solution total **623 → 696**, all passing, zero regressions.

### Known gaps (see src/Modules/Core/Reporting/README.md for the full list)

- **Dashboard Framework and Import/Export Engine not built** — separate future passes within Phase 3.2.
- **No approval workflow integration** — a report definition has no approval concept; not forced in.
- **Filesystem-based result storage**, not object storage — a shared-volume requirement on multi-instance
  deployments; Azure Blob/S3 is the production follow-up.
- **PdfSharpCore's transitive `SixLabors.ImageSharp` 1.0.4 dependency** carries known advisories — flagged
  above, not hidden.
- **No rich template/parameter builder UI** — the frontend editor accepts raw JSON; a drag-and-drop builder
  is future work.
- **CRON validation is structural only** (field count, not full range validation) — Hangfire itself rejects
  a truly malformed expression at recurring-job registration time.

## Platform — Dashboard Framework complete (2026-07-12)

PROGRESS.md's Phase 3.2 named the Dashboard Framework as the second of three shared platform capabilities
(Reporting Engine, done; Dashboard Framework, this pass; Import/Export Engine, separate future pass). This
is platform infrastructure, not a business feature: no module-specific dashboard (Sales/Inventory/etc.) was
built or migrated — the two demonstration widgets proving the framework end-to-end are sourced from Audit
Log and Reporting Engine's own execution history, both platform/Core capabilities.

### Added

- **New Core module `ERP.Modules.Dashboard`** (`src/Modules/Core/Dashboard/`, schema `dashboard`).
- **Reuses Reporting Engine's provider registry, not a second one**: `Dashboard.Application` takes a direct
  project reference to `Reporting.Application` (Core-to-Core, same reasoning as Reporting's own reference
  to `Audit.Application`) and calls `IReportDataProviderRegistry`/`ReportParameterSchemaValidator` directly.
  A module registering one `IReportDataProvider` now gets both a Reporting Engine report and a Dashboard
  Framework widget for free — no parallel provider abstraction was built.
- **`DashboardDefinition` aggregate** (Tenant-owned) — `Code`/`Name`/`Category`/`Description`, a
  `DashboardLayout` value object (dashboard-wide grid config: column count/row height/gap, JSON column per
  the same "Configuration/Metadata" exception `ReportTemplate` used), an optional `RequiredPermission`,
  standard `Draft → Active ↔ Inactive → Archived` lifecycle, owned `DashboardWidget` collection.
- **`DashboardWidget`** (owned entity, mirroring `ReportParameter`'s "no independent lifecycle" shape) —
  `WidgetType` (KpiCard/Chart/Table); KpiCard widgets declare `ValueColumn`/`KpiAggregation`
  (Sum/Count/Average/Min/Max)/`ComparePriorPeriod`; Chart widgets declare `ChartType`
  (Line/Bar/Pie/Donut)/`LabelColumn`/owned `SeriesColumns`; every widget has grid Position/Size
  (Row/Column/Width/Height), an optional `RefreshIntervalSeconds`, and a `DrillDownTarget`
  (ReportDefinition/DashboardDefinition + id) modeled as data, never per-widget navigation code.
  Design decision (documented in the module README): per-widget position lives as normalized columns on
  the widget itself, not duplicated inside the dashboard-wide layout JSON — avoids a two-places-for-one-fact
  consistency hazard.
- **`GetDashboardDataQuery`** — the runtime evaluation: loads an Active definition, enforces
  `RequiredPermission` beyond the base `Dashboard.Definition.Read` CRUD policy (`UnauthorizedAccessException`
  → HTTP 403), resolves each widget's provider via the registry, and shapes the result via the new
  `IDashboardEvaluationService` (pure, no I/O) — `EvaluateKpi` (aggregation math), `ShapeChart`
  (label/series column mapping), `ShapeTable` (passthrough). A single widget's provider failure is caught
  and surfaced as that widget's own error, never failing the whole render. Prior-period KPI comparison is
  convention-based (`fromDate`/`toDate` parameter names).
- **New demonstration provider `Core.ReportExecutionHistory`** (`ReportExecutionHistoryReportDataProvider`,
  lives in `Dashboard.Application`) — sources Reporting Engine's own execution history via its existing
  `SearchExecutionHistoryQuery`, mirroring `AuditLogReportDataProvider`'s own technique exactly. Registered
  into the *same* `IReportDataProviderRegistry` Reporting's own DI builds (Dashboard's DI extension adds
  only its own `IReportDataProvider`, never re-registers the registry itself, to avoid shadowing every
  other module's providers).
- **REST API**: `DashboardDefinitionsController` (`/api/v1/core/dashboards` — CRUD + activate/deactivate/
  archive + widget add/update/remove/reposition) and `DashboardDataController` (`.../{id}/data`,
  `.../widgets/{widgetId}/drilldown`), gated by `Dashboard.Definition.*`/`Dashboard.Widget.Manage`.
- **Frontend**: `frontend/src/modules/core/dashboard/` — `DashboardRenderer.vue` (the reusable rendering
  component any current or future module's dashboard reuses unchanged), Dashboard Definition List/Create/
  Detail (the Detail page doubles as widget editor — JSON-textarea parameter/series editing, the same
  precedent Reporting's own admin editor established — and live-render view), routed under
  `/core/dashboards/*`. Chart rendering uses a small dependency-free inline-SVG bar renderer since no
  charting library (e.g. Chart.js/PrimeVue Chart) is installed anywhere in this repo yet — a documented,
  low-risk follow-up once one is adopted.
- One demonstration `DashboardDefinition` ("Audit Overview") with a `Core.AuditLog`-backed KpiCard widget
  is proven end-to-end by the integration test suite (real provider, real seeded data, real aggregation).
- 1 EF Core migration (`InitialCreate`, `dashboard` schema — `DashboardDefinition`/`DashboardWidget`/
  `DashboardWidgetParameterValue`/`DashboardWidgetSeriesColumn` tables, nested EF Core owned collections).
- **ERP.WebHost**: composes the new module (`AddDashboardModule`, controller `AddApplicationPart`);
  `ERP.slnx` extended with the 6 new Dashboard src/test projects.
- 54 new automated tests (32 unit — full `DashboardDefinition`/`DashboardWidget` lifecycle including every
  invalid-transition and invalid-configuration path, `DashboardEvaluationService` covering every
  `KpiAggregation` and multi-series chart shaping — + 22 integration — SQLite-backed repository round-trip
  and RowVersion concurrency, `GetDashboardDataQuery` end-to-end against the real, unmodified
  `AuditLogReportDataProvider` with real seeded Audit data proving genuine aggregation, a
  RequiredPermission-gated data-endpoint test proving both denial and success paths, and permission-policy
  reflection tests) — solution total **696 → 750**, all passing, zero regressions.
- `dotnet build ERP.slnx`: 0 errors. Frontend: `vue-tsc -b` (type-check) passes clean for all code
  including this module.

### Known gaps (see src/Modules/Core/Dashboard/README.md for the full list)

- **Existing per-module ad hoc dashboards were not migrated** onto this framework (Sales' Approval/
  Shipment/Sales-Return dashboards, Inventory's dashboard) — explicitly out of scope for this pass; they
  are untouched and continue to work exactly as before. Migrating them is future work.
- **Import/Export Engine** (Phase 3.2's third capability) was not built in this pass.
- Prior-period KPI comparison is convention-based, not universal.
- Chart rendering is a minimal inline-SVG bar renderer pending a real charting library being adopted.
- No alternate named layout ("Compact" vs "Detailed") — a single flexible grid layout was judged sufficient.
- The widget editor is a JSON-textarea admin form, not a drag-and-drop grid builder.
- No background auto-refresh scheduler consumes `RefreshIntervalSeconds` yet — it is a frontend polling
  hint only.
- Pre-existing, unrelated: `frontend`'s full production `vite build` currently fails on a v-if/v-else
  compiler error in Sales' `CustomerPriceDetailView.vue` (a file this pass did not touch); `vue-tsc -b`
  type-check — the correctness signal for this pass's own code — passes clean.

## Platform — Import/Export Framework complete (2026-07-12)

PROGRESS.md's Phase 3.2 named the Import/Export Framework as the third and last of three shared platform
capabilities (Reporting Engine and Dashboard Framework are already complete). **With this pass, Phase 3.2 —
Platform Foundation Wave 1 is fully done.** This is platform infrastructure, not a business feature: no
module-specific import/export (no "Customer Import", no "Product Import") was built. Export reuses Reporting
Engine's own `Core.AuditLog` provider unchanged; the one Import demonstration target is bulk Role-to-
Permission assignment, a Core/platform concept, never a business module.

### Added

- **New Core module `ERP.Modules.ImportExport`** (`src/Modules/Core/ImportExport/`, schema `importexport`).
- **`IImportableEntityProvider`/`IImportableEntityProviderRegistry`** — the new plugin seam (Import's harder
  half): `EntityKey`, declared `Columns`/`NaturalKeyColumns`, `ValidateAsync` (no persistence), `ExistsAsync`
  (against-existing-data duplicate check), `CommitRowAsync` (the only place mutation happens, one row at a
  time), `RollbackCreatedAsync`.
- **Export reuses Reporting Engine's `IReportDataProviderRegistry`/`IReportExporterRegistry` directly** — no
  second provider abstraction was built, per the task's own invitation to treat "exportable entities" as
  report data providers reused for a different purpose. `Core.AuditLog` (already registered by Reporting
  Engine) is exportable for free. PDF is deliberately excluded from `ExportFileFormat` (Csv/Excel only) — a
  bulk tabular dump has no pagination benefit a formatted report gets.
- **`ImportBatch` aggregate** (Tenant-owned) — `Uploaded → Validated → Committed/Failed → RolledBack`
  lifecycle, validation/commit summary counts, `ValidationReportJson` (JSON column, database-standard.md's
  Configuration/Metadata exception), and an owned `ImportBatchRow` rollback ledger
  (`RowNumber`/`Operation`/`EntityId`/`ErrorMessage`/`IsRolledBack`/`RollbackErrorMessage`).
- **`ExportBatch` aggregate** (Tenant-owned) — mirrors `ReportExecution`'s shape exactly: one record per
  export run, owned `ExportBatchParameter` collection, `Pending → Running → Completed/Failed` lifecycle.
- **Import pipeline**: `UploadImportFileCommand` (File Upload Security per security-standard.md — allowed
  type by declared format not client Content-Type, configurable size limit, renamed on disk, stored outside
  web root; `IFileVirusScanner` hook point always called, shipped `NoOpFileVirusScanner` explicitly
  documented as not a real control) → `ValidateImportCommand` (rejects wrong column schema/malformed files
  outright, computes within-file duplicates from the provider's `NaturalKeyColumns`, delegates
  against-existing duplicates and field validation to the provider, produces the `ImportValidationReport`) →
  `CommitImportCommand` (only after `Status == Validated`; commits one row at a time so a single row's
  failure never blocks or corrupts others — "record exactly how many succeeded") →
  `RollbackImportBatchCommand` (reverses every row recorded as `Created`, one reversal at a time, recording
  any individual reversal failure rather than claiming a false full rollback).
- **`RolePermissionAssignmentImportProvider`** (`Core.RolePermissionAssignment`) — the one Import
  demonstration provider, dispatching Permission's own existing `GrantPermissionCommand`/
  `RevokePermissionCommand`/`SearchRolesQuery`/`GetPermissionCatalogQuery` through a direct
  `ERP.Modules.Permission.Application` project reference and MediatR `ISender`, identical Core-to-Core
  reasoning to Reporting Engine's own `AuditLogReportDataProvider`. Every row it commits is a pure creation
  (a new permission grant), so its own rollback is honestly complete — see the module README's "Rollback
  scope" section for exactly what the *framework* guarantees in general (creates only, not updates).
- **`GetErrorReportQuery`** — downloadable CSV/Excel artifact listing every failed/duplicate row, projected
  from the same `ImportValidationReport` data through Reporting Engine's own exporters.
- **REST API**: `ImportsController` (`/api/v1/core/imports` — upload/get/validate/validation-report/
  error-report/commit/rollback) and `ExportsController` (`/api/v1/core/exports` — get/download/run/
  run-async), gated by `ImportExport.Import.Upload/Validate/Commit/Rollback/Read` and
  `ImportExport.Export.Run/Read`.
- **Frontend**: `frontend/src/modules/core/import-export/` — `ImportWizardView.vue` (a fully reusable,
  `EntityKey`-driven Upload → Validation Report → Confirm Commit → Result wizard with an error-report
  download link and a Rollback action) and `ExportRunView.vue` (pick EntityKey + filters → download).
  Routed under `/core/import-export/*`.
- A real EF Core pitfall was found and fixed during this pass: `ImportBatch.Commit()` adds brand-new owned
  `ImportBatchRow` entities to an aggregate already persisted (with zero rows) and reloaded in the same
  request — an ambiguity Reporting/Dashboard's own owned collections never hit, since theirs are only ever
  populated once, before their aggregate's first save. EF Core's default handling of an already-keyed
  dependent reached only via navigation fix-up is to treat it as an update, producing a spurious
  `DbUpdateConcurrencyException` ("0 rows affected") for a ledger row that does not exist yet.
  `ImportBatchRepository.Update()` now records which row ids existed at load time and forces
  `EntityState.Added` only for rows absent from that snapshot, leaving legitimately-mutated existing rows
  (e.g. `RollbackImportBatchCommand`'s `IsRolledBack` flag) to EF's own correct change detection. Documented
  in full in the module README as a genuine, reusable lesson for any future owned-collection-added-after-
  first-save scenario.
- 1 EF Core migration (`InitialCreate`, `importexport` schema — `ImportBatch`/`ImportBatchRow`/
  `ExportBatch`/`ExportBatchParameter` tables).
- **ERP.WebHost**: composes the new module (`AddImportExportModule`, controller `AddApplicationPart`);
  `ERP.slnx` extended with the 6 new ImportExport src/test projects.
- 46 new automated tests (26 unit — full `ImportBatch`/`ExportBatch` lifecycle including every
  invalid-transition path, `CsvFileParser` RFC 4180 correctness including quoted/embedded-comma fields and
  malformed/empty-file rejection — + 20 integration — SQLite-backed repository round-trip proving the
  rollback ledger survives a save/reload cycle, a RowVersion concurrency test, a true end-to-end test
  (upload a real CSV file against the real `RolePermissionAssignmentImportProvider` → validate, including
  within-file and against-existing duplicate detection → commit, real per-row Grant calls through a faked
  Permission `ISender` boundary → verify the grants exist → rollback, real per-row Revoke calls → verify
  they are gone), a wrong-column-schema rejection test, a malformed-file rejection test, an
  `ExportBatchRunner` end-to-end test proving Reporting Engine's exporters are reused unchanged, and
  permission-policy reflection tests) — solution total **750 → 796**, all passing, zero regressions.
- `dotnet build ERP.slnx`: 0 errors. Frontend: `vue-tsc -b` (type-check) passes clean for all code including
  this module.

### Known gaps (see src/Modules/Core/ImportExport/README.md for the full list)

- **Import Commit is always synchronous** — no Hangfire-queued commit path exists yet (Export does have one,
  `RunExportAsyncCommand`). A straightforward follow-up for very large valid-row-counts.
- **Virus scanning is a documented no-op** (`NoOpFileVirusScanner`) — no real AV engine is wired in.
- **Update-rollback is not implemented** for the general case — only `Created` rows are reversible; the
  demo provider never updates, so its own rollback is honestly complete, but a future provider whose
  `CommitRowAsync` updates existing data must handle its own before-update snapshot/reversal.
- **Filesystem-based storage**, not object storage — same multi-instance-deployment gap as Reporting
  Engine's own result storage.
- **No approval workflow gate** — judged out of proportion without a second, genuinely high-risk provider to
  justify it; documented as a straightforward future extension point instead of built speculatively.
- **No rich column-mapping UI** — the uploaded file's header row must already match the target provider's
  declared column names exactly.

**Phase 3.2 — Platform Foundation Wave 1 status: all three capabilities (Reporting Engine, Dashboard
Framework, Import/Export Framework) are now complete.**

## Phase 3.2 Architecture Review (2026-07-12)

A full cross-module architecture review of the three Phase 3.2 capabilities (Reporting Engine, Dashboard
Framework, Import/Export Framework), each of which was built sequentially and reads/builds on the last.
Scope: `src/Modules/Core/{Reporting,Dashboard,ImportExport}/**`, `tests/{Reporting,Dashboard,ImportExport}/**`,
`frontend/src/modules/core/{reporting,dashboard,import-export}/**`, plus one pre-existing, already-flagged
frontend build bug outside the three modules. No other module (Sales, Inventory, RuleEngine, Identity,
Permission, Organization, Workflow, Notification, Audit, Master Data) was touched, and Phase 3.3 was not
started.

### Reviewed (checklist items 1-9)

1. **Cross-module cohesion / no scope creep** — confirmed: file timestamps show Reporting/Dashboard/
   ImportExport were authored in a contiguous window strictly after every other module's last change; no
   Sales/Inventory/RuleEngine/Master-Data file was modified. Each module's one demonstration provider
   remains Core/platform-only (Audit Log; Audit Log + Reporting execution history; Audit Log export +
   Role-Permission-assignment import). No issue found.
2. **Provider-registry consistency** — confirmed Dashboard's and ImportExport's DI extensions never
   re-register `IReportDataProviderRegistry` (only add their own `IReportDataProvider`), and
   `Program.cs`'s `AddReportingModule` → `AddDashboardModule` → `AddImportExportModule` order is safe
   (collection-based `IEnumerable<IReportDataProvider>` resolution, no singleton shadowing).
   ImportExport's `IImportableEntityProvider`/`IImportableEntityProviderRegistry` is a distinct, necessary
   abstraction for the Import half (Reporting has no equivalent), not a duplicate of the report-provider
   registry; Export correctly reuses Reporting's registry/exporters directly. No issue found.
3. **DDD compliance** — every new aggregate (`ReportDefinition`/`ReportExecution`/`ReportSchedule`,
   `DashboardDefinition`/owned `DashboardWidget`, `ImportBatch`/`ExportBatch`) has a private constructor, a
   `Create`/`Request`/`Upload` factory, explicit named transitions, and one domain event per transition; no
   Application handler mutates entity state directly. No issue found.
4. **CQRS compliance** — commands return DTOs/ids/void, never entities; queries do not mutate. Every
   command across all three modules already has a FluentValidation validator (contrary to the platform-wide
   gap flagged in the Sales review, these three modules did not ship without them). **Fixed**: `Create`/
   `UpdateDashboardDefinitionCommand`'s `ColumnCount`/`RowHeightPx`/`GapPx` were silently normalized to
   defaults by `DashboardLayout`'s constructor when a caller passed zero/negative values, instead of being
   rejected — added `GreaterThan(0)`/`GreaterThanOrEqualTo(0)` validator rules (applied only `.When(...HasValue)`,
   since the fields are optional) in both commands so invalid explicit input now fails validation instead of
   being silently coerced.
5. **API consistency** — compared all ~6 new controllers against each other and against Sales'
   `PromotionsController`: identical `ApiResponse<T>` envelope, no per-controller try/catch (global
   middleware), no `[SwaggerOperation]` usage anywhere in the solution (pre-existing, uniform),
   `[ProducesResponseType]` used identically, `api/v1/...` versioned routes, the shared
   `PagedQueryParameters` (`Page`/`PageSize`/`Sort`/`Descending`/`Keyword`) used identically, and the same
   `[Authorize(Policy = "Module.Resource.Action")]` pattern throughout. No issue found (Core modules
   correctly omit Sales' Company-scoping, since they are platform-wide, not company-scoped, resources).
6. **Permission consistency** — every permission string across the three modules follows
   `Module.Resource.Action` exactly. `Reporting.Schedule.Delete` was checked against the "Delete vs Archive/
   Cancel" drift risk called out in this review's own brief; a platform-wide survey confirmed `Delete` is
   the established convention for resources with a true soft-delete-and-exclude lifecycle
   (`Identity.User.Delete`, `Permission.Role.Delete`, `Organization.Company/Department.Delete`), distinct
   from `Archive` (visible-but-inactive lifecycle: `Reporting/Dashboard.Definition.Archive`,
   `Sales.Promotion/CommissionPlan.Archive`) and `Cancel` (aborting an in-flight/queued action:
   `Sales.Shipment/InvoiceRequest.Cancel`). `ReportSchedule.Delete()` genuinely soft-deletes
   (`MarkDeleted`), so it correctly matches the `Delete` family, not a drift. No issue found.
7. **Audit/Notification integration** — traced one mutating command per module
   (`CreateReportDefinitionCommand`, `CreateDashboardDefinitionCommand`, `UploadImportFileCommand`/
   `CommitImportCommand`) to the shared `AuditBehavior` MediatR pipeline, which publishes a real
   `AuditEntryRequested` for every `IAuditableCommand`. Reporting's async-execution-complete and
   ImportExport's async-export-complete notification handlers both publish the real, shared
   `NotificationRequested` record from `ERP.BuildingBlocks.Application.Notifications` — no local/stub
   duplicate type exists in any of the three modules. No issue found.
8. **Test coverage / true end-to-end claims** — verified Reporting's `ReportExecutionEndToEndTests`,
   Dashboard's `GetDashboardDataQueryEndToEndTests`, and ImportExport's `RolePermissionAssignmentEndToEndTests`
   each use a real SQLite-backed `DbContext`/repository for their own module, exercise the real production
   provider implementation (not a mocked `IReportDataProvider`), and assert on real persisted/computed
   values (exact CSV bytes reloaded post-`ChangeTracker.Clear()`, a real computed KPI value, real
   grant/revoke state) rather than "no exception thrown." No issue found.
9. **Documentation cross-consistency** — the three READMEs use "provider"/"registry"/"demonstration"
   consistently. **Fixed**: the Import/Export capability was inconsistently named "Import/Export Engine"
   (Dashboard's and Reporting's own READMEs, and PROGRESS.md's capability checklist/pending/tech-debt
   entries, and BACKLOG.md) versus "Import/Export Framework" (its own README and PROGRESS.md's Phase 3.2
   status line — the name it actually shipped under). Standardized every current-state reference to
   "Import/Export Framework"; each module's own historical "known gaps" scope statement (accurate as of
   when that module's own pass was written) was left as-is. Also fixed PROGRESS.md's Phase 3.2 heading,
   which omitted Import/Export from its title despite the section body already listing all three as
   complete.

### Vue frontend build bug (out-of-module-scope, fixed as instructed)

`frontend/src/modules/sales/customer-pricing/views/CustomerPriceDetailView.vue` broke `npx vite build`
(while `vue-tsc -b` passed clean) because two independent conditional pairs were interleaved by tag instead
of grouped: `<dt v-if>`/`<dd v-if>` followed by `<dt v-else>`/`<dd v-else>` as four separate sibling
elements. Vue's compiler resolves `v-if`/`v-else` chains by node sibling order, not by matching tag name, so
the `<dt v-else>` was treated as the `<dd v-if>`'s else-branch, leaving the trailing `<dd v-else>` with no
adjacent `v-if`/`v-else-if` — a compile-time error only `vite build`'s production compile path surfaces.
Fixed by wrapping each branch's `dt`+`dd` pair in its own `<template v-if>`/`<template v-else>` block so the
two conditional pairs are no longer interleaved as raw siblings. `npx vite build` now succeeds end to end.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` 796 passing, 0 failures; `npx vite build`
  failing (the bug above).
- After all fixes: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` **796 passing, 0 failures — no
  regression**; `npx vite build` succeeds cleanly end to end.

**This is the last step of Phase 3.2. Phase 3.3 was not started.**

## Phase 3.5 — Attachment Foundation (2026-07-14)

Phase 3.3 (Sales Dashboard, Reports & Analytics) was explicitly **deferred, not skipped-forever**, by
direct instruction: dashboards/analytics should be built once core business modules exist to report on,
not before. Phase 4 (Purchase) was revised to start next, scoped to its transactional core (Purchase
Request, RFQ, Supplier Quotation, Purchase Order, Goods Receipt, Purchase Return) — Vendor Evaluation,
Supplier Contract, Purchase Dashboard, and Purchase Reports deferred out of this phase for the same reason.

Ahead of Phase 4, this pass built the **Attachment Foundation** — pulling Phase 3.4's "Attachment /
Document Storage" line item out and building it standalone as a new Core module, scoped to the explicit
minimum requested: metadata, storage abstraction, entity reference, upload, download, delete, version
metadata, permission integration, audit logging. Explicitly **not** built: OCR, document approval, full
document management, document workflow, electronic signatures, or a Purchase-specific attachment system.

### Added

- **Attachment module** (`ERP.Modules.Attachment`, new Core module under `src/Modules/Core/Attachment`):
  `AttachmentFile` aggregate (Company-owned; named `AttachmentFile` rather than `Attachment` to avoid a
  type/namespace-segment collision with `ERP.Modules.Attachment`) with a plain `EntityType` string (e.g.
  `"Purchase.Rfq"`, `"Purchase.PurchaseOrder"`, `"Sales.SalesOrder"`, `"MasterData.Customer"`,
  `"MasterData.Supplier"`) + `EntityId` association — deliberately not an enum, so no consuming module ever
  requires a code change inside this module (module-boundary-standard.md). Owned `AttachmentVersion`
  collection (own table): one immutable record per uploaded version, SHA-256 `ContentHash` computed at
  upload and **recomputed on every download**, throwing `AttachmentIntegrityException` on mismatch — the
  Hash Verification control (`docs/architecture.md`'s File Storage section) neither ImportExport nor
  Reporting's own local file storage implements today.
- `IAttachmentFileStorage`/`LocalAttachmentFileStorage`: File Upload Security controls mirroring
  ImportExport's own (`security-standard.md`) — extension allow-list (never trusting client Content-Type),
  configurable size limit (default 50 MB), renamed-to-generated-name storage, outside web root, versioned
  storage path (`{tenant}/{company}/{attachmentId}/{version}/...`) so a new version never overwrites a
  prior one.
- `IAttachmentVirusScanner`/`NoOpAttachmentVirusScanner`: documented no-op hook, same pattern as
  ImportExport's `IFileVirusScanner` — not a real control, wiring a real AV engine later is a one-line DI
  change.
- `AttachmentsController` (`/api/v1/core/attachments` — upload, upload new version, download, list by
  entity, list versions, delete), gated by `Attachment.File.Upload/Download/Read/Delete` permission
  policies, verified by `AttachmentPermissionTests`' reflection-based check.
- Full `IAuditableCommand` integration on Upload/AddVersion/Delete, picked up automatically by the shared
  `AuditBehavior` pipeline. Soft delete only (`AttachmentFile.Delete()`) — CLAUDE.md's "never hard delete
  business data"; physical file purge is a documented future retention job, not built in this pass.
- `AttachmentDbContext` (schema `attachment`), `AttachmentRepository` (handles the same EF Core
  client-assigned-key ambiguity for its owned `AttachmentVersion` collection that `ImportBatchRepository`
  documents for `ImportBatchRow`), `AttachmentUnitOfWork`, `InitialCreate` migration.
- Frontend: `frontend/src/modules/core/attachments/` — `api.ts` (multipart upload/version, blob download,
  list, delete; mirrors ImportExport's own multipart pattern), `types.ts`, and
  `components/AttachmentPanel.vue` — the first reusable, embeddable, permission-aware upload widget in this
  frontend. No standalone route added; nothing to embed it into yet since Purchase's own views don't exist
  in this pass. `i18n/en.ts` gained an `attachment:` namespace.
- `docs/standards/module-boundary-standard.md`'s Core-module list now includes Attachment.
- Proven against all five entities Phase 3/Phase 4 will consume it from — `Purchase.Rfq`,
  `Purchase.PurchaseOrder`, `Sales.SalesOrder`, `MasterData.Customer`, `MasterData.Supplier` — via
  parameterized unit and end-to-end integration tests, before any of those Purchase aggregates exist as
  real code (mirroring how ImportExport/Reporting/Dashboard proved their own plugin seams against a
  Core/platform demonstration concept before any business module used them).
- 37 new tests (16 unit — `AttachmentFile` guard clauses, version increment, delete idempotency, and an
  `[Theory]` over every consuming module's EntityType string; 21 integration — SQLite-backed repository
  round-trip proving version history survives a save/reload cycle, a RowVersion concurrency test, a
  soft-delete exclusion test, a real end-to-end pipeline test (upload → new version → download both
  versions → delete) parameterized over all five EntityTypes against real `LocalAttachmentFileStorage`, a
  hash-tampering integrity-failure test, and the permission-policy reflection tests) — solution total
  796 → 833, zero regressions.

### Known gaps

- Filesystem-based storage, not real object storage — same multi-instance-deployment gap as
  ImportExport/Reporting's own local storage.
- Virus scanning is a documented no-op.
- No Preview (also named in `docs/architecture.md`'s File Storage section) — out of the stated minimum
  scope for this pass.
- Physical file purge on delete is not implemented.
- No download audit trail (the shared `AuditBehavior` only fires on commands/mutations, not queries).

### Roadmap decisions recorded for the next pass (Phase 4 — Purchase)

- Phase 4's Goods Receipt still depends on a real Inventory stock-posting mechanism (`StockItem.Receive`
  remains an explicitly-documented placeholder). Decision: when Goods Receipt implementation begins, pull
  forward a **minimal** Inventory Stock Ledger slice (not Phase 5's full build-out) rather than posting
  against the placeholder or deferring Goods Receipt out of Phase 4 entirely.
- See `PROGRESS.md`'s "Revision — 2026-07-14" and `BACKLOG.md` for the full reasoning and the items
  deferred out of Phase 3.3/Phase 4.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` 796 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings from Attachment's own projects; `dotnet test
  ERP.slnx` **833 passing, 0 failures — no regression**; `npx vue-tsc --noEmit` and `npx vite build` both
  succeed cleanly for the frontend.

**This is the last step of Phase 3.5. Phase 4 — Purchase is now the current phase.**

## Purchase Request (2026-07-14)

Phase 4 (Purchase)'s first feature, scoped to exactly the requirements given: Purchase Request, Request
Items, Request Status, Approval Workflow, Priority, Required Date, Budget Reference, Cost Center,
Department — integrated with Organization, Product, Warehouse, Attachment Foundation, Notification, and
Workflow. RFQ, Supplier Quotation, Purchase Order, Goods Receipt, and Purchase Return are explicitly **not**
built in this pass.

### Added

- **Purchase module** (`ERP.Modules.Purchase`, new top-level module under `src/Modules/Purchase` — Level 3
  per `docs/product/MODULES.md`'s dependency hierarchy, alongside Sales/Inventory/Warehouse): `PurchaseRequest`
  aggregate (Company-owned), a deliberate mirror of Sales' own `Quotation` shape (private ctor + `Create()`
  factory, enum `Status` with explicit named transitions, owned child collection, one `DomainEvent` per
  transition) — `Code` (unique per company), `DepartmentId`, `RequestedBy`/`RequestedByName`, `Priority`
  (Low/Medium/High/Urgent), `RequiredDate`, `CostCenter`/`BudgetReference` (free-form — no Cost Center or
  Budget master-data module exists yet), `Status` (Draft/Submitted/Approved/Rejected/Cancelled),
  `WorkflowInstanceId`. Owned `PurchaseRequestLine` collection (`ProductId`/`Description`/`Quantity`/
  `WarehouseId`/`Remark`, no pricing fields — that is RFQ/Supplier Quotation's job).
- **Cross-module validation**: new `IDepartmentValidationService` (`GET /api/v1/core/departments/{id}`) —
  the first consumer to close a gap Sales itself left open (Sales accepts `DepartmentId` unvalidated on
  `SalesOrder`/`Quotation`); `IProductValidationService` (`GET /api/v1/master/products/{id}`, checking
  `IsPurchasable`); `IWarehouseValidationService` (`GET /api/v1/master/warehouses/{id}`) — all three mirror
  Sales' own local port+HTTP-implementation pattern (module-boundary-standard.md: never a direct
  repository/DbContext reference across modules).
- **Workflow integration**: `IWorkflowService.StartApprovalAsync("PurchaseRequestApproval",
  "Purchase.PurchaseRequest", ...)` on Submit; `PurchaseRequestWorkflowOutcomeHandler :
  INotificationHandler<ApprovalOutcomeAnnounced>` is the only place `Approve()`/`Reject()` are called (no
  public Approve/Reject API endpoint — the decision happens through Workflow's own API, exactly as
  `Quotation` already established). This is the **simple** Workflow pattern (`Quotation`/`SalesReturn`'s own
  approach), deliberately not the richer Sales-owned `SalesOrderApproval` pattern — nothing in this
  feature's requirements needs parallel/delegation/escalation semantics Workflow's linear engine can't
  express.
- **Notification integration**: `PurchaseRequestApprovedNotificationHandler`/
  `PurchaseRequestRejectedNotificationHandler` notify the original requester once the Workflow outcome has
  been applied — the first genuine Notification integration in either Sales or Purchase (the earlier
  Attachment Foundation investigation found Sales itself has none for SalesOrder submit/approve/reject).
- `PurchaseRequestsController` (`/api/v1/purchase/purchase-requests` — search, get, create, submit, cancel),
  gated by `Purchase.PurchaseRequest.Create/Read/Submit/Cancel` permission policies (per-action granularity,
  matching ImportExport's own convention), verified by `PurchaseRequestPermissionTests`' reflection-based
  check.
- Full `IAuditableCommand` integration on Create/Submit/Cancel.
- `PurchaseDbContext` (schema `purchase`), `PurchaseRequestRepository`, `PurchaseRequestSearchReadStore`,
  `PurchaseUnitOfWork`, `InitialCreate` migration.
- **Attachment Foundation integration**: `PurchaseRequest`'s `EntityType` is `"Purchase.PurchaseRequest"` —
  Attachment's own `AttachmentPipelineEndToEndTests`/`AttachmentRepositoryTests` were extended with a new
  `[Theory]` case for it (alongside the pre-existing `Purchase.Rfq`/`Purchase.PurchaseOrder` cases), proving
  the association contract before RFQ/PO exist as real code.
- Frontend: `frontend/src/modules/purchase/purchase-requests/` — `api.ts`, `types.ts`,
  `PurchaseRequestListView.vue`/`CreateView.vue`/`DetailView.vue`, mirroring
  `frontend/src/modules/sales/quotations/` exactly, including reusing the existing shared `workflowApi`
  client for Approve/Reject (no Purchase-specific approve/reject endpoint) and embedding
  `AttachmentPanel.vue` in the detail view — the first real usage of that component since it was built.
  Routed under `/purchase/purchase-requests/*`.
- `src/Modules/Purchase/README.md` — full module documentation including the Quotation-vs-SalesOrder
  Workflow-pattern rationale.
- 27 new tests (15 unit — `PurchaseRequest` guard clauses and full lifecycle including every
  invalid-transition path; 12 integration — SQLite-backed repository round-trip, a RowVersion concurrency
  test, the permission-policy reflection tests, and a true end-to-end pipeline test: Create → Submit → the
  Workflow module announces a final Approved outcome → the requester is notified, plus a
  non-final-approval-is-ignored test) + 2 new Attachment `[Theory]` cases — solution total 833 → 862, zero
  regressions.

### Known gaps

- CostCenter/BudgetReference are free-form, unvalidated fields — no owning module exists yet.
- No approver notification on Submit — no approver-identity/contact resolution exists yet (Organization's
  own `Department.ManagerId` is itself an unvalidated Guid with no contact information attached).
- No download/read audit trail (inherited scope limit of the shared `AuditBehavior` pipeline, which only
  fires on commands/mutations).
- No Import/Export, Dashboard, or Reports for Purchase Request — explicitly out of scope per the Phase
  3.3/4 roadmap revision.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` 833 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings from Purchase's own projects; `dotnet test
  ERP.slnx` **862 passing, 0 failures — no regression**; `npx vue-tsc --noEmit` and `npx vite build` both
  succeed cleanly for the frontend.

**This is the last step of Purchase Request. Phase 4 — Purchase continues with RFQ next; stopping here as instructed.**

## RFQ (2026-07-15)

Phase 4 (Purchase)'s second feature, scoped to exactly the requirements given: create an RFQ from one or
more Approved Purchase Requests, multiple Suppliers, multiple products/quantities, RFQ Numbering,
Expiration Date, Status, Supplier Invitation, Cancellation, Revision, History — integrated with Purchase
Request, Supplier, Product, Attachment Foundation, Notification, Workflow, and Audit. Full business analysis
lives in `docs/specifications/usecases/purchase/RFQ.md` (new — this is the first Purchase feature to get a
formal spec before implementation, following the CLAUDE.md-mandated BA → Architecture → Implementation
workflow, unlike Purchase Request which proceeded on inferred rules). Supplier Quotation, Purchase Order,
Goods Receipt, and Purchase Return remain explicitly **not** built in this pass.

### Added

- **`Rfq` aggregate** (Company-owned, sibling to `PurchaseRequest` in the same `ERP.Modules.Purchase.*`
  projects): `Code` (unique per company, generated in-module — see "Numbering correction" below),
  `PreviousRfqId` (nullable, set only on a Revision), `ExpirationDate`, `Remark`, `Status`
  (Draft/Sent/Closed/Expired/Cancelled). Owned `RfqLine` (`ProductId`/`Description`/`Quantity`/
  `WarehouseId`, no pricing — that remains Supplier Quotation's job), `RfqSourceRequest` (one row per
  contributing Purchase Request), `RfqSupplierInvitation` (`SupplierId`/`InvitedAt`, the only collection
  mutable after Create). Lines are **derived, not hand-typed** — `RfqLineDerivation` (Application layer)
  unions every source Purchase Request's lines by `(ProductId, WarehouseId)`, summing Quantity; the
  aggregate guards the result (≥1 line, no duplicate pairs, ≥1 source request, `ExpirationDate` in the
  future).
- **Numbering correction**: `PRODUCT.md`/`ROADMAP.md`/`MODULES.md` list a platform Document Number module
  under Phase 1, but `PROGRESS.md`'s actual completed-module checklist never included it and it was never
  built. Per `MODULES.md`'s "never invent a new module" rule, RFQ generates its own `Code` in-module instead
  — `IRfqNumberGenerator`/`RfqNumberGenerator` increments a company-scoped `RfqNumberSequence` row inside a
  Serializable-isolation transaction, producing `RFQ-{CompanySequence:D6}`.
- **Status lifecycle with lazy Expiration**: `Draft → Sent → Closed`/`Expired`; `Draft`/`Sent → Cancelled`.
  No background sweep exists — `Rfq.ApplyExpirationIfDue` is called by every command handler before its own
  guard check, self-healing a Sent-past-`ExpirationDate` RFQ to `Expired` on the next mutation attempt;
  `RfqEffectiveStatusCalculator` projects the same effective value on read paths without mutating anything.
- **Revision**: `ReviseRfqCommandHandler` (Application-layer orchestration, not a Domain-level "copy
  constructor") — marks the previous `Rfq` superseded (`MarkSupersededByRevision`, always ends Cancelled),
  computes a `RFQ-###-R{n}` code (`RfqRevisionCodeGenerator`), then replays the previous version's
  lines/source-requests/suppliers through the same public `Create`/`InviteSupplier` methods Create-time
  population already uses. `NewExpirationDate` is a required input (not copied forward), since a superseded
  RFQ may already have an expiration date in the past.
- **Cross-module validation**: new `ISupplierValidationService`/`HttpSupplierValidationService`
  (`GET /api/v1/master/suppliers/{id}`, checking `Status == Active`, also returning `Name` for the Send
  notification) — mirrors `IProductValidationService` exactly. Product/Warehouse are not re-validated a
  second time on RFQ lines (the source Purchase Request already did); only each source Purchase Request's
  own `Approved` status and Company match are re-checked.
- **Workflow**: deliberately **not used** for RFQ status transitions — Send/Close/Cancel/Revise are direct,
  permission-gated commands, since sending/closing/cancelling/revising an RFQ is the Purchase Officer's own
  unilateral action with no multi-party approval chain to model (same reasoning as Commission's own
  Approve/Reject/Settle/Void).
- **Notification integration**: `RfqSentNotificationHandler` notifies each invited Supplier once Sent,
  addressed by `Name` resolved via `ISupplierValidationService`.
- `RfqsController` (`/api/v1/purchase/rfqs` — search, get, create, invite/remove supplier, send, close,
  cancel, revise), gated by `Purchase.Rfq.Create/Read/Invite/Send/Close/Cancel/Revise` permission policies,
  verified by `RfqPermissionTests`' reflection-based check.
- Full `IAuditableCommand` integration on Create/Invite/Remove/Send/Close/Cancel/Revise.
- `RfqConfiguration`, `RfqRepository` (applies the same client-assigned-key fix Attachment's own
  `AttachmentRepository` documents for `AttachmentVersion`, needed here for `RfqSupplierInvitation`),
  `RfqSearchReadStore`, `RfqNumberSequence`, `AddRfq` migration.
- **Attachment Foundation integration**: `Rfq`'s `EntityType` is `"Purchase.Rfq"` — already reserved and
  proven in Attachment's own test suite ahead of this feature; no Attachment-side changes needed.
- Frontend: `frontend/src/modules/purchase/rfqs/` — `api.ts`, `types.ts`,
  `RfqListView.vue`/`RfqCreateView.vue`/`RfqDetailView.vue`, mirroring the Purchase Request frontend's own
  shape, embedding `AttachmentPanel.vue` in the detail view. Routed under `/purchase/rfqs/*`; nav links for
  both Purchase Requests and RFQs added to `DefaultLayout.vue` (neither had one before this pass).
- `docs/specifications/usecases/purchase/RFQ.md` — full Business Analysis + Architecture Notes.
- `src/Modules/Purchase/README.md` updated with a full RFQ section, including the numbering correction and
  the security-review finding/fix below.
- 78 new tests (44 unit — `Rfq` guard clauses/full lifecycle, `RfqLineDerivation`'s union/sum algorithm,
  `RfqRevisionCodeGenerator`'s suffix computation; 34 integration — SQLite-backed repository round-trip
  including the owned-collection fix, a RowVersion concurrency test, the permission-policy reflection
  tests, true end-to-end pipeline tests covering Create → Invite → Send → Supplier notified → Close, the
  lazy-Expired transition, and Revise superseding the previous version, plus two cross-company isolation
  regression tests) — solution total 862 → 913, zero regressions.

### Security review finding and fix (this pass)

A review of the new handlers found `GetRfqByIdQuery` and every mutating RFQ command loaded the aggregate by
id alone, with no check that it belonged to the caller's Company — an IDOR risk letting a user authenticated
against one Company read or act on another Company's RFQ simply by knowing its Guid. (The same
load-by-id-only pattern exists on Purchase Request's own handlers today — an inherited platform gap, out of
this task's scope to fix, but not one this new feature should repeat.) Fixed via `RfqCompanyGuard
.EnsureBelongsToCompany`, called immediately after every `GetByIdAsync` in every RFQ handler, throwing
`EntityNotFoundException` rather than a Forbidden-style error to avoid revealing that a record exists in
another Company at all. Locked in by two new regression tests.

### Known gaps

- No background Expiration sweep — see "Status lifecycle with lazy Expiration" above.
- `RfqNumberGenerator`'s Serializable isolation is not fully guaranteed under SQLite (the test provider);
  SQL Server (the real deployment target) enforces it properly.
- No supplier-facing response channel — Supplier Quotation, out of scope here, will need to solve this.
- The cross-company IDOR gap this pass fixed for RFQ still exists on Purchase Request's own handlers — not
  fixed here since the task scope was RFQ only; flagged for a future pass.
- No Import/Export, Dashboard, or Reports for RFQ — explicitly out of scope per the Phase 4 roadmap
  revision, same reasoning as Purchase Request.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` 862 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings from Purchase's own projects; `dotnet test
  ERP.slnx` **913 passing, 0 failures — no regression**; `npx vue-tsc --noEmit` succeeds cleanly for the
  frontend.

**This is the last step of RFQ. Phase 4 — Purchase continues with Supplier Quotation next; stopping here as
instructed.**

## Supplier Quotation (2026-07-15)

Phase 4 (Purchase)'s third feature, scoped to exactly the requirements given: Supplier Response, multiple
quotation revisions, Unit Price, Discount, Tax, Currency, Delivery Lead Time, Valid Until, Incoterms,
Payment Terms, Remarks, Attachment support, plus a comparison capability across multiple quotations for one
RFQ (price/delivery/lead-time comparison, weighted scoring, recommended supplier) — integrated with RFQ,
Supplier, Product, Currency, Tax, Attachment Foundation, Notification, Workflow, and Audit. Full business
analysis lives in `docs/specifications/usecases/purchase/SupplierQuotation.md`. Purchase Order, Goods
Receipt, and Purchase Return remain explicitly **not** built in this pass.

### Added

- **`SupplierQuotation` aggregate** (Company-owned, sibling to `Rfq`/`PurchaseRequest`): `Code` (unique per
  company, generated in-module — same numbering correction RFQ established, no Document Number module
  exists), `RfqId`, `SupplierId` (must be among the referenced Rfq's own invited Suppliers),
  `PreviousSupplierQuotationId` (Revision only), `CurrencyId`/`ExchangeRate` (frozen at entry),
  `ValidUntil`, `DeliveryLeadTimeDays`, `Incoterms`/`PaymentTerms` (free-form — no owning master-data module
  yet), `Remark`, `Status` (Draft/Submitted/Accepted/Rejected/Expired/Cancelled). Owned
  `SupplierQuotationLine` (`ProductId`/`Quantity`/`UnitPrice`/`DiscountPercentage`/`TaxProfileId`/
  `LineTotal`) — every line's `ProductId` must be present on the referenced Rfq's own Lines (Application-
  layer cross-aggregate rule); Quantity may legitimately differ from the RFQ's own requested quantity.
- **Status lifecycle mirrors Quotation/Purchase Request, not RFQ**: Submit starts a real Workflow approval
  instance (`"SupplierQuotationApproval"`); `SupplierQuotationWorkflowOutcomeHandler` is the only place
  `Accept()`/`Reject()` are called — no direct Accept/Reject API endpoint. Accepting a Supplier's offer is a
  commitment-adjacent decision worth an internal review step, unlike RFQ's own unilateral procurement
  actions. Expiration is lazy (no background sweep), same simplification as RFQ's own.
- **Revision**: `ReviseSupplierQuotationCommandHandler` mirrors `ReviseRfqCommandHandler` exactly —
  supersede-and-replay through the ordinary `Create` factory, a required fresh `ValidUntil`. Extracted the
  identical suffix-computation algorithm both features need into a new shared
  `Application/Common/Services/RevisionCodeGenerator.cs` (moved from RFQ's own original
  `Rfqs/Services/RfqRevisionCodeGenerator.cs`, which is now deleted) rather than duplicating it — `ReviseRfqCommand`
  was updated to use the shared copy too, with no behavior change (verified by the existing RFQ revision
  tests still passing unchanged).
- **Comparison / Scoring** — the extensible, non-hardcoded selection-policy requirement:
  `CompareSupplierQuotationsQuery` (`GET /api/v1/purchase/rfqs/{rfqId}/supplier-quotations/comparison`, an
  absolute route override nested under RFQ's own prefix since comparison is fundamentally an RFQ-scoped
  view) operates read-only over every non-Cancelled Supplier Quotation for one RFQ — tax-inclusive total
  price (`ITaxProfileService.GetRateAsOfAsync`, converted via each quotation's own frozen `ExchangeRate`) and
  delivery lead time are computed, then scored by the new pluggable `ISupplierQuotationScoringPolicy` port
  under caller-supplied (or default 50/50) weights. The shipped `DefaultSupplierQuotationScoringPolicy` is a
  pure min-max-normalize-then-weight algorithm; a future `RuleEngineSupplierQuotationScoringPolicy` could
  implement the same interface with zero change to the query handler. **Recommended Supplier is a computed
  suggestion only** — nothing in this feature transitions any quotation's Status based on it; Accept/Reject
  remains the Purchase Officer's own Workflow-mediated decision. Expired quotations remain in the table
  (flagged) but are never recommended; Cancelled quotations are excluded entirely; ties are broken
  deterministically by earliest `CreatedAt`.
- **Cross-module validation**: new `ICurrencyValidationService`/`HttpCurrencyValidationService` and
  `ITaxProfileService`/`HttpTaxProfileService` (Purchase-owned copies mirroring Sales' own identically-named
  ports exactly, per the no-shared-library convention). `ISupplierValidationService` is reused unchanged
  from RFQ.
- **Notification integration**: `SupplierQuotationAcceptedNotificationHandler`/`RejectedNotificationHandler`
  notify the Supplier by name, resolved via the existing `ISupplierValidationService`.
- `SupplierQuotationsController` (`/api/v1/purchase/supplier-quotations` — search, get, create, submit,
  cancel, revise, plus the nested comparison route), gated by
  `Purchase.SupplierQuotation.Create/Read/Submit/Cancel/Revise` permission policies (`Compare` reuses
  `Read`), verified by `SupplierQuotationPermissionTests`' reflection-based check.
- Full `IAuditableCommand` integration on Create/Submit/Cancel/Revise.
- `SupplierQuotationConfiguration`, `SupplierQuotationRepository`, `SupplierQuotationSearchReadStore`,
  `SupplierQuotationNumberSequence`/`SupplierQuotationNumberGenerator`, `AddSupplierQuotation` migration.
- **Attachment Foundation integration**: `Rfq`'s sibling `EntityType = "Purchase.SupplierQuotation"` — a new
  reservation, proven via 3 new `[Theory]` cases added to Attachment's own test suite
  (`AttachmentPipelineEndToEndTests`, `AttachmentRepositoryTests`, `AttachmentFileTests`).
- Frontend: `frontend/src/modules/purchase/supplier-quotations/` — `api.ts`, `types.ts`,
  `SupplierQuotationListView.vue`/`CreateView.vue`/`DetailView.vue`/`ComparisonView.vue`, mirroring RFQ's
  own frontend shape, embedding `AttachmentPanel.vue` and reusing the shared `workflowApi` client for
  Accept/Reject. Routed under `/purchase/supplier-quotations/*` and
  `/purchase/rfqs/:rfqId/supplier-quotations/comparison`; nav link added to `DefaultLayout.vue`.
- `docs/specifications/usecases/purchase/SupplierQuotation.md` — full Business Analysis + Architecture
  Notes.
- `src/Modules/Purchase/README.md` updated with a full Supplier Quotation section.
- 82 new tests (25 unit — `SupplierQuotation` guard clauses/full lifecycle,
  `DefaultSupplierQuotationScoringPolicy`'s normalization/weighting/tie-break logic; 54 integration —
  SQLite-backed repository round-trip, a RowVersion concurrency test, the permission-policy reflection
  tests, true end-to-end pipeline tests covering Create → Submit → Workflow announces Accepted → Supplier
  notified, product-not-on-RFQ/supplier-not-invited rejections, Revise superseding and carrying lines
  forward, a three-way comparison proving correct pricing/scoring/recommendation, an all-Cancelled
  empty-comparison case, and two cross-company isolation regression tests) + 3 new Attachment `[Theory]`
  cases — solution total 913 → 960, zero regressions.

### Security review — applied proactively this time

Unlike RFQ (which needed a follow-up fix after its own security review found a cross-company IDOR gap),
this feature was built with `SupplierQuotationCompanyGuard.EnsureBelongsToCompany` written into every
load-by-id handler from the start (`GetSupplierQuotationByIdQuery`, `SubmitSupplierQuotationCommand`,
`CancelSupplierQuotationCommand`, `ReviseSupplierQuotationCommand`), plus a defense-in-depth
`Where(q => q.CompanyId == companyId)` filter inside the comparison query beyond its own Rfq-level company
check. An independent security review pass of the new handlers, ports, and controller found no findings.

### Known gaps

- No background Expiration sweep — same documented simplification as RFQ's own.
- Comparison scoring weights are unvalidated query parameters — affects only the ordering/score of a
  read-only comparison the caller is already authorized to view (no security boundary crossed, no data
  mutated) — a deliberate proportionality call, not an oversight.
- No supplier-facing response channel — same reasoning as RFQ's own equivalent gap.
- Incoterms/PaymentTerms are free-form, unvalidated fields — no owning master-data module exists yet.
- No Import/Export, Dashboard, or Reports for Supplier Quotation — explicitly out of scope per the Phase 4
  roadmap revision, same reasoning as Purchase Request/RFQ.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` 913 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings from Purchase's own projects; `dotnet test
  ERP.slnx` **960 passing, 0 failures — no regression**; `npx vue-tsc --noEmit` succeeds cleanly for the
  frontend.

**This is the last step of Supplier Quotation. Phase 4 — Purchase continues with Purchase Order next;
stopping here as instructed.**

## Purchase Order (2026-07-15)

Phase 4 (Purchase)'s fourth feature, scoped to exactly the requirements given: Create Purchase Order from an
Accepted Supplier Quotation, Manual Purchase Order, Purchase Order Revision, Partial Order, Purchase Order
Status, workflow-driven Approval, Expected Delivery Date, Payment Terms, Tax, Currency, Incoterms, Buyer,
Remarks, Attachment support — integrated with Supplier Quotation, Supplier, Product, Warehouse, Currency, Tax,
Attachment Foundation, Notification, Workflow, and Audit. Full business analysis and architecture design live
in `docs/specifications/usecases/purchase/PurchaseOrder.md`. Goods Receipt and Purchase Return remain
explicitly **not** built in this pass.

### Added

- **`PurchaseOrder` aggregate** (Company-owned, sibling to `Rfq`/`SupplierQuotation`/`PurchaseRequest`):
  `Code` (unique per company, generated in-module — same numbering correction as RFQ/Supplier Quotation, no
  Document Number module exists), `SourceSupplierQuotationId` (nullable — null for a Manual order),
  `SupplierId`, `BuyerId`/`BuyerName` (captured at Create, same shape as `PurchaseRequest.RequestedBy`/
  `RequestedByName`), `PreviousPurchaseOrderId` (Revision only), `CurrencyId`/`ExchangeRate` (frozen at
  entry), `ExpectedDeliveryDate`, `Incoterms`/`PaymentTerms` (free-form — no owning master-data module yet),
  `Remark`, `Status` (Draft/Submitted/Approved/Rejected/Cancelled — `PartiallyReceived`/`Closed`
  deliberately not introduced this pass, since no command in this feature transitions into them). Owned
  `PurchaseOrderLine` (`SourceSupplierQuotationLineId` nullable/`ProductId`/`WarehouseId`/`Quantity`/
  `UnitPrice`/`DiscountPercentage`/`TaxProfileId`/`LineTotal`/`ReceivedQuantity` — the last one reserved
  schema for a future Goods Receipt feature, never mutated by any command in this pass).
- **Two creation paths, one aggregate**: `CreatePurchaseOrderFromSupplierQuotationCommandHandler` (requires
  the source `SupplierQuotation` to be `Accepted`; every line's `SourceSupplierQuotationLineId` must belong
  to it; Supplier/Currency/ExchangeRate/pricing copied and frozen from the quotation, never re-entered) and
  `CreateManualPurchaseOrderCommandHandler` (no source document — Supplier/Currency and each line's
  Product/Warehouse/Tax Profile validated directly, mirroring Purchase Request's/RFQ's own direct-entry
  pattern). Both call the same `PurchaseOrder.Create` factory.
- **Partial Order / Outstanding Quantity**: a Supplier Quotation line's outstanding quantity (quoted Quantity
  minus the sum of `Quantity` across every non-Cancelled Purchase Order line referencing it) is computed at
  read/validation time via a new `IPurchaseOrderSearchReadStore.GetOrderedQuantityAsync` — never stored on or
  synced back to `SupplierQuotation` itself (one-aggregate-one-transaction,
  `module-boundary-standard.md`). More than one Purchase Order may reference the same Supplier Quotation over
  time as long as outstanding quantity remains; ordering more than the remaining outstanding amount is
  rejected (`PURCHASE_ORDER_QUANTITY_EXCEEDS_OUTSTANDING`). Cancelling a Purchase Order excludes its lines
  from the sum immediately, releasing the claimed quantity back to the quotation's own outstanding pool. A
  new nested read endpoint (`GET /api/v1/purchase/supplier-quotations/{id}/outstanding-lines`) exposes this
  same computation to the Buyer ahead of creating a Purchase Order.
- **Status lifecycle and Approval**: Submit starts a real Workflow approval instance
  (`"PurchaseOrderApproval"`); `PurchaseOrderWorkflowOutcomeHandler` is the only place `Approve()`/`Reject()`
  are called — no direct Approve/Reject API endpoint, mirroring every prior Purchase document's own
  precedent. Cancel is available from Draft, Submitted, **or Approved** (a deliberate divergence from
  Supplier Quotation's Draft/Submitted-only Cancel — a Buyer may still need to call off an order after
  Approval, as long as nothing has been received against it yet).
- **Revision**: `RevisePurchaseOrderCommandHandler` mirrors `ReviseSupplierQuotationCommandHandler` exactly
  — supersede-and-replay through the ordinary `Create` factory (reusing the existing shared
  `RevisionCodeGenerator`, no third copy), a required fresh `NewExpectedDeliveryDate`. Available from
  Submitted/Approved/Rejected only (not Draft, not Cancelled). Because a Cancelled Purchase Order's lines are
  excluded from `GetOrderedQuantityAsync`'s own sum, a Revision does not double-count outstanding quantity
  against the source quotation — the new version's identical lines re-claim exactly what the superseded
  version had claimed, with no special-case code needed.
- **Cross-module validation**: reuses every existing Purchase-owned port unchanged — `ISupplierValidationService`
  (RFQ), `ICurrencyValidationService`/`ITaxProfileService` (Supplier Quotation), `IProductValidationService`/
  `IWarehouseValidationService` (Purchase Request) — no new HTTP client port was needed for this feature.
- **Notification integration**: `PurchaseOrderApprovedNotificationHandler`/`RejectedNotificationHandler`
  notify the Buyer by `BuyerName` captured on the aggregate at Create, mirroring
  `PurchaseRequestApprovedNotificationHandler`'s exact shape (simpler than Supplier Quotation's own, which
  needed a second HTTP round-trip to resolve the Supplier's name).
- `PurchaseOrdersController` (`/api/v1/purchase/purchase-orders` — search, get, create (from quotation),
  create/manual, submit, cancel, revise, plus the nested outstanding-lines route), gated by
  `Purchase.PurchaseOrder.Create/Read/Submit/Cancel/Revise` permission policies, verified by
  `PurchaseOrderPermissionTests`' reflection-based check.
- Full `IAuditableCommand` integration on both Create commands, Submit, Cancel, Revise.
- `PurchaseOrderConfiguration` (with an explicit `IX_PurchaseOrderLine_SourceSupplierQuotationLineId` index
  backing the outstanding-quantity query's own `GROUP BY`), `PurchaseOrderRepository`,
  `PurchaseOrderSearchReadStore`, `PurchaseOrderNumberSequence`/`PurchaseOrderNumberGenerator`,
  `AddPurchaseOrder` migration.
- **Attachment Foundation integration**: `EntityType = "Purchase.PurchaseOrder"` — already reserved and
  proven in Attachment's own test suite ahead of this feature (Phase 3.5); no follow-up `[Theory]` case
  needed, unlike Supplier Quotation's own EntityType.
- Frontend: `frontend/src/modules/purchase/purchase-orders/` — `api.ts`, `types.ts`,
  `PurchaseOrderListView.vue`/`CreateFromQuotationView.vue`/`CreateManualView.vue`/`DetailView.vue`,
  mirroring Supplier Quotation's own frontend shape, embedding `AttachmentPanel.vue` and reusing the shared
  `workflowApi` client for Approve/Reject. Routed under `/purchase/purchase-orders/*`; nav link added to
  `DefaultLayout.vue`.
- `docs/specifications/usecases/purchase/PurchaseOrder.md` — full Business Analysis + Architecture Notes.
- `src/Modules/Purchase/README.md` updated with a full Purchase Order section.
- 40 new tests (20 unit — `PurchaseOrder` guard clauses/full lifecycle including the Draft/Submitted/Approved
  Cancel divergence from Supplier Quotation; 20 integration — SQLite-backed repository round-trip, a
  RowVersion concurrency test, the permission-policy reflection tests, a true end-to-end pipeline test
  (Create-from-quotation → Submit → Workflow announces Approved → Buyer notified), Manual Create, Partial
  Order (two Purchase Orders against one Supplier Quotation line succeed, a third exceeding the remainder is
  rejected), Cancel releasing outstanding quantity, Revise superseding without double-counting outstanding
  quantity, and two cross-company isolation regression tests) — solution total 960 → 1000, zero regressions.

### Security review — applied proactively from the start

Every load-by-id path (`GetPurchaseOrderByIdQuery`, `SubmitPurchaseOrderCommand`,
`CancelPurchaseOrderCommand`, `RevisePurchaseOrderCommand`, and the `SupplierQuotation` load inside
`CreatePurchaseOrderFromSupplierQuotationCommand`/`GetOutstandingSupplierQuotationLinesQuery`) verifies
Company ownership immediately after loading (`PurchaseOrderCompanyGuard.EnsureBelongsToCompany` for
`PurchaseOrder`, the existing `SupplierQuotationCompanyGuard.EnsureBelongsToCompany` reused unchanged for the
`SupplierQuotation` reads) — applying RFQ's own security-review lesson and Supplier Quotation's proactive
precedent from the start, not as a follow-up fix.

### Known gaps

- No Goods Receipt or stock posting from an Approved Purchase Order — out of scope, pending Phase 4's own
  recorded minimal Inventory Stock Ledger prerequisite.
- `ReceivedQuantity` is reserved schema, not yet mutated by any command — see "Partial Order and Outstanding
  Quantity" above.
- A concurrent partial-order race on `GetOrderedQuantityAsync` is a documented, accepted gap this pass (two
  simultaneous from-quotation Create requests against the same line could both read a stale outstanding
  snapshot before either commits) — closing it would require a Serializable-isolation locking read, not
  implemented since the BA spec's own Acceptance Criteria only describe sequential ordering.
- Incoterms/PaymentTerms are free-form, unvalidated fields — no owning master-data module exists yet, same
  category of gap as every prior Purchase document.
- No Import/Export, Dashboard, or Reports for Purchase Order — explicitly out of scope per the Phase 4
  roadmap revision, same reasoning as Purchase Request/RFQ/Supplier Quotation.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` 960 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings from Purchase's own projects; `dotnet test
  ERP.slnx` **~1000 passing, 0 failures — no regression** (42 test assemblies, all green); `npx vue-tsc -b`
  succeeds cleanly for the frontend.

**This is the last step of Purchase Order. Phase 4 — Purchase continues with Goods Receipt next (pending its
own minimal Inventory Stock Ledger prerequisite per PROGRESS.md), then Purchase Return; stopping here as
instructed.**

## Inventory Stock Ledger Foundation (2026-07-16)

A new Phase 4.5, inserted and completed standalone ahead of Purchase's own Goods Receipt feature, following
the exact "minimal Foundation ahead of its consumer" precedent Phase 3.5 (Attachment) set. Closes the
prerequisite recorded in the "Revision — 2026-07-14" PROGRESS.md note: `StockItem.Receive` remained an
explicitly-documented placeholder with no audit trail and no idempotency guarantee — this feature replaces
its role for Receipt specifically with a production-ready, auditable posting path. Full business analysis
and architecture design live in `docs/specifications/usecases/inventory/StockLedgerFoundation.md`. Goods
Receipt itself (Purchase's own document), Goods Issue as a general posting path, and Stock Adjustment remain
explicitly **not** built in this pass — the latter two are interface-only/placeholder per direct instruction.

### Added

- **`InventoryTransaction` aggregate** (Company-owned, sibling to `StockItem`/`InventoryReservation`): one
  immutable, append-only entry in the Inventory Stock Ledger. The BA requirement listed "Inventory Stock
  Ledger," "Stock Movement," and "Inventory Transaction" as three separate bullets; this feature
  consolidates them into **one** aggregate rather than inventing three near-identical records with no
  behavioral difference — each row *is* one Stock Movement, and the table collectively *is* the Stock
  Ledger. `ProductId`/`WarehouseId`/`TransactionType` (`Receipt`/`Issue`/`Adjustment`)/`Direction`
  (`In`/`Out`)/`Quantity` (always a positive magnitude, direction carries the sign)/`LotNumber`/
  `BatchNumber`/`ExpirationDate`/`TransactionDate`/`ReferenceType`/`ReferenceId`/`Remark`. Never mutated
  after Create — a correction is posted as a new, offsetting transaction, mirroring Currency's own
  append-only `CurrencyExchangeRate` precedent.
- **`IInventoryPostingService`/`InventoryPostingService`** — the one place a Receipt transaction and its
  corresponding `StockItem` balance change are created together, in one `SaveChangesAsync` (relaxing "one
  aggregate, one transaction" only within Inventory, the same precedent already accepted for Reservation's
  own `ReserveInventoryCommandHandler`). `PostReceiptAsync` is **idempotent by
  `(ReferenceType, ReferenceId, ProductId, WarehouseId)`** — posting the same reference twice returns the
  original transaction's id unchanged, never double-crediting stock, mirroring Sales Return's own
  `RETURN-{SourceEntityId}` lot-number idempotency precedent. Reuses `StockItem.Receive` (new lot) /
  `StockItem.AdjustOnHand` (existing lot) **unchanged** — no new stock-mutation domain method was added to
  `StockItem`. `PostIssueAsync`/`PostAdjustmentAsync` are **interface-only/placeholder this pass per
  explicit instruction** — both throw a documented `NotSupportedException` rather than silently succeeding;
  the existing reservation-fulfillment `StockItem.Issue` path (used by Shipment) is unaffected.
- **`PostGoodsReceiptCommand`/Handler** — validates Product/Warehouse (`Exists`/`IsActive`, reusing the
  existing `IProductValidationService`/`IWarehouseValidationService` unchanged), requires a non-empty
  `ReferenceType`/`ReferenceId` (a Receipt must always be traceable to a source document — the one thing
  the pre-existing `ReceiveStockCommand` never required, since it remains a separate, still-
  `Sales.Inventory.Override`-gated administrative escape hatch, not superseded by this feature).
- **Stock Balance Calculation**: `GetStockBalanceQuery`/`IStockBalanceReadStore.GetBalanceAsync` sums
  on-hand/reserved/available quantity across **every lot-scoped `StockItem` row** for one Product/Warehouse
  — not a single lot's own already-computed `AvailableQuantity` — a Product never received at a Warehouse
  returns a zero balance, not an error. Additive to, not a replacement for, the existing per-lot
  `GetProductStockQuery`.
- **Reservation integration required no new code** — Reserved Quantity continues to be maintained entirely
  by the existing `InventoryReservation` aggregate; the Stock Balance query simply reads
  `StockItem.ReservedQuantity` alongside On-Hand across lots.
- `InventoryTransactionsController` (`/api/v1/inventory/transactions` — search the ledger, post a Goods
  Receipt; plus the nested `GET /api/v1/inventory/stock/balance`), gated by new
  `Inventory.Transaction.Create`/`Read` permission policies — named after the **owning** module, not the
  consumer, unlike the pre-existing `Sales.Inventory.*` permissions (which were named after Sales, the sole
  consumer at the time those were built per that feature's own explicit requirement wording); this
  Foundation is built for multiple future consumers (Purchase now, potentially others later), so it follows
  the platform's default `<OwningModule>.<Aggregate>.<Action>` convention instead. Verified by
  `InventoryTransactionPermissionTests`' reflection-based check.
- Full `IAuditableCommand` integration on `PostGoodsReceiptCommand`.
- `InventoryTransactionConfiguration` (with a non-unique `(ReferenceType, ReferenceId, ProductId,
  WarehouseId)` index — idempotency is enforced in the Application layer's own existence check, not a
  database constraint, since a legitimate future Adjustment could reference the same document as an
  already-posted Receipt), `InventoryTransactionRepository`, `InventoryTransactionSearchReadStore`,
  `StockBalanceReadStore`, `AddInventoryTransaction` migration. Two small additions to the existing
  `IStockItemRepository`/`StockItemRepository` (`GetByLotAsync` for exact-lot matching regardless of
  availability, `GetAllLotsAsync` for the balance aggregation) — no existing method's behavior changed.
- `docs/specifications/usecases/inventory/StockLedgerFoundation.md` — full Business Analysis + Architecture
  Notes.
- `src/Modules/Inventory/README.md` updated with a full Inventory Transaction / Stock Ledger section.
- 17 new tests (4 unit — `InventoryTransaction` factory guard clauses; 13 integration — repository
  round-trip/`GetByReferenceAsync`, a true end-to-end posting pipeline test proving new-lot-vs-existing-lot
  behavior and reference idempotency, Stock Balance aggregation across multiple lots including a zero-lot
  case, `PostIssueAsync`/`PostAdjustmentAsync` throwing `NotSupportedException`, and the permission-policy
  reflection tests) — solution total ~1000 → ~1020, zero regressions.

### Security review

Every endpoint requires an explicit `[Authorize(Policy = "Inventory.Transaction.*")]`, verified by
`InventoryTransactionPermissionTests`. No load-by-id-by-caller-supplied-Guid path exists on this controller
(Search/GetStockBalance are always scoped by the caller's own `CompanyId`; `PostGoodsReceipt` never loads an
existing aggregate by id, it only creates new ones) — so the cross-company IDOR class of bug RFQ's own
review found does not apply here structurally, not merely by convention.

### Known gaps

- **No Goods Receipt document itself** — Purchase's own future feature; this pass only built the
  Inventory-side posting capability it will call.
- **`PostIssueAsync`/`PostAdjustmentAsync` are interface-only/placeholder** — per explicit instruction, not
  an oversight.
- **A concurrent-duplicate-lot race is an accepted, documented gap** — two simultaneous Receipt postings
  against the same new `(ProductId, WarehouseId, LotNumber)` are not database-uniqueness-enforced (mirrors
  `StockItem`'s own existing design), same category of accepted concurrency gap RFQ's own
  `RfqNumberGenerator` documents.
- **No ledger-is-source-of-truth reconciliation tooling** — `StockItem` remains the fast, directly-mutated
  balance cache; `InventoryTransaction` is the audit trail proving how a balance was reached, not (in this
  pass) something a background job replays to rebuild `StockItem` from scratch.
- **No costing/valuation** — quantity movements only, not value/cost (a future Finance concern).

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` ~1000 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings from Inventory's own projects; `dotnet test
  ERP.slnx` **~1020 passing, 0 failures — no regression** (42 test assemblies, all green).

**This is the last step of Inventory Stock Ledger Foundation. Phase 4 — Purchase can now proceed with Goods
Receipt, calling this Foundation's public REST API; stopping here as instructed.**

## Goods Receipt (2026-07-16)

Phase 4 (Purchase)'s fifth feature — the transaction that finally connects Purchase's paper commitment (the
Purchase Order) to Inventory's physical reality. Scoped to exactly the requirements given: Goods Receipt from
Purchase Order, Partial Receipt, Multiple Receipts, Remaining Quantity, Warehouse Selection, Lot/Batch/Serial
placeholder integration, Receipt Date, Receiver, Inspection Status, Attachment, Remarks — integrated with
Purchase Order, Warehouse, Inventory's Stock Ledger Foundation (Phase 4.5), Attachment Foundation,
Notification, Workflow, and Audit. Full business analysis and architecture design live in
`docs/specifications/usecases/purchase/GoodsReceipt.md`. Purchase Return remains explicitly **not** built in
this pass.

### Prerequisite verification (per this task's own explicit instruction)

Confirmed present before implementation began: Purchase Order (completed 2026-07-15), Inventory Stock Ledger
Foundation (completed 2026-07-16, Phase 4.5), `IInventoryPostingService` (Inventory's own Application-layer
port), Attachment Foundation (Phase 3.5), Workflow module — all verified by direct file/type inspection, not
assumed from documentation alone.

### Added

- **`GoodsReceipt` aggregate** (Company-owned, sibling to `PurchaseOrder`): `Code` (unique per company,
  generated in-module — `GR-` prefix, a fourth document series), `PurchaseOrderId` (always required — no
  manual/standalone Goods Receipt path this pass, unlike Purchase Order's own two creation paths),
  `ReceiverId`/`ReceiverName` (captured at Create, mirrors `PurchaseOrder.BuyerId`/`BuyerName` exactly),
  `ReceiptDate`, `InspectionStatus` (`Pending`/`Passed`/`Failed`, header-level, recordable only while
  `Draft`), `Remark`, `Status` (`Draft`/`Submitted`/`Received`/`Cancelled` — deliberately **no** separate
  Approved/Rejected pair the way `PurchaseOrderStatus` has: the Workflow module's positive outcome *is*
  physical receipt completion; a negative outcome goes straight to `Cancelled` since no Revision capability
  was requested for this feature). Owned `GoodsReceiptLine` (`SourcePurchaseOrderLineId`/`ProductId`
  (copied, never re-entered)/`WarehouseId` (independently selected per line — **Warehouse Selection**)/
  `Quantity`/`LotNumber`/`BatchNumber`/`SerialNumbers`/`Remark`).
- **Lot/Batch/Serial placeholder integration — an important distinction, not uniform "placeholder" across
  all three**: `LotNumber`/`BatchNumber` are **real pass-through integration** — forwarded unchanged to
  Inventory's own `PostReceiptAsync`, which `StockItem` already understands natively. `SerialNumbers` is
  **captured-only placeholder** — stored on the line for record-keeping but **not** forwarded to Inventory
  this pass, since Inventory's own Stock Ledger Foundation has no serial-level posting capability yet.
- **Partial Receipt, Multiple Receipts, Remaining Quantity** — mirrors Purchase Order's own outstanding-
  quantity mechanism against Supplier Quotation exactly, one document further down the chain: a new
  `IGoodsReceiptSearchReadStore.GetReceivedQuantityAsync` computes each Purchase Order line's remaining
  quantity (ordered minus the sum of non-Cancelled Goods Receipt lines referencing it) at read/validation
  time — **never written back to `PurchaseOrder`/`PurchaseOrderLine`**, which remain exactly as Purchase
  Order's own spec already documented (`ReceivedQuantity` still unused/reserved schema). More than one Goods
  Receipt may reference the same Purchase Order over time; requesting more than a line's remaining quantity
  is rejected (`GOODS_RECEIPT_QUANTITY_EXCEEDS_REMAINING`). A new nested
  `GET /api/v1/purchase/purchase-orders/{id}/remaining-lines` endpoint exposes this to the Receiver ahead of
  creating a Goods Receipt.
- **Inventory Posting integration — the key cross-module boundary this feature adds**: a new **Purchase-
  owned** `IInventoryPostingService`/`HttpInventoryPostingService` (`Application/Common/Ports`,
  `Infrastructure/ExternalServices`) — a distinct type from Inventory's own identically-named Application-
  layer interface, no shared library reference, per the established no-shared-library convention — calls
  Inventory's public `POST /api/v1/inventory/transactions/receipts` **once per `GoodsReceiptLine`, not once
  per `GoodsReceipt`**, using `ReferenceType = "Purchase.GoodsReceiptLine"` and `ReferenceId = line.Id`. This
  is a deliberate correction over a naive "reference the whole document" design: two lines can legitimately
  share the same `(ProductId, WarehouseId)` with different lots, and Inventory's own idempotency key is
  `(ReferenceType, ReferenceId, ProductId, WarehouseId)` — collapsing both lines under one shared
  `ReferenceId` would make the second look like a duplicate of the first and silently skip it.
  `GoodsReceiptWorkflowOutcomeHandler` posts every line only after a final Approved Workflow outcome, and
  only calls `MarkReceived()` once **every** line's posting call has succeeded — if one fails partway, the
  exception propagates, no status change is persisted, and the lines that already posted remain posted
  (already idempotent on Inventory's own side), so a later retry only re-attempts the failed line. **Purchase
  never touches an Inventory table or DbContext directly anywhere in this feature** — satisfying this task's
  own "Purchase must never directly modify inventory tables" / "Purchase must consume Inventory through
  application interfaces" rules structurally, not just by convention.
- **Status lifecycle and Workflow**: Submit starts a real Workflow approval instance
  (`"GoodsReceiptApproval"`); `GoodsReceiptWorkflowOutcomeHandler` is the only place `MarkReceived()`/
  `Cancel()` (via rejection) are called from a workflow outcome — no direct API endpoint for either. Cancel
  is also available directly from `Draft`/`Submitted` (never once `Received` — a future Purchase Return
  concern).
- **Cross-module validation**: reuses the existing `IWarehouseValidationService` unchanged (no new port
  needed beyond the new Inventory Posting one above); Purchase -> PurchaseOrder is a same-module/same-schema
  plain `Guid` read via the existing `IPurchaseOrderRepository` (not a boundary crossing).
- **Notification integration**: `GoodsReceiptReceivedNotificationHandler`/`CancelledNotificationHandler`
  notify the Receiver by `ReceiverName` captured on the aggregate at Create, mirroring
  `PurchaseOrderApprovedNotificationHandler`'s exact shape.
- `GoodsReceiptsController` (`/api/v1/purchase/goods-receipts` — search, get, create, record inspection,
  submit, cancel; plus the nested remaining-lines route), gated by
  `Purchase.GoodsReceipt.Create`/`Read`/`Submit`/`Cancel` permission policies (recording inspection also
  reuses `Create` — no separate permission was specified for this feature), verified by
  `GoodsReceiptPermissionTests`' reflection-based check.
- Full `IAuditableCommand` integration on Create, Record Inspection, Submit, Cancel.
- `GoodsReceiptConfiguration` (with an explicit `IX_GoodsReceiptLine_SourcePurchaseOrderLineId` index
  backing the remaining-quantity query's own `GROUP BY`), `GoodsReceiptRepository`,
  `GoodsReceiptSearchReadStore`, `GoodsReceiptNumberSequence`/`GoodsReceiptNumberGenerator`,
  `AddGoodsReceipt` migration.
- **Attachment Foundation integration**: `EntityType = "Purchase.GoodsReceipt"` — **not** pre-reserved ahead
  of this feature (unlike `Purchase.Rfq`/`Purchase.PurchaseOrder`), so 3 new `[Theory]` cases were added to
  Attachment's own test suite (`AttachmentPipelineEndToEndTests`, `AttachmentRepositoryTests`,
  `AttachmentFileTests`), the same follow-up Supplier Quotation's own EntityType already needed.
- Frontend: `frontend/src/modules/purchase/goods-receipts/` — `api.ts`, `types.ts`,
  `GoodsReceiptListView.vue`/`CreateView.vue`/`DetailView.vue`/`PartialReceiptView.vue`/`HistoryView.vue`
  (the last two backing "Partial Receipt" and "Receipt History" as their own dedicated pages per this task's
  explicit frontend list — `PartialReceiptView` pre-populates remaining quantities per line from the new
  remaining-lines endpoint; `HistoryView` is `Search` scoped to one `purchaseOrderId`, no separate backend
  endpoint needed), embedding `AttachmentPanel.vue` and reusing the shared `workflowApi` client for
  Approve/Reject. Routed under `/purchase/goods-receipts/*` and nested under
  `/purchase/purchase-orders/:purchaseOrderId/{receive,goods-receipts}`; nav link added to
  `DefaultLayout.vue`.
- `docs/specifications/usecases/purchase/GoodsReceipt.md` — full Business Analysis + Architecture Notes.
- `src/Modules/Purchase/README.md` updated with a full Goods Receipt section.
- 35 new tests (13 unit — `GoodsReceipt` guard clauses/full lifecycle; 19 integration — SQLite-backed
  repository round-trip including `SerialNumbers` persistence, a RowVersion concurrency test, the
  permission-policy reflection tests, a true end-to-end pipeline test seeding a real Approved Purchase Order
  then proving Create → Submit → Workflow announces Approved → Inventory posting called once per line with
  distinct `ReferenceId`s → Received, source-order-not-Approved rejection, Partial Receipt/Multiple Receipts
  quantity enforcement, Cancel releasing remaining quantity, a rejected Workflow outcome cancelling without
  ever calling Inventory, an Inventory-posting-failure test proving the receipt stays `Submitted` rather than
  silently `Received`, and two cross-company isolation regression tests) + 3 new Attachment `[Theory]` cases
  — solution total ~1020 → ~1055, zero regressions.

### Security review — applied proactively from the start

Every load-by-id path (`GetGoodsReceiptByIdQuery`, `SubmitGoodsReceiptCommand`,
`CancelGoodsReceiptCommand`, `RecordGoodsReceiptInspectionCommand`, and the `PurchaseOrder` load inside
`CreateGoodsReceiptCommand`/`GetRemainingPurchaseOrderLinesQuery`) verifies Company ownership immediately
after loading (`GoodsReceiptCompanyGuard.EnsureBelongsToCompany` for `GoodsReceipt`, the existing
`PurchaseOrderCompanyGuard.EnsureBelongsToCompany` reused unchanged for the `PurchaseOrder` reads) — applying
every prior Purchase document's own security-review lesson from the start, not as a follow-up fix. Confirmed
via direct grep that no file under `ERP.Modules.Purchase.*` references `ERP.Modules.Inventory` at all — the
only path to Inventory is the new HTTP port.

### Known gaps

- **No Purchase Return** — out of scope, the last remaining Phase 4 transactional-core feature.
- **`SerialNumbers` is captured-only, not forwarded to Inventory** — Inventory's own Stock Ledger Foundation
  has no serial-level posting capability yet; a future Serial Number module would need to extend both sides
  together.
- **A concurrent partial-posting race mirrors the same accepted gap Purchase Order's own outstanding-
  quantity check documents** — two simultaneous Create requests against the same Purchase Order line could
  both read a stale remaining-quantity snapshot before either commits; not closed this pass for the same
  reason (BA spec's Acceptance Criteria describe sequential receiving only).
- **No Import/Export, Dashboard, or Reports** for Goods Receipt — explicitly out of scope per the Phase 4
  roadmap revision, same reasoning as every prior Purchase document.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` ~1020 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings from Purchase's own projects; `dotnet test
  ERP.slnx` **~1055 passing, 0 failures — no regression** (42 test assemblies, all green); `npx vue-tsc -b`
  succeeds cleanly for the frontend.

**This is the last step of Goods Receipt. Phase 4 — Purchase's only remaining transactional-core feature is
Purchase Return; stopping here as instructed.**

## Purchase Return (2026-07-16)

Phase 4 (Purchase)'s sixth and closing feature — completes the transactional core: `Purchase Request → RFQ →
Supplier Quotation → Purchase Order → Goods Receipt → Purchase Return`. Scoped to exactly the requirements
given: Return from Goods Receipt, Partial Return, Multiple Returns, Return Reason, Return Quantity,
Warehouse, Supplier, Return Status, Return Approval, Return Date, Attachment, Remarks — integrated with
Goods Receipt, Purchase Order, Supplier, Product, Warehouse, Attachment Foundation, Workflow, Notification,
Audit, and Inventory's Posting Service.

### Added

- **`PurchaseReturn` aggregate** (Company-owned, sibling to `GoodsReceipt`): `GoodsReceiptId` (always
  required — no manual/standalone path, the same simplicity Goods Receipt itself established),
  `PurchaseOrderId` (copied)/`SupplierId` (resolved two hops away via the Goods Receipt's own
  `PurchaseOrderId`, never a third independent input), `ReturnReason` (required, free-form),
  `ReturnDate`/`Remark`, `Status` (`Draft`/`Submitted`/`Approved`/`Returned`/`Cancelled`). Owned
  `PurchaseReturnLine` (`SourceGoodsReceiptLineId`/`ProductId`/`WarehouseId`/`Quantity`/`LotNumber`/
  `BatchNumber` — all four copied from the source receipt line, never independently selected, since a
  return departs from wherever the goods actually were).
- **The one structural difference from every prior Purchase workflow-outcome handler**: unlike Goods
  Receipt (which fuses Workflow approval and physical completion into one `Received` state), `Approved` and
  `Returned` are deliberately kept as two independently observable states.
  `PurchaseReturnWorkflowOutcomeHandler` on a final Approved outcome calls only `Approve()` — it never
  touches Inventory. A new, distinct `CompletePurchaseReturnCommand` (`Approved`-only guard,
  `Purchase.PurchaseReturn.Complete` permission) is the explicit action that posts Inventory Issue
  transactions and only then calls `MarkReturned()`.
- **Partial Return, Multiple Returns, Remaining Quantity** — mirrors Goods Receipt's own outstanding-
  quantity mechanism against Purchase Order exactly, one document further down the chain: a new
  `IPurchaseReturnSearchReadStore.GetReturnedQuantityAsync` computes each Goods Receipt line's remaining
  returnable quantity at read/validation time — never written back to `GoodsReceipt`/`GoodsReceiptLine`. A
  new nested `GET /api/v1/purchase/goods-receipts/{id}/remaining-return-lines` endpoint exposes this ahead
  of creating a Purchase Return.
- **Inventory Issue integration — required activating Inventory's own `PostIssueAsync`**: Phase 4.5 shipped
  `IInventoryPostingService.PostIssueAsync` as an interface-only `NotSupportedException` placeholder since
  no consumer needed it yet; this feature's own explicit "Return shall create Inventory Issue transactions"
  requirement made that placeholder a direct, unavoidable prerequisite to close. Changes made in Inventory
  (deliberate, minimal, not scope creep):
  - `InventoryTransaction.CreateIssue(...)` (Domain) — mirrors `CreateReceipt` exactly (`TransactionType =
    Issue`, `Direction = Out`, same `Validate` helper reused unchanged).
  - `InventoryPostingService.PostIssueAsync` (Application) rewritten from the placeholder to a real
    implementation: idempotent by `(ReferenceType, ReferenceId, ProductId, WarehouseId)` (the same existing
    `IInventoryTransactionRepository.GetByReferenceAsync`, no change needed there), finds the exact lot via
    the existing `IStockItemRepository.GetByLotAsync`, a new explicit `INSUFFICIENT_ON_HAND_FOR_ISSUE` guard,
    then `StockItem.AdjustOnHand(-quantity, actorId)` — **the exact same existing domain method** Receipt's
    own "existing lot" path already calls, no new `StockItem` method introduced.
  - New `PostGoodsIssueCommand`/Handler (mirrors `PostGoodsReceiptCommand`) and
    `POST /api/v1/inventory/transactions/issues` endpoint (reusing the existing `Inventory.Transaction.Create`
    permission, not a new one).
  - `PostAdjustmentAsync` (Stock Adjustment) remains untouched, still placeholder.
- Purchase's own local `IInventoryPostingService` port gained a second method, `PostIssueAsync`
  (`PostPurchaseReturnLineRequest`), implemented by `HttpInventoryPostingService` calling Inventory's new
  `/issues` endpoint. `CompletePurchaseReturnCommandHandler` calls it **once per `PurchaseReturnLine`, not
  once per document** (`ReferenceType = "Purchase.PurchaseReturnLine"`, `ReferenceId = line.Id`) — the same
  per-line-not-per-document reasoning Goods Receipt's own Receipt posting already established, since two
  lines can share a `(ProductId, WarehouseId)` with different lots. A partial-completion failure leaves the
  return `Approved` (not `Returned`), safe to retry via Inventory's own per-line idempotency. **Purchase
  never touches an Inventory table or DbContext directly anywhere in this feature.**
- **Status lifecycle and Workflow**: Submit starts a real Workflow approval instance
  (`"PurchaseReturnApproval"`); a final Rejected outcome transitions straight to `Cancelled` (no separate
  Rejected status, the same reasoning every prior Purchase document applies). Cancel is available from
  `Draft`/`Submitted`/**`Approved`** (mirrors Purchase Order's own Cancel-through-Approved reasoning — never
  once `Returned`, since stock has already left at that point).
- **Cross-module validation**: no new port beyond the Inventory Issue one above — `SupplierId` is resolved
  by reading the Purchase Order the Goods Receipt already points to (same-module reads,
  `IGoodsReceiptRepository`/`IPurchaseOrderRepository`, not a boundary crossing).
- **Notification integration**: `PurchaseReturnReturnedNotificationHandler` notifies the Supplier by name
  (resolved via the existing `ISupplierValidationService`, reused unchanged), mirroring
  `SupplierQuotationAcceptedNotificationHandler`'s exact shape.
- `PurchaseReturnsController` (`/api/v1/purchase/purchase-returns` — search, get, create, submit, complete,
  cancel; plus the nested remaining-return-lines route), gated by
  `Purchase.PurchaseReturn.Create`/`Read`/`Submit`/`Complete`/`Cancel` permission policies — no explicit
  Permission section was given for this feature, so these follow the platform's established per-action-
  granularity convention exactly. Verified by `PurchaseReturnPermissionTests`' reflection-based check.
- Full `IAuditableCommand` integration on Create, Submit, Complete, Cancel.
- `PurchaseReturnConfiguration` (with an explicit `IX_PurchaseReturnLine_SourceGoodsReceiptLineId` index
  backing the remaining-quantity query's own `GROUP BY`), `PurchaseReturnRepository`,
  `PurchaseReturnSearchReadStore`, `PurchaseReturnNumberSequence`/`PurchaseReturnNumberGenerator`
  (`RET-` prefix, a fifth document series), `AddPurchaseReturn` migration.
- **Attachment Foundation integration**: `EntityType = "Purchase.PurchaseReturn"` — not pre-reserved ahead
  of this feature, so 3 new `[Theory]` cases were added to Attachment's own test suite.
- Frontend: `frontend/src/modules/purchase/purchase-returns/` — `api.ts`, `types.ts`,
  `PurchaseReturnListView.vue`/`CreateView.vue`/`DetailView.vue` (the detail view's own "Complete Return"
  button only appears once `Approved`, making the Approved-vs-Returned distinction visible in the UI too),
  embedding `AttachmentPanel.vue` and reusing the shared `workflowApi` client for Approve/Reject. Routed
  under `/purchase/purchase-returns/*`; nav link added to `DefaultLayout.vue`.
- `docs/specifications/usecases/purchase/PurchaseReturn.md` — full Business Analysis + Architecture Notes,
  including the Inventory `PostIssueAsync` activation decision.
- `src/Modules/Purchase/README.md` updated with a full Purchase Return section; `src/Modules/Inventory
  /README.md` updated with a Phase 4.5 addendum documenting the `PostIssueAsync` activation.
- 33 new Purchase tests (14 unit — `PurchaseReturn` guard clauses/full lifecycle including the
  Approved-vs-Returned separation; 19 integration — SQLite-backed repository round-trip, a RowVersion
  concurrency test, the permission-policy reflection tests, a true end-to-end pipeline test seeding a real
  Received Goods Receipt then proving Create → Submit → Workflow announces Approved (no Inventory call
  yet) → Complete → Inventory Issue posted once per line → Returned, source-receipt-not-Received rejection,
  Partial Return/Multiple Returns quantity enforcement, Cancel releasing remaining quantity, a rejected
  Workflow outcome cancelling without ever calling Inventory, a Complete-failure test proving the return
  stays `Approved` rather than silently `Returned`, and two cross-company isolation regression tests) + 3
  new Attachment `[Theory]` cases + 5 Inventory tests (2 new unit — `InventoryTransaction.CreateIssue` guard
  clauses; 3 net new integration, replacing the now-obsolete `PostIssueAsync_Should_ThrowNotSupported`
  placeholder test with real behavior coverage — decrease-on-hand, idempotency, insufficient-on-hand
  rejection, lot-not-found rejection) — solution total ~1055 → ~1096, zero regressions.

### Security review — applied proactively from the start

Every load-by-id path (`GetPurchaseReturnByIdQuery`, `SubmitPurchaseReturnCommand`,
`CompletePurchaseReturnCommand`, `CancelPurchaseReturnCommand`, and the `GoodsReceipt` load inside
`CreatePurchaseReturnCommand`/`GetRemainingGoodsReceiptLinesQuery`) verifies Company ownership immediately
after loading (`PurchaseReturnCompanyGuard.EnsureBelongsToCompany`, the existing
`GoodsReceiptCompanyGuard.EnsureBelongsToCompany` reused unchanged for the `GoodsReceipt` reads). Confirmed
via direct grep that no file under `ERP.Modules.Purchase.*` references `ERP.Modules.Inventory` at all — the
only path to Inventory is the existing HTTP port, now with a second method.

### Known gaps

- **No partial Inventory rollback if `CompletePurchaseReturnCommand` fails partway** — the same accepted
  "idempotent per-line retry" shape Goods Receipt already documents, not a distributed transaction.
- **A concurrent-partial-return race mirrors the same accepted gap** Goods Receipt's/Purchase Order's own
  remaining-quantity checks already document.
- **No Import/Export, Dashboard, or Reports** for Purchase Return — explicitly out of scope per the Phase 4
  roadmap revision, same reasoning as every prior Purchase document.
- **Stock Adjustment (`PostAdjustmentAsync`) remains untouched, still placeholder** — this feature only
  activated `PostIssueAsync`, per its own explicit scope.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` ~1055 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings; `dotnet test ERP.slnx` **~1096 passing, 0
  failures — no regression** (42 test assemblies, all green); `npx vue-tsc -b` succeeds cleanly for the
  frontend.

**This is the last step of Purchase Return. Phase 4 — Purchase's transactional core
(Purchase Request → RFQ → Supplier Quotation → Purchase Order → Goods Receipt → Purchase Return) is now
fully closed; stopping here as instructed.**

## Phase 4.1 — Purchase Security Hotfix (2026-07-16)

Closes the sole Critical finding from the Purchase Module Acceptance Review: **Purchase Request was the
only aggregate in the entire Purchase module with no Company-isolation check on its load-by-id paths** — a
cross-company IDOR allowing a user authenticated against Company B to read, submit, or cancel Company A's
Purchase Request merely by knowing its Guid. RFQ's own security review had flagged this exact gap on
Purchase Request's handlers as an inherited, out-of-scope item; it was never revisited across the five
subsequent Purchase sprints (Supplier Quotation, Purchase Order, Goods Receipt, Purchase Return all applied
the fix to themselves, none of them to Purchase Request). No new business features were implemented in this
pass, per its own explicit scope.

### Fixed

- **`PurchaseRequestCompanyGuard.EnsureBelongsToCompany`** (new, `Application/PurchaseRequests/Services/`) —
  the exact same extension-method pattern already proven five times in this module
  (`RfqCompanyGuard`/`SupplierQuotationCompanyGuard`/`PurchaseOrderCompanyGuard`/`GoodsReceiptCompanyGuard`/
  `PurchaseReturnCompanyGuard`). Throws `EntityNotFoundException` rather than a Forbidden-style error - fail
  secure by not revealing that a record exists in another Company at all.
- Applied to all three handlers named in scope:
  - `GetPurchaseRequestByIdQueryHandler` — gained an `ICurrentUserContext` dependency (it previously had
    none at all) and now resolves/guards `CompanyId` before returning the record.
  - `SubmitPurchaseRequestCommandHandler` — already had `ICurrentUserContext` (used for `UserId`); now also
    resolves/guards `CompanyId` before calling `Submit()`.
  - `CancelPurchaseRequestCommandHandler` — same as Submit, guard added before calling `Cancel()`.
- No API contract changed: the `GetPurchaseRequestByIdQuery`/`SubmitPurchaseRequestCommand`/
  `CancelPurchaseRequestCommand` records, their routes, and their response shapes are all unchanged — this
  is purely an internal authorization check added to each handler's own body, mirroring exactly how the
  same fix was applied to RFQ in its own original security review.
- No business behavior changed for the legitimate, same-Company case — verified by a new regression test
  (`GetById_And_Submit_Should_StillSucceed_When_SameCompany`).
- The Workflow outcome callback (`PurchaseRequestWorkflowOutcomeHandler`, which correlates by
  `WorkflowInstanceId`, not a caller-supplied Guid) was deliberately left unchanged — it is a system-driven
  callback, not a user-facing load-by-id path, the same distinction every sibling aggregate's own outcome
  handler already establishes.

### Added

- 4 new regression tests in `PurchaseRequestPipelineEndToEndTests.cs`: `GetById_Should_Throw_NotFound_When_
  RequestBelongsToAnotherCompany`, `Submit_Should_Throw_NotFound_When_RequestBelongsToAnotherCompany`,
  `Cancel_Should_Throw_NotFound_When_RequestBelongsToAnotherCompany` (the third one — Cancel — did not exist
  as a regression test anywhere in the codebase before this fix, since Purchase Request never had the
  guard to regress in the first place), and `GetById_And_Submit_Should_StillSucceed_When_SameCompany`
  (confirms no behavior change for legitimate callers). Solution total ~1096 → ~1100, zero regressions
  elsewhere.

### Build/test results

- Before: `dotnet build ERP.slnx` 0 errors; `dotnet test ERP.slnx` ~1096 passing, 0 failures.
- After: `dotnet build ERP.slnx` 0 errors, 0 new warnings; `dotnet test ERP.slnx` **~1100 passing, 0
  failures — no regression** (42 test assemblies, all green).

**This closes the Purchase Module Acceptance Review's sole Critical finding. No other findings from that
review (High/Medium/Low) were in scope for this hotfix, per its own explicit "fix ONLY the Critical security
fix" instruction; stopping here as instructed.**

## Phase 5 — Cycle Count (2026-07-16)

Built per `docs/specifications/usecases/inventory/CycleCount.md`, scoped explicitly to "Implement ONLY the
Cycle Count feature" within Phase 5 - Inventory.

### Added

- **`CycleCountPlan` aggregate** (`Domain/CycleCounts/`) owning a `CycleCountTask` collection - one Task per
  (Product, Lot) being counted, scoped to the Plan's single Warehouse. `CycleCountPlanStatus`
  (Draft/Submitted/Approved/Completed/Cancelled) deliberately separates Approved from Completed, mirroring
  `PurchaseReturnStatus`'s own Approved/Returned split - approving a plan is an authorization decision;
  posting the resulting Inventory Adjustments is a distinct, explicit, later action (`Complete`).
  `CycleCountTaskStatus` has only Pending/Counted - a Recount resets Counted back to Pending rather than
  inventing a third state.
- **System Quantity capture is read-only**: `CreateCycleCountPlanCommandHandler` resolves each Task's
  `SystemQuantity` server-side from the current `StockItem` balance (via the existing
  `IStockItemRepository.GetByLotAsync`) - never a caller-supplied input, so a counter cannot fabricate the
  "expected" baseline.
- **"Cycle Count shall never modify stock directly"** enforced structurally - the aggregate never touches
  `StockItem`. The only quantity-changing call in this feature is
  `IInventoryPostingService.PostAdjustmentAsync`, called by `CompleteCycleCountPlanCommandHandler` once per
  Task with non-zero Variance (Direction.In for a surplus, Direction.Out for a shortage); a Task whose count
  matched the book is skipped entirely.
- **`IInventoryPostingService.PostAdjustmentAsync` activated** (from the `NotSupportedException` placeholder
  left in place since Phase 4.5) - the third and final posting method, following the same activation
  discipline as `PostReceiptAsync` (Phase 4.5) and `PostIssueAsync` (Purchase Return):
  `InventoryTransaction.CreateAdjustment(...)` added (mirrors `CreateReceipt`/`CreateIssue`, `Direction`
  caller-supplied); `PostAdjustmentRequest` gained a `LotNumber` field; `Direction.In` reuses the existing
  new-lot-vs-existing-lot branch, `Direction.Out` reuses `PostIssueAsync`'s own sufficient-OnHand guard shape
  (`INSUFFICIENT_ON_HAND_FOR_ADJUSTMENT`). No new `StockItem` domain method was introduced. The
  general-purpose, ad-hoc "Stock Adjustment" feature named separately in `PROGRESS.md`'s Phase 5 checklist
  remains a distinct future capability that will call this same now-real method.
- **New `IWorkflowService`/`HttpWorkflowService`** for Inventory (this module's first-ever Workflow
  integration) - a separate local port copy, registered with an explicit named `HttpClient`
  (`"Inventory.IWorkflowService"`) to avoid the same registration collision Purchase's own
  `IInventoryPostingService` already documents.
- **CQRS**: `CreateCycleCountPlanCommand`, `RecordPhysicalCountCommand`, `RequestCycleCountTaskRecountCommand`,
  `SubmitCycleCountPlanCommand`, `CompleteCycleCountPlanCommand`, `CancelCycleCountPlanCommand`;
  `GetCycleCountPlanByIdQuery`, `SearchCycleCountPlansQuery`, `GetCountSheetQuery` (Count Sheet is a read
  projection of the Plan's own Tasks, not a separate persisted aggregate).
- **Company isolation applied from this feature's first line of code** - `CycleCountPlanCompanyGuard`
  (fail-secure `EntityNotFoundException`), the lesson carried forward from the Phase 4.1 Purchase Security
  Hotfix rather than deferred to a later fix.
- **API**: `POST/GET /api/v1/inventory/cycle-count-plans`, `GET /{id}/count-sheet`,
  `POST /{id}/tasks/{taskId}/count`, `POST /{id}/tasks/{taskId}/recount`, `POST /{id}/submit`,
  `POST /{id}/complete`, `POST /{id}/cancel`. Permissions: `Inventory.CycleCount.Create/Read/Submit/
  Complete/Cancel`.
- **Frontend**: `frontend/src/modules/inventory/cycle-counts/` (List/Create/Detail/Count Sheet views), wired
  into the router and nav; `AttachmentPanel` for `Inventory.CycleCountPlan`; Approve/Reject via the shared
  Workflow API.
- **Migration**: `AddCycleCountPlan` (Inventory module, `inventory` schema).

### Tests

- 15 new unit tests (`CycleCountPlanTests`) + 2 new unit tests for `InventoryTransaction.CreateAdjustment`.
- 8 new end-to-end integration tests (`CycleCountPlanPipelineEndToEndTests` - full pipeline with a real
  `StockItem.OnHandQuantity` change verified, zero-variance posting skip, incomplete-Plan Submit guard,
  Recount, rejected-Workflow-outcome Cancel, Cancel-from-Draft, 2 cross-company isolation regressions) + 3
  repository round-trip tests + reflection-based permission tests (all 5 policies) + 6 new
  `PostAdjustmentAsync` behavior tests replacing the obsolete `PostAdjustmentAsync_Should_ThrowNotSupported`
  placeholder.
- Measured: Inventory Unit 36 → 53 (+17), Inventory Integration 42 → 63 (+21). Full solution suite re-run
  afterward with 0 failures across every module (frontend `vue-tsc -b` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Cycle Count is fully completed" instruction - no
other Phase 5 feature (Stock Adjustment, Stock Transfer, Lot/Batch/Serial as first-class aggregates, ABC
Analysis, Warehouse Dashboard, Inventory Reports) was started.**

## Phase 5 — Stock Adjustment (2026-07-16)

Built per `docs/specifications/usecases/inventory/StockAdjustment.md`, scoped explicitly to "Implement ONLY
the Stock Adjustment feature" within Phase 5 - Inventory. Verified Cycle Count was already complete before
starting (per this sprint's own "Verify that Cycle Count is completed before implementation" instruction).

### Added

- **`StockAdjustment` aggregate** (`Domain/StockAdjustments/`) owning a `StockAdjustmentLine` collection - the
  general-purpose, ad-hoc counterpart to Cycle Count's own narrower "Adjustment Proposal": a standalone
  document raisable at any time, for any Product/Warehouse/Lot, with its own Reason and an optional
  Reference Document (`ReferenceDocumentType`/`ReferenceDocumentId` - untyped, unvalidated metadata, e.g. a
  Cycle Count Plan Id, never a foreign key). `StockAdjustmentStatus`
  (Draft/Submitted/Approved/Completed/Cancelled) mirrors `CycleCountPlanStatus` exactly - Approved and
  Completed deliberately separate. No per-line "counted" gate exists here (unlike Cycle Count) - every line
  is already fully specified at Create time, so Submit is available directly from Draft.
- **Positive Adjustment / Negative Adjustment**: a per-line `StockAdjustmentDirection` (never a signed
  Quantity, never a boolean flag), translated to `InventoryTransactionDirection` (In/Out) only at the
  posting boundary in `CompleteStockAdjustmentCommandHandler`.
- **Zero changes to `IInventoryPostingService`**: `PostAdjustmentAsync`, `PostAdjustmentRequest`, and
  `InventoryTransaction.CreateAdjustment` (all activated in the Cycle Count sprint) are reused completely
  unchanged - this feature is simply that method's second call site, proving it was built generally enough
  (Direction-aware, LotNumber-aware, idempotent by per-line Id) to serve an independently-designed second
  consumer without modification.
- **"No direct modification of stock balances"** enforced structurally - the aggregate never touches
  `StockItem`. `CompleteStockAdjustmentCommandHandler` calls `IInventoryPostingService.PostAdjustmentAsync`
  once per line (using each line's own Id as the posting `ReferenceId`), and only after every line succeeds
  transitions the request to Completed.
- **CQRS**: `CreateStockAdjustmentCommand`, `SubmitStockAdjustmentCommand`, `CompleteStockAdjustmentCommand`,
  `CancelStockAdjustmentCommand`; `GetStockAdjustmentByIdQuery`, `SearchStockAdjustmentsQuery`.
- **Approval Workflow**: reuses Inventory's own existing `IWorkflowService`/`HttpWorkflowService` (built for
  Cycle Count) completely unchanged - `StockAdjustmentWorkflowOutcomeHandler` mirrors
  `CycleCountWorkflowOutcomeHandler` exactly (Approved records the decision only; Rejected transitions
  straight to Cancelled).
- **Company isolation applied from this feature's first line of code** - `StockAdjustmentCompanyGuard`
  (fail-secure `EntityNotFoundException`), the same pattern every feature since the Phase 4.1 Purchase
  Security Hotfix has applied from the start.
- **API**: `POST/GET /api/v1/inventory/stock-adjustments`, `POST /{id}/submit`, `POST /{id}/complete`,
  `POST /{id}/cancel`. Permissions: `Inventory.StockAdjustment.Create/Read/Submit/Complete/Cancel`.
- **Frontend**: `frontend/src/modules/inventory/stock-adjustments/` (List/Create/Detail views), wired into
  the router and nav; `AttachmentPanel` for `Inventory.StockAdjustment`; Approve/Reject via the shared
  Workflow API.
- **Migration**: `AddStockAdjustment` (Inventory module, `inventory` schema).

### Tests

- 10 new unit tests (`StockAdjustmentTests` - Create guards, lifecycle transition guards, Cancel from every
  non-terminal state).
- 5 new end-to-end integration tests (`StockAdjustmentPipelineEndToEndTests` - full pipeline proving both a
  Positive line creating a new `StockItem` lot and a Negative line decreasing a seeded lot via the real,
  unmodified `PostAdjustmentAsync`, Cancel, rejected-Workflow-outcome Cancel, 2 cross-company isolation
  regressions) + 3 repository round-trip tests + reflection-based permission tests (all 5 policies).
- Measured: Inventory Unit 53 → 66 (+13), Inventory Integration 63 → 78 (+15). Full solution suite re-run
  afterward with 0 failures across every module (frontend `vue-tsc -b` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Stock Adjustment is fully completed" instruction - no
other Phase 5 feature (Stock Transfer, Lot/Batch/Serial as first-class aggregates, ABC Analysis, Warehouse
Dashboard, Inventory Reports) was started.**

## Phase 5 — Stock Transfer (2026-07-16)

Built per `docs/specifications/usecases/inventory/StockTransfer.md`, scoped explicitly to "Implement ONLY
the Stock Transfer feature" within Phase 5 - Inventory. Verified the Inventory Stock Ledger Foundation,
Inventory Posting Service, and Stock Adjustment were already complete before starting (per this sprint's
own explicit prerequisite check).

### Added

- **`StockTransfer` aggregate** (`Domain/StockTransfers/`) owning a `StockTransferLine` collection - a
  request to move one or more Product/Lot balances from a Source Warehouse to a Destination Warehouse.
  `Create` rejects a same-Warehouse transfer (`STOCK_TRANSFER_SAME_WAREHOUSE`). `StockTransferStatus`
  (Draft/Submitted/Approved/Completed/Cancelled) mirrors `StockAdjustmentStatus`/`CycleCountPlanStatus`
  exactly.
- **Warehouse to Warehouse transfer, Partial Transfer**: header carries one Source/Destination Warehouse
  pair; each line's Quantity is independent, so a request can move less than a lot's full balance.
- **Bin to Bin transfer (if bins are enabled)**: this platform's Inventory Stock Ledger has no bin/location
  granularity (`StockItem` is Warehouse-scoped only) - resolved by capturing an optional, purely descriptive,
  unvalidated `SourceZoneCode`/`DestinationZoneCode` per line (the same "placeholder" treatment Lot/Batch
  already get), never a foreign-key lookup against Warehouse's own `WarehouseZone`, never affecting
  `StockItem`.
- **Zero changes to `IInventoryPostingService`**: both `PostIssueAsync` (activated for Purchase Return) and
  `PostReceiptAsync` (Phase 4.5) are reused completely unchanged - `CompleteStockTransferCommandHandler`
  calls both per line (Issue at the source, Receipt at the destination), using each line's own Id as the
  posting `ReferenceId` for both calls (safe, since the idempotency key includes `WarehouseId` and the two
  calls target different Warehouses).
- **"No direct StockItem modification. No direct Inventory table access."** enforced structurally - the
  aggregate never touches `StockItem`; only `CompleteStockTransferCommandHandler` calls
  `IInventoryPostingService`, and only after every line's both calls succeed does the request transition to
  Completed.
- **CQRS**: `CreateStockTransferCommand`, `SubmitStockTransferCommand`, `CompleteStockTransferCommand`,
  `CancelStockTransferCommand`; `GetStockTransferByIdQuery`, `SearchStockTransfersQuery`.
- **Transfer Approval**: reuses Inventory's own existing `IWorkflowService`/`HttpWorkflowService` completely
  unchanged - `StockTransferWorkflowOutcomeHandler` mirrors `StockAdjustmentWorkflowOutcomeHandler` exactly.
- **Company isolation applied from this feature's first line of code** - `StockTransferCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/stock-transfers`, `POST /{id}/submit`, `POST /{id}/complete`,
  `POST /{id}/cancel`. Permissions: `Inventory.StockTransfer.Create/Read/Submit/Complete/Cancel`.
- **Frontend**: `frontend/src/modules/inventory/stock-transfers/` (List/Create/Detail views), wired into the
  router and nav; `AttachmentPanel` for `Inventory.StockTransfer`; Approve/Reject via the shared Workflow
  API.
- **Migration**: `AddStockTransfer` (Inventory module, `inventory` schema).

### Tests

- 13 new unit tests (`StockTransferTests` - Create guards including the same-Warehouse rejection, lifecycle
  transition guards, Cancel from every non-terminal state).
- 5 new end-to-end integration tests (`StockTransferPipelineEndToEndTests` - full pipeline proving both the
  source lot decreasing and the destination lot receiving via the real, unmodified posting service, Cancel,
  rejected-Workflow-outcome Cancel, 2 cross-company isolation regressions) + 3 repository round-trip tests +
  reflection-based permission tests (all 5 policies).
- Measured: Inventory Unit 66 → 79 (+13), Inventory Integration 78 → 93 (+15). Full solution suite re-run
  afterward with 0 failures across every module (frontend `vue-tsc -b` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Stock Transfer is fully completed" instruction - no
other Phase 5 feature (Lot/Batch/Serial as first-class aggregates, ABC Analysis, Warehouse Dashboard,
Inventory Reports) was started.**

## Phase 5 — Lot Management (2026-07-16)

Built per `docs/specifications/usecases/inventory/LotManagement.md`, scoped explicitly to "Implement ONLY
the Lot Management feature" within Phase 5 - Inventory. Verified the Inventory Stock Ledger Foundation,
Inventory Posting Service, Cycle Count, Stock Adjustment, and Stock Transfer were all already complete
before starting (per this sprint's own explicit prerequisite check).

### Added

- **`Lot` aggregate** (`Domain/Lots/`) - promotes "Lot" from a plain string scattered across `StockItem`/
  `InventoryTransaction`/every posting document's own lines into a first-class, Inventory-owned master-data
  aggregate. Unlike Cycle Count/Stock Adjustment/Stock Transfer, this feature has no Workflow integration and
  no posting responsibility of its own.
- **The central architecture decision - no LotId foreign key**: `StockItem`/`InventoryTransaction` are not
  given a new `LotId` column, and `IInventoryPostingService`/`PostReceiptRequest`/`PostIssueRequest`/
  `PostAdjustmentRequest` are not modified at all. Correlation between a `Lot` record and the Stock Ledger
  rows sharing its identity is by the natural key `(CompanyId, ProductId, LotNumber)` only - the deliberate
  reading of "Stock Ledger references Lot" (the `LotNumber` string already is the reference) together with
  "Lot lifecycle is independent from Inventory Transactions" (a hard FK would require the posting service to
  find-or-create a `Lot` row on every post, entangling the two).
- **Lot Number, Lot Creation, Lot Expiration Date, Manufacturing Date, Supplier Lot Number**: captured at
  Create, correctable afterward via `UpdateLotDetailsCommand`. Lot Creation never touches `StockItem`/
  `InventoryTransaction` and is independent of posting order (before or after a Goods Receipt).
- **Lot Status** (`LotStatus`: Active/Quarantined/Recalled/Expired/Closed) - purely informational/
  traceability this pass; does not gate `PostReceiptAsync`/`PostIssueAsync`/`PostAdjustmentAsync`. Five
  transitions: Quarantine, Release, Recall, Expire, Close (terminal).
- **Lot Traceability, Lot Inquiry, Lot Availability, Lot History, Lot Reservation** - all pure read
  projections: `GetLotAvailabilityQuery` reads `StockItem` across every Warehouse;
  `GetLotHistoryQuery` reads every `InventoryTransaction` row (already covering Goods Receipt/Purchase
  Return/Cycle Count/Stock Adjustment/Stock Transfer, since each already tags its own `ReferenceType` - zero
  code changes needed in any of those five features); `GetLotReservationsQuery` reads existing
  `ReservationAllocation` rows (`InventoryReservation` unchanged). `Lot` itself stores none of this data.
- **CQRS**: `CreateLotCommand`, `UpdateLotDetailsCommand`, `QuarantineLotCommand`, `ReleaseLotCommand`,
  `RecallLotCommand`, `ExpireLotCommand`, `CloseLotCommand`; `GetLotByIdQuery`, `SearchLotsQuery`,
  `GetLotAvailabilityQuery`, `GetLotHistoryQuery`, `GetLotReservationsQuery`.
- **Company isolation applied from this feature's first line of code** - `LotCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/lots`, `PUT /{id}`, `POST /{id}/quarantine|release|recall|expire|close`,
  `GET /{id}/availability|history|reservations`. Permissions: `Inventory.Lot.Create/Read/Update/ManageStatus`.
- **Frontend**: `frontend/src/modules/inventory/lots/` (List/Create/Detail views), wired into the router and
  nav.
- **Migration**: `AddLot` (Inventory module, `inventory` schema; unique index on
  `(CompanyId, ProductId, LotNumber)`).

### Fixed (caught by this sprint's own integration tests)

- `LotHistoryReadStore`'s original `OrderBy(TransactionDate).ThenBy(CreatedAt)` failed under the SQLite test
  provider (`DateTimeOffset` cannot appear in a translated `ORDER BY`) - fixed by materializing the primary
  sort server-side and applying the full sort client-side.
- `LotReservationsReadStore`'s original `SelectMany` over the owned `Allocations` collection with a
  parent-property projection required the SQL `APPLY` operator, unsupported by SQLite - fixed by
  materializing matching `InventoryReservation` aggregates server-side and flattening client-side. Both
  fixes are provider-agnostic.

### Tests

- 20 new unit tests (`LotTests` - Create guards, all 5 status-transition guard clauses in both directions,
  UpdateDetails).
- 8 new end-to-end integration tests (`LotPipelineEndToEndTests` - Availability/History/Reservations read
  real seeded `StockItem`/`InventoryTransaction`/`InventoryReservation` data correctly via the natural-key
  correlation, full status lifecycle via both the Recall→Close and Expire→Close paths, 2 cross-company
  isolation regressions) + 4 repository tests (including the `(CompanyId, ProductId, LotNumber)` uniqueness
  constraint) + reflection-based permission tests (all 4 permissions).
- Measured: Inventory Unit 79 → 95 (+16), Inventory Integration 93 → 117 (+24). Full solution suite re-run
  afterward with 0 failures across every module (frontend `vue-tsc -b` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Lot Management is fully completed" instruction - no
other Phase 5 feature (Batch, Serial Number as first-class aggregates, ABC Analysis, Warehouse Dashboard,
Inventory Reports) was started.**

## Phase 5 — Batch Management (2026-07-16)

Built per `docs/specifications/usecases/inventory/BatchManagement.md`, scoped explicitly to "Implement ONLY
the Batch Management feature" within Phase 5 - Inventory. Verified the Inventory Stock Ledger Foundation,
Inventory Posting Service, and Lot Management were all already complete before starting (per this sprint's
own explicit prerequisite check).

### Added

- **`Batch` aggregate** (`Domain/Batches/`) - gives Batch the same first-class, Inventory-owned master-data
  treatment Lot Management gave Lot, mirroring `Lot`'s own shape one-for-one (no owned child collection, no
  posting responsibility, identical five-state `BatchStatus` lifecycle: Active/Quarantined/Recalled/Expired/
  Closed), plus one addition: an optional `LotId` reference to the `Lot` this Batch belongs to ("Batch
  references Lot where applicable" - validated at Create/Update time: the Lot must exist, belong to the same
  Company, and reference the same Product; `BATCH_LOT_PRODUCT_MISMATCH` otherwise).
- **No `BatchId` foreign key on `StockItem`/`InventoryTransaction`** - "Inventory Transactions reference
  Batch by business key" is satisfied by the already-existing `BatchNumber` string field, mirroring Lot
  Management's central architecture decision exactly. `Batch.LotId`, by contrast, IS a genuine FK - a
  distinction documented explicitly ("Two different kinds of reference to Lot/Batch") since these are two
  different relationships that could otherwise be confused.
- **Batch Traceability/Inquiry/Availability/History/Reservation are pure reads** - `GetBatchAvailabilityQuery`
  reads `StockItem`, `GetBatchHistoryQuery` reads `InventoryTransaction`, `GetBatchReservationsQuery` reads
  `ReservationAllocation` - all filtered by `(ProductId, BatchNumber)`, mirroring Lot Management's own three
  read stores exactly, including their SQLite-provider-agnostic query shapes (materialize-then-sort,
  materialize-then-flatten).
- **CQRS**: `CreateBatchCommand`, `UpdateBatchDetailsCommand`, `QuarantineBatchCommand`, `ReleaseBatchCommand`,
  `RecallBatchCommand`, `ExpireBatchCommand`, `CloseBatchCommand`; `GetBatchByIdQuery`, `SearchBatchesQuery`,
  `GetBatchAvailabilityQuery`, `GetBatchHistoryQuery`, `GetBatchReservationsQuery`.
- **Company isolation applied from this feature's first line of code** - `BatchCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/batches`, `PUT /{id}`, `POST /{id}/quarantine|release|recall|expire|close`,
  `GET /{id}/availability|history|reservations`. Permissions: `Inventory.Batch.Create/Read/Update/
  ManageStatus`.
- **Frontend**: `frontend/src/modules/inventory/batches/` (List/Create/Detail views), wired into the router
  and nav; Detail links to the parent Lot when one is set.
- **Migration**: `AddBatch` (Inventory module, `inventory` schema; unique index on
  `(CompanyId, ProductId, BatchNumber)`).

### Fixed (discovered and fixed while writing this sprint's own tests)

- **`BatchNumber` never fully propagated through `IInventoryPostingService`**: unlike `LotNumber` (complete
  since Lot Management), `BatchNumber` only ever flowed through `PostReceiptRequest`/`CreateReceipt` -
  `PostIssueRequest`, `PostAdjustmentRequest`, and `InventoryTransaction.CreateAdjustment` had no
  `BatchNumber` parameter at all, so every Issue/Adjustment transaction silently recorded `BatchNumber =
  null` regardless of which batch was actually affected. Since this sprint's own explicit Architecture Rule
  is "Inventory Transactions reference Batch by business key," this gap was closed with a small, additive,
  backward-compatible fix: `PostIssueRequest`/`PostAdjustmentRequest` gained an optional `BatchNumber`
  field (trailing, defaulting to `null` - no existing call site broke); `InventoryTransaction.CreateAdjustment`
  gained a `batchNumber` parameter (`CreateIssue` already had one, it was just never supplied);
  `InventoryPostingService.PostIssueAsync`/`PostAdjustmentAsync` now thread it through. The three
  Inventory-internal `Complete*CommandHandler`s that already track `BatchNumber` on their own lines
  (`CompleteCycleCountPlanCommandHandler`, `CompleteStockAdjustmentCommandHandler`,
  `CompleteStockTransferCommandHandler`'s Issue call) now pass it. `PostGoodsIssueCommand`/`PostGoodsIssueRequest`
  (the direct API-facing posting path) also gained the same optional field for symmetry with
  `PostGoodsReceiptCommand`. Purchase Return's own cross-module `PostPurchaseReturnLineRequest` (a
  Purchase-module type) still does not carry `BatchNumber` - an accepted, documented gap for a future
  Purchase-side fix, intentionally not touched here (out of this sprint's Inventory-only scope).

### Tests

- 22 new unit tests (`BatchTests` - Create guards, all 5 status-transition guard clauses, UpdateDetails
  including re-linking/unlinking `LotId`) + 2 new unit tests for `InventoryTransaction.CreateAdjustment`'s
  new `batchNumber` parameter.
- 9 new end-to-end integration tests (`BatchPipelineEndToEndTests` - Lot linking and product-mismatch
  rejection, Availability/History/Reservations read real seeded data correctly - including proving the
  `BatchNumber` propagation fix across a Receipt and a Cycle-Count-sourced Adjustment in the same test, full
  status lifecycle via both the Recall→Close and Expire→Close paths, 2 cross-company isolation regressions)
  + 4 repository tests (including the `(CompanyId, ProductId, BatchNumber)` uniqueness constraint) +
  reflection-based permission tests (all 4 permissions).
- Measured: Inventory Unit 95 → 113 (+18), Inventory Integration 117 → 143 (+26). Full solution suite re-run
  afterward with 0 failures across every module (frontend `vue-tsc -b` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Batch Management is fully completed" instruction - no
other Phase 5 feature (Serial Number as a first-class aggregate, ABC Analysis, Warehouse Dashboard,
Inventory Reports) was started.**

## Phase 5 — Serial Number Management (2026-07-17)

Built per `docs/specifications/usecases/inventory/SerialNumberManagement.md`, scoped explicitly to
"Implement ONLY the Serial Number Management feature" within Phase 5 - Inventory. Verified the Inventory
Stock Ledger Foundation, Inventory Posting Service, Lot Management, and Batch Management were all already
complete before starting (per this sprint's own explicit prerequisite check). The third and final planned
promotion of a Stock Ledger identifier string into a first-class, Inventory-owned master-data aggregate,
after Lot and Batch.

### Added

- **`Serial` aggregate** (`Domain/Serials/`) - identifies one physical unit, mirroring `Lot`/`Batch`'s own
  shape (no owned children, no posting responsibility, identical five-state `SerialStatus` lifecycle:
  Active/Quarantined/Recalled/Expired/Closed), plus two independent optional references: `LotId` and
  `BatchId` ("Serial references Batch and/or Lot where applicable" - each validated at Create/Update
  against Company and Product, independently of each other -
  `SERIAL_LOT_PRODUCT_MISMATCH`/`SERIAL_BATCH_PRODUCT_MISMATCH` otherwise). Deliberately narrower than
  Lot/Batch - no Manufacturing/Expiration Date, no Supplier identifier, since this sprint's own Business
  Requirements name none of those for Serial.
- **The one genuinely new piece of Stock Ledger surface this sprint required**: unlike `LotNumber`/
  `BatchNumber` (already present on `StockItem`/`InventoryTransaction` since Phase 4.5 and already fully
  threaded through every posting method), no serial-level business key existed anywhere in the Stock Ledger
  before this sprint - only `ReservationAllocation.SerialNumbers` (reservation-only). `InventoryTransaction`
  gained a new, optional `SerialNumbers` (`IReadOnlyCollection<string>`, comma-joined column, reusing
  `ReservationAllocation.SerialNumbers`'s own established `ValueConverter`/`ValueComparer` pattern exactly).
  `PostReceiptRequest`/`PostIssueRequest`/`PostAdjustmentRequest`, `InventoryTransaction.CreateReceipt`/
  `CreateIssue`/`CreateAdjustment`, and `PostGoodsReceiptCommand`/`PostGoodsIssueCommand` (plus their own API
  contracts, for genuine end-to-end usability) each gained a new optional trailing `SerialNumbers` parameter
  - no existing call site across Goods Receipt, Purchase Return, Cycle Count, Stock Adjustment, or Stock
  Transfer was required to change.
- **Serial Availability is derived, not read from `StockItem`**: no per-serial `StockItem` row exists -
  `GetSerialAvailabilityQuery` nets `In` minus `Out` `Quantity` across every `InventoryTransaction` whose own
  `SerialNumbers` contains this Serial (materialized Company+Product-scoped server-side, filtered by exact
  collection membership client-side - never a SQL `LIKE`/substring match), cross-referenced against
  `ReservationAllocation.SerialNumbers` for reservation status.
- **CQRS**: `CreateSerialCommand`, `UpdateSerialDetailsCommand`, `QuarantineSerialCommand`,
  `ReleaseSerialCommand`, `RecallSerialCommand`, `ExpireSerialCommand`, `CloseSerialCommand`;
  `GetSerialByIdQuery`, `SearchSerialsQuery`, `GetSerialAvailabilityQuery`, `GetSerialHistoryQuery`,
  `GetSerialReservationsQuery`.
- **Company isolation applied from this feature's first line of code** - `SerialCompanyGuard`.
- **API**: `POST/GET /api/v1/inventory/serials`, `PUT /{id}`, `POST /{id}/quarantine|release|recall|expire|close`,
  `GET /{id}/availability|history|reservations`. Permissions: `Inventory.Serial.Create/Read/Update/
  ManageStatus`.
- **Frontend**: `frontend/src/modules/inventory/serials/` (List/Create/Detail views), wired into the router
  and nav; Detail links to both the parent Lot and parent Batch when set.
- **Migration**: `AddSerialAndInventoryTransactionSerialNumbers` (Inventory module, `inventory` schema;
  unique index on `(CompanyId, ProductId, SerialNumber)`; adds `SerialNumbers` to the existing
  `InventoryTransaction` table).

### Tests

- 21 new unit tests (`SerialTests` - Create guards, all 5 status-transition guard clauses, UpdateDetails
  including re-linking/unlinking both `LotId` and `BatchId` independently) + 4 new unit tests for
  `InventoryTransaction`'s new `SerialNumbers` parameter across `CreateReceipt`/`CreateIssue`/
  `CreateAdjustment`.
- 9 new end-to-end integration tests (`SerialPipelineEndToEndTests` - Lot/Batch linking and product-mismatch
  rejection, Availability correctly flipping from On Hand to Not On Hand across a real Receipt then Issue,
  History spanning two different `ReferenceType`s, Reservations reading a real allocation, full status
  lifecycle via both the Recall→Close and Expire→Close paths, 2 cross-company isolation regressions) + 4
  repository tests (including the `(CompanyId, ProductId, SerialNumber)` uniqueness constraint) +
  reflection-based permission tests (all 4 permissions).
- Measured: Inventory Unit 113 → 134 (+21), Inventory Integration 143 → 169 (+26). Full solution suite
  re-run afterward with 0 failures across every module (frontend `vue-tsc -b` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Serial Number Management is fully completed"
instruction - no other Phase 5 feature (ABC Analysis, Warehouse Dashboard, Inventory Reports) was
started.**

## Phase 5 — Inventory Costing (2026-07-17)

Built per `docs/specifications/usecases/inventory/InventoryCosting.md`, scoped explicitly to "Implement ONLY the Inventory Costing feature" within Phase 5 - Inventory. Verified the Inventory Stock Ledger Foundation, Inventory Posting Service, Lot Management, Batch Management, and Serial Number Management were all already complete before starting (per this sprint's own explicit prerequisite check). Structurally different from the Lot/Batch/Serial precedent: a monetary-valuation computation layer sitting on top of the Stock Ledger, not another master-data identity promoted off it.

### Added

- **`CostingPolicy` aggregate** (`Domain/Costing/`) - keyed uniquely by `(CompanyId, ProductId, WarehouseId)`, records which `CostingMethod` (`Fifo`/`Average`/`Standard`) applies plus the `LastRecalculated*` snapshot from the last Cost Recalculation. `StandardCost` is the one field a user may set directly (`UpdateStandardCostCommand`) - a Standard Cost is by definition a manually-chosen target, not a computed actual cost, which is what lets "Cost shall never be manually modified" and "Standard Cost is manually-settable" coexist.
- **`CostLayer` aggregate** - one FIFO layer (`Quantity`/`RemainingQuantity`/`UnitCost`/`ReceivedDate`), only ever created or consumed by Cost Recalculation's own full-replace replay.
- **`CostAdjustment` aggregate** - an immutable, append-only manual monetary correction; deliberately has no status lifecycle at all (no Close/Cancel), since an adjustment is a fact, not something with a quality-control state.
- **The one genuinely new piece of Stock Ledger surface this sprint required**: `InventoryTransaction` gained a new, optional `UnitCost` (`decimal(18,6)`) - the by-now-three-times-proven additive pattern (`PostReceiptRequest`/`PostAdjustmentRequest`, `InventoryTransaction.CreateReceipt`/`CreateAdjustment`, `PostGoodsReceiptCommand` and its API contract, each gained a new optional trailing `UnitCost` parameter), with one new nuance: `PostIssueRequest`/`CreateIssue` deliberately did **not** gain the parameter, since an Issue's cost is always *derived* by FIFO/Average consumption logic at Cost Recalculation time, never caller-supplied.
- **`CostRecalculationService`** (`Application/Costing/Services/`) - a pure function with no I/O of its own, replaying an already-loaded, ordered list of `InventoryTransaction` snapshots into either FIFO cost layers or a single moving-average `(Quantity, TotalValue)` pair. `RecalculateCostCommandHandler` owns all persistence: deletes every existing `CostLayer` row for the Product/Warehouse, replays via the pure function, inserts the surviving layers, and writes the snapshot onto `CostingPolicy` - a full replace, never an incremental update, proven idempotent by dedicated tests. Standard Cost is never replayed - its valuation is a live `on-hand quantity x StandardCost` multiplication computed at query time.
- **`InventoryValueHistoryProjector`** - a pure read-time replay projection over Inventory Transaction history, not a persisted ledger of its own, mirroring Lot/Batch/Serial's own History queries.
- **CQRS**: `CreateCostingPolicyCommand`, `ChangeCostingMethodCommand`, `UpdateStandardCostCommand`, `RecalculateCostCommand`, `CreateCostAdjustmentCommand`; `GetCostingPolicyByIdQuery`, `GetCostingPolicyByProductWarehouseQuery`, `GetInventoryValuationQuery`, `GetCostLayersQuery`, `GetInventoryValueHistoryQuery`, `SearchCostAdjustmentsQuery`.
- **Company isolation applied from this feature's first line of code** - `CostingPolicyCompanyGuard`, `CostAdjustmentCompanyGuard`.
- **API**: single `CostingController` - `POST/GET /api/v1/inventory/costing/policies`, `PUT /policies/{id}/method|standard-cost`, `POST /policies/{id}/recalculate`, `GET /valuation|layers|value-history|adjustments`, `POST /adjustments`. Permissions: `Inventory.Costing.Create/Read/Update/Recalculate/Adjust`.
- **Frontend**: `frontend/src/modules/inventory/costing/` (Lookup/Create/Detail views), wired into the router and nav.
- **Migration**: `AddInventoryCosting` (Inventory module, `inventory` schema; adds `UnitCost` to the existing `InventoryTransaction` table; creates `CostingPolicy`, `CostLayer`, `CostAdjustment`).

### Tests

- 35 new unit tests (`CostingPolicyTests` 11, `CostLayerTests` 6, `CostAdjustmentTests` 5, `CostRecalculationServiceTests` 9 covering FIFO multi-layer consumption/layer-dropping, moving-average cost, and idempotency when replayed twice against unchanged history, plus 4 new `InventoryTransaction.UnitCost` tests).
- 28 new integration tests: `CostingRepositoryTests` (6), `CostingPermissionTests` (reflection-based, all 11 endpoints x their expected policy), `CostRecalculationEndToEndTests` (10 - full pipeline Receipt/Issue seeding through real handlers, FIFO/Average recalculation against the real database, idempotency at the persistence level, Standard vs. Fifo valuation, Inventory Value History, Cost Adjustment create/search).
- One real bug caught and fixed during this pass: `CostLayer.Create` always initializes `RemainingQuantity = Quantity`, so `RecalculateCostCommandHandler` must explicitly `Consume` a newly-created layer down to its replay-derived remaining quantity for partially-consumed layers - missed by the pure-function unit tests (which only assert the in-memory result, not the persisted row) and only caught by the end-to-end test that reloads from the database.
- Measured: Inventory Unit 134 → 169 (+35), Inventory Integration 169 → 197 (+28). Full solution suite re-run afterward with 0 failures across every module (frontend `vue-tsc -b` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Inventory Costing is fully completed" instruction -
no other Phase 5 feature (ABC Analysis, Warehouse Dashboard, Inventory Reports) was started.**

## Phase 5.8 — Inventory Finance Readiness (2026-07-17)

Built per `docs/specifications/usecases/inventory/InventoryFinanceReadiness.md`, in direct response to the Chief Architect's Inventory Module Acceptance Review performed immediately after Phase 5 sign-off, which flagged two Critical issues: no GL/Finance integration hook existed anywhere in Inventory Costing, and no aggregate carried a currency (a direct gap against the platform's own Multi Currency requirement). Scoped explicitly to remediation only - **the Finance module itself was not built**: no Journal Entry, no GL Account, no Finance DbContext reference.

### Added

- **Finance integration hooks (events only)**: `InventoryTransactionPosted` (Stock Ledger Foundation) gained a nullable, additive `UnitCost` field. `CostingPolicyRecalculated` replaced by **`InventoryValuePosted`** (`CostingPolicyId`/`TenantId`/`CompanyId`/`ProductId`/`WarehouseId`/`Method`/`OnHandQuantity`/`AverageCost`/`TotalValue`/`CurrencyId`/`RecalculatedAt`), raised by `CostingPolicy.ApplyRecalculationSnapshot`, never for Standard Cost. `CostAdjustmentCreated` replaced by **`InventoryCostAdjusted`** (adds `CurrencyId`/`Reason`/`AdjustedAt`), raised by `CostAdjustment.Create`. All three publish through the module's own pre-existing `InventoryUnitOfWork` → MediatR `DomainEventNotification<T>` dispatch - no new publishing infrastructure was required.
- **Currency support**: `Guid? CurrencyId` added to `CostingPolicy` (immutable after Create), `CostLayer` (propagated from the owning `CostingPolicy` at recalculation time), and `CostAdjustment` (caller-supplied, validated) - additive and nullable everywhere, following this module's established "optional trailing parameter" pattern so no existing call site required a change.
- **`ICurrencyValidationService`** (`Application/Common/Ports/`) - new Inventory-local port mirroring Purchase's/Sales' own port exactly, with `HttpCurrencyValidationService` (Infrastructure) validating against the Currency module's public REST API. `CreateCostingPolicyCommand`/`CreateCostAdjustmentCommand` now validate a supplied `CurrencyId`, throwing `CURRENCY_NOT_FOUND` otherwise.
- **Currency-aware Inventory Valuation**: `InventoryValuationDto`/`CostingPolicyDto`/`CostLayerDto`/`CostAdjustmentDto` each gained `CurrencyId`.
- **Migration**: `AddInventoryFinanceReadiness` - purely additive nullable `CurrencyId` column on `CostingPolicy`/`CostLayer`/`CostAdjustment`; no existing schema altered, fully backward compatible.

### Tests

- 10 new unit tests (`CostingPolicyTests` +3, `CostAdjustmentTests` +3, `CostLayerTests` +2, `InventoryTransactionTests` +2) covering `CurrencyId` presence/absence and full event-payload correctness for the three enriched/renamed events.
- 5 new integration tests (`CostRecalculationEndToEndTests` +4 - currency-not-found rejection for both commands, `CurrencyId` propagation onto recalculated `CostLayer` rows, `CostAdjustment` currency persistence; `CostingRepositoryTests` +1 - `CurrencyId` EF round-trip for all three aggregates).
- 2 pre-existing unit test assertions updated (not broken) to expect the renamed events.
- Measured: Inventory Unit 169 → 179 (+10), Inventory Integration 197 → 202 (+5). Full solution suite re-run afterward with 0 failures across every module.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.

**Stopping here per this sprint's explicit "Stop after Inventory Finance Readiness is fully completed"
instruction - the Finance module itself was not started.**

## Phase 6 — Warehouse Management: Bin / Location Management (2026-07-19)

Built per `docs/specifications/usecases/warehouse/BinLocationManagement.md`, scoped explicitly to "Implement ONLY the Bin / Location Management feature" within Phase 6 - Warehouse Management. Verified Inventory (full Phase 5 build-out) and Phase 5.8 Inventory Finance Readiness were both already complete before starting. This is a **Foundation** sprint, following the same "minimal capability shipped standalone, ahead of its consumers" precedent Phase 3.5 (Attachment Foundation) and Phase 4.5 (Inventory Stock Ledger Foundation) already established - Inventory/Purchase do not reference Bin at all this sprint.

### Added

- **New top-level `ERP.Modules.WarehouseManagement` module** (`src/Modules/WarehouseManagement/`, sibling to Inventory/Purchase/Sales - not nested under MasterData, which already owns a separate, simpler `Warehouse.Zones`/`WarehouseZone` concept left untouched). New `warehouse_management` schema.
- **`Bin` aggregate** (Company-owned, flat - no owned child entities): `WarehouseId` (validated, immutable), `Code` (unique per Warehouse, immutable), `ZoneCode`/`AisleCode`/`RackCode`/`ShelfCode` (required, independently-indexed, immutable location path - deliberately **not** promoted to four separate aggregates, since none of them need an independent lifecycle/status/capacity of their own this sprint, only Bin does - see the module's own README "Why Zone/Aisle/Rack/Shelf are not their own aggregates"), `BinType` (Storage/Picking/Staging/Receiving/Shipping/Quarantine/Damage/Returns), `Status` (Active/Blocked/Full/Maintenance/Inactive, changed only via explicit commands - never a raw setter), `CapacityMaxQuantity`/`CapacityUnitOfMeasure` (optional, mutable, descriptive-only), `Remark`. **Bin never owns inventory quantities** - no on-hand/reserved/available-quantity field exists anywhere on it; Inventory's Stock Ledger remains the sole source of truth, and this module makes zero calls into Inventory. `IsAvailable` is a Status-derived computed property (`true` iff `Active`) - an intentionally honest interim definition, since a quantity-aware Availability cannot be built truthfully until a future Inventory sprint adds an optional `BinId` reference. `Delete` is blocked unless already `Inactive` (`BIN_MUST_BE_INACTIVE_TO_DELETE`) - a structural guard only; no cross-module "still referenced" check exists yet since nothing references Bin yet. No Workflow integration - Bin CRUD is direct, permission-gated Warehouse Supervisor action, mirroring every other master-data-shaped aggregate in this platform (Warehouse, Product, Customer, Supplier).
- **Cross-module validation**: new module-local `IWarehouseValidationService` (this module's own copy, per the established no-shared-library convention) → `GET /api/v1/master/warehouses/{id}`.
- **CQRS**: `CreateBinCommand`, `UpdateBinCommand`, `ActivateBinCommand`, `BlockBinCommand`, `SetBinUnderMaintenanceCommand`, `MarkBinFullCommand`, `DeactivateBinCommand`, `DeleteBinCommand`; `GetBinByIdQuery`, `SearchBinsQuery` (filterable by Warehouse/Zone/Aisle/Rack/Shelf/Type/Status), `GetBinAvailabilityQuery`.
- **Company isolation applied from this feature's first line of code** - `BinCompanyGuard`.
- **API**: single `BinsController` - `POST/GET /api/v1/warehouse-management/bins`, `GET /{id}`, `GET /{id}/availability`, `PUT /{id}`, `POST /{id}/activate|block|maintenance|mark-full|deactivate`, `DELETE /{id}`. Permissions: `WarehouseManagement.Bin.Create/Read/Update/ChangeStatus/Delete` (owning-module-named, mirroring the Inventory Stock Ledger Foundation's own naming precedent).
- **Attachment integration**: `EntityType = "WarehouseManagement.Bin"`, proven via 3 new `[Theory]` cases added to Attachment's own test suite (no code dependency required in this module at all - purely the existing string-discriminator convention).
- **Frontend**: `frontend/src/modules/warehouse-management/bins/` - a single `BinListView.vue` (search, Create dialog, inline Status-transition/Delete actions - no separate detail view needed given Bin's flat shape), wired into the router (`/warehouse-management/bins`) and nav.
- **Migration**: `InitialCreate` (WarehouseManagement module, new `warehouse_management` schema; creates `Bin` with `UX_Bin_Company_Warehouse_Code` unique index scoped per Warehouse, not globally).
- **`docs/standards/module-boundary-standard.md`** gained a new "Warehouse Management Module" section (Owns: Bin, Bin Location; May Read: Warehouse; Never Updates: Inventory, Purchase, Sales, Finance).

### Tests

- 17 new unit tests (`BinTests` - Create guards for every required field and capacity positivity, all five Status transitions and their effect on `IsAvailable`, Delete guard).
- 22 new integration tests (`BinRepositoryTests` - round-trip, per-Warehouse code uniqueness, soft-delete query-filter exclusion; `BinPermissionTests` - reflection-based policy assertions for all 5 permissions across all 10 endpoints; `BinCompanyGuardTests`; `BinPipelineEndToEndTests` - full Create→Update→Block→Activate→Deactivate→Delete lifecycle against a real SQLite-backed repository/unit of work, duplicate-code rejection scoped per Warehouse, Availability reflecting Status, cross-company isolation) + 3 new Attachment `[Theory]` cases.
- Measured: WarehouseManagement Unit 0 → 17, WarehouseManagement Integration 0 → 22 (new module). Full solution suite re-run afterward with 0 failures across all 44 test assemblies (frontend `vue-tsc -b` and `vite build` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx` / `dotnet build src/Host/ERP.WebHost/ERP.WebHost.csproj`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution, all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Bin / Location Management is fully completed"
instruction - no other Phase 6 feature (Picking, Packing, Loading, Put Away, Dock, Wave Picking, Cross Dock,
Warehouse Task, Barcode, RF Device) was started.**

## Phase 6 — Warehouse Management: Warehouse Task (2026-07-20)

Built per `docs/specifications/usecases/warehouse/WarehouseTask.md`, scoped explicitly to "Implement ONLY the Warehouse Task feature" within Phase 6 - Warehouse Management. Verified Bin / Location Management (this module's prior sprint) and the full Inventory module (Phase 5 + Phase 5.8) were both already complete before starting. `WarehouseTask` lives inside the existing `ERP.Modules.WarehouseManagement` module as a sibling to `Bin` - not a separate module - so it can reference `Bin`/`IBinRepository` directly, no HTTP hop.

### Added

- **`WarehouseTask` aggregate** (Company-owned, flat - no owned children, new `warehouse_management.WarehouseTask` table): `TaskType` (immutable - PutAway/Picking/Movement/Replenishment, each with its own Bin requirement: Put-away needs only a Destination Bin, Picking only a Source Bin, Movement/Replenishment need both), `WarehouseId`/`ProductId` (both validated), `Quantity`, optional `LotNumber`/`BatchNumber`/`SerialNumbers` (unvalidated descriptive strings, mirroring Stock Transfer's own identical treatment), `SourceBinId`/`DestinationBinId` (plain scalar `Guid?` references to `Bin` - same module/database, but still by-Id-only per DDD aggregate-reference convention, no EF navigation relationship), `Priority` (Low/Medium/High/Urgent, changeable any time before a terminal state via a distinct `ChangePriority` command), `Status` (Pending→Assigned→InProgress→Completed, Cancel from any non-terminal state), `AssignedToUserId`/`AssignedToUserName` (settable/resettable via `Assign`, which does not revert Status once already `InProgress`), optional `SourceReferenceType`/`SourceReferenceId` (polymorphic traceability only - e.g. `"Purchase.GoodsReceipt"` - reusing Attachment Foundation's own string-discriminator convention), `Remark`. **Never soft- or hard-deleted** - terminal states are retained as history, unlike `Bin` which supports Delete.
- **The one architecture decision worth calling out**: `CompleteWarehouseTaskCommandHandler` never calls Inventory's Posting Service, and no handler in this entire feature injects any Inventory-shaped port. A Warehouse Task moves stock between two Bins **inside one Warehouse** - Inventory's Stock Ledger (`StockItem`/`InventoryTransaction`) has no Bin-level granularity today (the same gap Bin / Location Management's own spec already documented and deferred), so a Bin-to-Bin move changes **zero** Warehouse-level On-Hand Quantity - there is nothing to post. Whatever Warehouse-level quantity change a Task's optional source document represents was already posted by that document's own Complete action, independent of any Warehouse Task referencing it. This is a structural, not merely policy-level, satisfaction of "Warehouse Task never modifies inventory directly. Inventory Posting Service remains the only posting mechanism."
- **Task History**: since MediatR domain events are otherwise ephemeral (published once, then cleared), a new `WarehouseTaskHistoryEventHandler` (Application, subscribing to all six of `WarehouseTaskCreated`/`Assigned`/`PriorityChanged`/`Started`/`Completed`/`Cancelled`) calls a new `IWarehouseTaskHistoryWriter` port, implemented by `WarehouseTaskHistoryStore` (Infrastructure) against a new `WarehouseTaskHistoryEntry` table (same schema). `GetWarehouseTaskHistoryQuery` reads them back in order via the same store's `IWarehouseTaskHistoryReadStore` half.
- **No Workflow-module approval routing** - mirrors Bin's own "no Workflow" decision from the prior sprint; Task create/assign/start/complete/cancel/priority-change are direct, permission-gated actions. The feature's own explicit Status state machine + Task History satisfies this platform's general "Workflow Integration" Definition-of-Completion line item here.
- **Cross-module validation**: new module-local `IProductValidationService` (mirrors every other module's own copy) → `GET /api/v1/master/products/{id}`. `IWarehouseValidationService` and `Bin`/`IBinRepository` are reused completely unchanged from the Bin / Location Management sprint - zero modification to either.
- **CQRS**: `CreateWarehouseTaskCommand`, `AssignWarehouseTaskCommand`, `ChangeWarehouseTaskPriorityCommand`, `StartWarehouseTaskCommand`, `CompleteWarehouseTaskCommand`, `CancelWarehouseTaskCommand`; `GetWarehouseTaskByIdQuery`, `SearchWarehouseTasksQuery` (filterable by Warehouse/Product/TaskType/Status/Priority/AssignedToUserId), `GetWarehouseTaskHistoryQuery`.
- **Company isolation applied from this feature's first line of code** - `WarehouseTaskCompanyGuard`.
- **API**: single `WarehouseTasksController` - `POST/GET /api/v1/warehouse-management/warehouse-tasks`, `GET /{id}`, `GET /{id}/history`, `POST /{id}/assign|priority|start|complete|cancel`. Permissions: `WarehouseManagement.WarehouseTask.Create/Read/Assign/ChangePriority/Start/Complete/Cancel` (owning-module-named).
- **Attachment integration**: `EntityType = "WarehouseManagement.WarehouseTask"`, proven via 1 new `[Theory]` case added to Attachment's own test suite.
- **Frontend**: `frontend/src/modules/warehouse-management/warehouse-tasks/` - `WarehouseTaskListView.vue` (search, Create dialog) and `WarehouseTaskDetailView.vue` (Assign/ChangePriority/Start/Complete/Cancel actions plus the History table), wired into the router (`/warehouse-management/warehouse-tasks`) and nav.
- **Migration**: `AddWarehouseTask` - adds `WarehouseTask` and `WarehouseTaskHistoryEntry` tables to the existing `warehouse_management` schema; no existing table altered.
- **`docs/standards/module-boundary-standard.md`**'s existing "Warehouse Management Module" section extended with "Warehouse Task" under Owns and "Product" under May Read.

### Tests

- 19 new unit tests (`WarehouseTaskTests` - per-TaskType Bin-requirement guards, same-Bin/cross-Warehouse rejection, all five Status transitions including reassignment-while-InProgress, ChangePriority, terminal-state guards).
- 19 new integration tests: `WarehouseTaskRepositoryTests` (round-trip), `WarehouseTaskPermissionTests` (reflection-based, all 7 permissions across all 9 endpoints), `WarehouseTaskCompanyGuardTests`, `WarehouseTaskHistoryTests` (direct event-handler-to-read-store proof that History records every transition in order and stays scoped to its own Task), `WarehouseTaskPipelineEndToEndTests` (full Create→Assign→Start→Complete lifecycle against a real SQLite-backed repository/unit of work, using real seeded `Bin` rows via `BinRepository` - proving the same-module Bin reference works end-to-end; cross-Warehouse Bin rejection; Cancel from Pending; cross-company isolation) + 1 new Attachment `[Theory]` case.
- One real bug caught and fixed during this pass: SQLite (the integration-test provider) cannot translate `ORDER BY` over `DateTimeOffset` - `WarehouseTaskHistoryStore.GetHistoryAsync`'s ordering was moved from the `IQueryable` (server-side) to after `ToListAsync` (in-memory), mirroring `LotHistoryReadStore`'s own existing `CreatedAt` ordering for the identical reason.
- Measured: WarehouseManagement Unit 17 → 36 (+19), WarehouseManagement Integration 22 → 41 (+19). Full solution suite re-run afterward with 0 failures across all 44 test assemblies (frontend `vue-tsc -b` and `vite build` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx` / `dotnet build src/Host/ERP.WebHost/ERP.WebHost.csproj`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1494 tests), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Warehouse Task is fully completed" instruction - no
other Phase 6 feature (Picking, Packing, Loading, Put Away, Dock, Wave Picking, Cross Dock, Barcode, RF
Device) was started.**

## Phase 6 — Warehouse Management: Barcode Foundation (2026-07-20)

Built per `docs/specifications/usecases/core/BarcodeFoundation.md`, scoped explicitly to "Implement ONLY the Barcode Foundation" within Phase 6's sprint sequence. Verified Warehouse Task and Bin / Location Management (this session's two prior Phase 6 sprints) were both already complete before starting. Despite being scheduled inside Phase 6, this ships as a new **Platform capability** module (`src/Modules/Core/Barcode`, sibling to Attachment/Reporting/RuleEngine) per the sprint's own explicit architecture rules: "Barcode is a Platform capability. Business modules consume Barcode services. Barcode never owns business data."

### Added

- **New Core module `ERP.Modules.Barcode`** (`src/Modules/Core/Barcode/`, new `barcode` schema).
- **`BarcodeTemplate` aggregate** (Company-owned): `Name`, `Symbology` (immutable - `Ean13`/`Code128`/`QrCode`/`Gs1`), `FormatPattern` (a `{FieldName}` placeholder string, required for the three non-GS1 symbologies, ignored for GS1), `Status` (`Active`/`Inactive`, explicit-command transitions), `Remark`. Owned `Gs1ElementDefinition` collection (only meaningful when `Symbology == Gs1`) - each entry pins one Application Identifier, drawn from a deliberately small, ERP-relevant 7-entry subset of the real GS1 AI table (`01` GTIN, `10` Batch/Lot, `21` Serial Number, `17` Expiration Date, `11` Production Date, `30` Variable Count, `37` Count of Items - the real standard has 100+ entries; extending this table is a small additive change, not a redesign), to a caller-facing `FieldName` and output `Order`.
- **`BarcodeDefinition` aggregate** (Company-owned): maps a plain-string `EntityType` (e.g. `"MasterData.Product"` - the exact same discriminator convention Attachment Foundation established, no code dependency on the consuming module) to the `BarcodeTemplate` it uses by Default. Only one Default per `(CompanyId, EntityType)` - setting a new Default for an EntityType that already has one requires the caller to explicitly `ClearDefault` the old one first, never an implicit silent swap.
- **The one architecture decision worth calling out**: Generate/Parse/Validate are modeled as stateless MediatR **Queries**, never Commands - no `GeneratedBarcode`/`ScannedBarcode` record is ever persisted anywhere in this module. A generated/scanned barcode value belongs to whichever business entity it represents (a Product's label, a Lot's tag); that business module, once it integrates in a future sprint, is the correct owner of any history of it, not Barcode. `ParseBarcodeQuery`/`ValidateBarcodeQuery` don't even perform a database lookup - GS1 parsing needs only the static `Gs1ApplicationIdentifierCatalog` (a published international standard, not this platform's own data), and EAN13/Code128/QR need only their own symbology-native structural rules; only `GenerateBarcodeQuery` touches the database, to resolve which `BarcodeTemplate` to compose a value from (by explicit `TemplateId` or by an `EntityType`'s Default `BarcodeDefinition`).
- **Pure, I/O-free symbology codecs** (`Domain/Symbologies/`): `Ean13Codec` (standard Mod-10 check-digit computation from a 12-digit payload, or validation of a caller-supplied 13th digit - never silently recomputed/overwritten), `Gs1Codec` (composes/parses a real GS1 element string against the 7-entry AI catalog, correctly placing the ASCII Group Separator 0x1D after a variable-length field only when another element follows it in the same string - never after a fixed-length field, never after the last element), `Code128Codec`/`QrCodec` (pass-through value formatting/validation only - neither symbology has a platform-defined internal structure to decompose), `FormatPatternComposer` (simple `{FieldName}` substitution for the three non-GS1 symbologies).
- **CQRS**: `CreateBarcodeTemplateCommand`, `UpdateBarcodeTemplateCommand`, `ActivateBarcodeTemplateCommand`, `DeactivateBarcodeTemplateCommand`, `DeleteBarcodeTemplateCommand` (blocked by `BARCODE_TEMPLATE_IN_USE` while any Definition still references it), `CreateBarcodeDefinitionCommand`, `SetBarcodeDefinitionDefaultCommand`, `ClearBarcodeDefinitionDefaultCommand`, `DeleteBarcodeDefinitionCommand`; `GetBarcodeTemplateByIdQuery`, `SearchBarcodeTemplatesQuery`, `GetBarcodeDefinitionByIdQuery`, `SearchBarcodeDefinitionsQuery`, `GenerateBarcodeQuery`, `ParseBarcodeQuery`, `ValidateBarcodeQuery`.
- **No Workflow-module approval routing** - mirrors Bin's own "no Workflow" decision; Template/Definition management is direct, permission-gated Administrator action, and Generate/Parse/Validate are pure reads with no lifecycle at all.
- **Zero cross-module ports of any kind** - confirmed structurally: no handler in this entire module injects anything beyond its own repositories/read-stores and `ICurrentUserContext`. No dependency on Product/Warehouse/WarehouseManagement/Inventory/Purchase/Sales in either direction.
- **API**: `BarcodeTemplatesController` (`POST/GET/PUT/DELETE /api/v1/barcode/templates[/{id}]`, `.../activate|deactivate`), `BarcodeDefinitionsController` (`POST/GET/DELETE /api/v1/barcode/definitions[/{id}]`, `.../set-default|clear-default`), `BarcodeOperationsController` (`POST /api/v1/barcode/generate|parse|validate`). Permissions: `Barcode.Template.Create/Read/Update/ChangeStatus/Delete`, `Barcode.Definition.Create/Read/Update/Delete`, `Barcode.Generate`, `Barcode.Parse`, `Barcode.Validate` (owning-module-named).
- **Frontend**: `frontend/src/modules/core/barcode/` - `templates/` (list + Create dialog, including dynamic GS1 element rows), `definitions/` (list + Create dialog), `operations/` (a Generate/Parse/Validate playground - the same public API a future business-module integration would call), wired into the router (`/core/barcode/templates|definitions|operations`) and nav.
- **Migration**: `InitialCreate` (Barcode module, new `barcode` schema; creates `BarcodeTemplate`, `Gs1ElementDefinition` (owned table), `BarcodeDefinition`).
- **`docs/standards/module-boundary-standard.md`**'s Core Modules list gained "Barcode," with its own paragraph mirroring Attachment's.

### Tests

- 28 new unit tests: `BarcodeTemplateTests` (Create guards per-Symbology, GS1 unsupported-AI rejection, GS1 element ordering/catalog metadata, Update, Status transitions, Delete), `BarcodeDefinitionTests` (Create guards, SetDefault/ClearDefault toggle, Delete), `Ean13CodecTests` (two real-world EAN13 check-digit examples verified by hand, 13-digit acceptance/rejection, Validate), `Gs1CodecTests` (compose/parse round-trip for fixed and variable-length AI combinations, Group Separator placement only after a variable-length non-last field, unsupported-AI rejection on Parse).
- 42 new integration tests: `BarcodeTemplateRepositoryTests`/`BarcodeDefinitionRepositoryTests` (round-trip, soft-delete filter, Default-scoping queries, `AnyReferencingTemplateAsync`), `BarcodePermissionTests` (reflection-based, all 12 permissions across all 3 controllers), `BarcodeCompanyGuardTests`, `BarcodeGenerationPipelineEndToEndTests` (Generate by explicit TemplateId and by EntityType Default lookup for all four symbologies against real repositories, Parse/Validate round-trips, `BARCODE_DEFINITION_NOT_FOUND` when no Default exists), `BarcodeEntityTypeIntegrationTests` (a `[Theory]` over all eight integration EntityType strings - `MasterData.Product`, `MasterData.Warehouse`, `WarehouseManagement.Bin`, `Inventory.Lot`, `Inventory.Batch`, `Inventory.Serial`, `Sales.ShipmentRequest`, `Purchase.GoodsReceipt` - proving Definition-by-EntityType Generate works for each, mirroring Attachment Foundation's own "proven against all five entities... before any of those aggregates exist as real code" precedent).
- Measured: Barcode Unit 0 → 28, Barcode Integration 0 → 42 (new module). Full solution suite re-run afterward with 0 failures across all 46 test assemblies (frontend `vue-tsc -b` and `vite build` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx` / `dotnet build src/Host/ERP.WebHost/ERP.WebHost.csproj`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1564 tests), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Barcode Foundation is fully completed" instruction -
no other Phase 6 feature (Picking, Packing, Loading, Put Away, Dock, Wave Picking, Cross Dock, RF Device)
was started, and no business module (Product, Warehouse, Bin, Lot, Batch, Serial, Shipment, Goods Receipt)
was wired to actually call Barcode - that remains future integration work per this module's own "Integration
Points."**

## Phase 6 — Warehouse Management: RF Device Foundation (2026-07-20)

Built per `docs/specifications/usecases/core/RfDeviceFoundation.md`, scoped explicitly to "Implement ONLY the RF Device Foundation" within Phase 6's sprint sequence. Verified Barcode Foundation and Warehouse Task (this session's two prior sprints) were both already complete before starting. Like Barcode Foundation, this ships as a new **Platform capability** module (`src/Modules/Core/RfDevice`, sibling to Attachment/Reporting/RuleEngine/Barcode) per the sprint's own explicit architecture rules: "RF Device is a Platform capability. Business modules consume RF services. RF owns no business data. RF never updates Inventory directly. RF only dispatches commands."

### Added

- **New Core module `ERP.Modules.RfDevice`** (`src/Modules/Core/RfDevice/`, new `rf_device` schema).
- **`RfDevice` aggregate** (Company-owned): `DeviceCode` (unique per Company, immutable), `DeviceType` (immutable - `Handheld`/`VehicleMount`/`Wearable`/`Tablet`), `Status` (`Registered`/`Active`/`Inactive`/`Retired` - **no Delete**, Retired is a terminal Status, mirroring Warehouse Task's own "no Delete when not requested" decision), `SerialNumber`/`Remark` (mutable), `AssignedToUserId`/`AssignedToWarehouseId` (both nullable, independently settable/clearable, both plain **unvalidated** Guids - RF never validates them against Identity or MasterData Warehouse).
- **`RfDeviceSession` aggregate** (Company-owned): one login session of a User on a Device. **Login always ends any prior Active session for the same Device first** (Application-layer orchestration) - a Device can have at most one Active Session at a time. **Online Status is computed, not stored** (mirrors Bin's own `IsAvailable` precedent) - `GetDeviceOnlineStatusQuery` reports `IsOnline = true` iff the Device has an Active Session whose `LastHeartbeatAt` is within a 2-minute threshold of now; no background sweep marks a stale session `Ended` automatically this sprint.
- **`RfScanCommand` aggregate** (Company-owned): a single scanned value tracked `Received → Parsed/Failed → Dispatched`, owning a `ParsedFields` collection (copied from Barcode Foundation's own Parse result). **Idempotent by `(DeviceId, ClientScanId)`** - the client-generated key that makes an Offline Queue flush safe to retry: resubmitting an already-processed `ClientScanId` returns the existing `RfScanCommand` unchanged, never reprocessed.
- **The one real cross-module dependency this sprint has** (unlike Barcode Foundation's zero): a new `IBarcodeService` port (`Application/Common/Ports/`, HTTP-backed `HttpBarcodeService` in Infrastructure) calling Barcode Foundation's own public `POST /api/v1/barcode/parse` endpoint to interpret a raw scan - confirmed via direct grep to be the *only* module reference anywhere in this module's source, and confirmed HTTP-only (no project reference to Barcode's Domain/Application/Infrastructure exists in any `.csproj`).
- **"RF only dispatches commands" - the one architecture decision worth calling out**: a successful Parse transitions `RfScanCommand` straight to `Dispatched` and raises `RfScanCommandDispatched` - **a domain event only**. This sprint has no consumer for it and makes no HTTP call into any other module to execute whatever business action the scan represents (e.g. completing a Warehouse Task, posting an Inventory transaction) - "dispatch" means "make available for a future subscriber," not "execute." This is the direct, structural satisfaction of "RF never updates Inventory directly. RF only dispatches commands." A parse failure (network error reaching Barcode, or a structurally invalid scan) transitions the command to `Failed` with a reason and **never throws past the command boundary** - a mis-scan is a normal, expected outcome for a warehouse worker, not a server error.
- **Offline Queue / Sync**: `SyncScanCommandsCommand` accepts a batch of scans (each carrying its own `ClientScanId`) and processes each through the identical single-scan logic `SubmitScanCommand` uses - a **partial-failure-tolerant** batch, never all-or-nothing; one malformed scan in a batch does not roll back the others.
- **No Workflow-module approval routing** - mirrors every prior Foundation sprint's own "no Workflow" decision; Device/Session/Scan management are all direct, permission-gated actions.
- **CQRS**: `RegisterDeviceCommand`, `UpdateDeviceCommand`, `ActivateDeviceCommand`, `DeactivateDeviceCommand`, `RetireDeviceCommand`, `AssignDeviceCommand`, `UnassignDeviceCommand`, `LoginDeviceCommand`, `LogoutDeviceCommand`, `RecordHeartbeatCommand`, `SubmitScanCommandCommand`, `SyncScanCommandsCommand`; `GetDeviceByIdQuery`, `SearchDevicesQuery`, `GetDeviceOnlineStatusQuery`, `SearchDeviceSessionsQuery`, `GetScanCommandByIdQuery`, `SearchScanCommandsQuery`.
- **Company isolation applied from this feature's first line of code** - `RfDeviceCompanyGuard`, `RfDeviceSessionCompanyGuard`, `RfScanCommandCompanyGuard`.
- **API**: `RfDevicesController` (`POST/GET/PUT /api/v1/rf-devices[/{id}]`, `.../activate|deactivate|retire|assign|unassign`, `GET /{id}/online-status`), `RfDeviceSessionsController` (`POST /api/v1/rf-devices/sessions/login`, `POST /{id}/logout|heartbeat`, `GET /api/v1/rf-devices/sessions`), `RfScanCommandsController` (`POST/GET /api/v1/rf-devices/scans[/{id}]`, `POST /scans/sync`). Permissions: `RfDevice.Device.Register/Read/Update/ChangeStatus/Assign/Unassign`, `RfDevice.Session.Login/Logout/Heartbeat/Read`, `RfDevice.Scan.Submit/Read/Sync` (13 total, owning-module-named).
- **Frontend (device management only, per this sprint's explicit scope)**: `frontend/src/modules/core/rf-device/devices/` - a single `RfDeviceListView.vue` (Register dialog, inline Activate/Deactivate/Retire/Assign/Unassign actions), wired into the router (`/core/rf-device/devices`) and nav. Session/Login and Scan Command intake are the RF handheld client's own integration surface, not an admin screen this sprint.
- **Migration**: `InitialCreate` (RfDevice module, new `rf_device` schema; creates `RfDevice`, `RfDeviceSession`, `RfScanCommand`, `RfScanCommandField` (owned table)).
- **`docs/standards/module-boundary-standard.md`**'s Core Modules list gained "RF Device," documenting its one permitted dependency on Barcode Foundation (HTTP only) and its explicit zero dependency on every business module.

### Tests

- 23 new unit tests: `RfDeviceTests` (Create guards, Status transitions, Retired-is-terminal, Assign/Unassign), `RfDeviceSessionTests` (Login/End/Heartbeat guards, `IsOnline` computation at the domain level for both within/beyond threshold and Ended-session cases), `RfScanCommandTests` (Create guards, Parse/Fail/Dispatch transitions, already-processed guard).
- 38 new integration tests: `RfDeviceRepositoryTests`/`RfDeviceSessionRepositoryTests`/`RfScanCommandRepositoryTests` (round-trip, per-Company code scoping, active-session lookup, client-scan-id lookup), `RfDevicePermissionTests` (reflection-based, all 13 permissions across all 3 controllers), `RfDeviceCompanyGuardTests` (all three aggregates), `RfDeviceSessionPipelineEndToEndTests` (Login superseding a prior Active session, Heartbeat/online-status computation, Logout), `ScanCommandPipelineEndToEndTests` (Submit success/failure paths against a mocked `IBarcodeService`, idempotent resubmission by `ClientScanId`, session-not-active rejection, `Sync` batch partial-failure tolerance across a 3-item batch with one malformed scan).
- Measured: RfDevice Unit 0 → 23, RfDevice Integration 0 → 38 (new module). Full solution suite re-run afterward with 0 failures across all 48 test assemblies (frontend `vue-tsc -b` and `vite build` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx` / `dotnet build src/Host/ERP.WebHost/ERP.WebHost.csproj`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1625 tests), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after RF Device Foundation is fully completed" instruction
- no other Phase 6 feature (Wave Picking, Cross Dock) was started, and no business module was wired to
subscribe to `RfScanCommandDispatched` - that remains future integration work per this module's own
"Integration Points."**

## Phase 6 — Warehouse Management: Put-away (2026-07-20)

Built per `docs/specifications/usecases/warehouse/PutAway.md`, scoped explicitly to "Implement ONLY the Put-away feature" within Phase 6's sprint sequence. Verified Bin / Location Management, Warehouse Task, Barcode Foundation, and RF Device Foundation (all four prior Phase 6 sprints) were already complete before starting. `PutAwayTask` lives inside the existing `ERP.Modules.WarehouseManagement` module as a same-module companion to `WarehouseTask`/`Bin` - not a separate module, no HTTP hop for either reference.

### Added

- **`PutAwayTask` aggregate** (Company-owned, flat, new `warehouse_management.PutAwayTask` table, unique on `WarehouseTaskId`): `Strategy` (immutable - `FixedBin`/`NearestEmptyBin`/`ZoneBased`/`Manual`), `SuggestedBinId` (always a concrete Bin, resolved at Create time regardless of Strategy - satisfies `WarehouseTask`'s own pre-existing "PutAway requires a Destination Bin" invariant), `IsDirected` (`true` for FixedBin/NearestEmptyBin/ZoneBased - a Bin/Item mismatch on confirmation flags an Exception; `false` for Manual - a floor operator may substitute a different Bin without triggering one), `Status` (`Pending`→`Confirmed`→`Completed`, or `Pending`/`Confirmed`→`Exception`→`Pending` via `ResolveException`), `ConfirmedBinId`/`IsItemConfirmed`/`ConfirmedLotNumber`/`ConfirmedBatchNumber`/`ConfirmedSerialNumbers` (populated by the two independent confirmation methods), `ExceptionReason` (a short machine code - `PUT_AWAY_BIN_MISMATCH`/`PUT_AWAY_ITEM_MISMATCH`). **Never soft- or hard-deleted** - mirrors `WarehouseTask`'s own history-retention precedent.
- **Two independent confirmations**: `RecordBinConfirmation`/`RecordItemConfirmation` - both must succeed before the aggregate auto-transitions `Pending`→`Confirmed`; either flags `Exception` on a Directed mismatch (Manual tolerates any confirmed Bin, no mismatch check at all for Bin; Item mismatch still applies regardless of Strategy). `Complete` requires `Confirmed` and, in the same command handler, also completes the linked `WarehouseTask` (same module, no HTTP hop) - a completed Put-away always means a completed Warehouse Task.
- **`BinSuggestionPolicy`** (pure Domain service, zero I/O): resolves `SuggestedBinId` from an already-loaded `BinCandidate` list. FixedBin/Manual require a caller-supplied `ExplicitBinId` in the same Warehouse; NearestEmptyBin/ZoneBased pick the first `Active` candidate (optionally filtered to a `ZoneCode`) from candidates the Application-layer handler loaded via the existing `IBinSearchReadStore` - all I/O stays in the handler, per Clean Architecture's "Domain has zero infrastructure dependencies."
- **The one architecture decision worth calling out**: Put-away is this platform's **first real cross-module event consumer** (every prior Phase 6 sprint was a Foundation shipped standalone with zero subscribers). A new `RfScanCommandDispatched` notification, hosted in `ERP.BuildingBlocks.Application` (mirroring Workflow's own `ApprovalOutcomeAnnounced` precedent exactly), is published by RF Device Foundation's own Application-layer command handlers (`SubmitScanCommandCommand`/`SyncScanCommandsCommand`) whenever a scan reaches `Dispatched`, carrying an additive `TargetEntityType`/`TargetEntityId` pair RF Device itself never validates or interprets (`RfScanCommand` gained this optional pair via a new `AddTargetEntityId` migration, RF Device module). This module's new `PutAwayRfScanConfirmationHandler` (`INotificationHandler<RfScanCommandDispatched>`) subscribes with **zero project reference** to RF Device's Domain/Infrastructure - only the shared BuildingBlocks contract - filters on `TargetEntityType == "WarehouseManagement.PutAwayTask"`, then re-dispatches via `ISender` to the *exact same* `ConfirmPutAwayBinCommand`/`ConfirmPutAwayItemCommand` handlers a manual UI confirmation calls: a barcode scan and a manual confirmation are structurally the same action, never two divergent code paths. GS1's single `BatchOrLot` Application Identifier (10) - which doesn't distinguish Lot from Batch the way this platform's own separate `LotNumber`/`BatchNumber` fields do - is reconciled by passing the same scanned value for both parameters and relying on `ConfirmPutAwayItemCommand`'s own "blank expected value always auto-matches" rule to validate correctly against whichever field is actually populated. This is the structural satisfaction of "RF Device dispatches commands only. Put-away consumes RF events."
- **No Workflow-module approval routing** - mirrors Bin's and Warehouse Task's own "no Workflow" decision; Create/ConfirmBin/ConfirmItem/ResolveException/Complete are direct, permission-gated actions.
- **Cross-module validation**: reuses `IWarehouseValidationService`/`IProductValidationService`/`IBinSearchReadStore` completely unchanged from the Bin / Location Management and Warehouse Task sprints - zero modification to any of them, no new cross-module HTTP port.
- **CQRS**: `CreatePutAwayTaskCommand`, `ConfirmPutAwayBinCommand`, `ConfirmPutAwayItemCommand`, `ResolvePutAwayExceptionCommand`, `CompletePutAwayTaskCommand`; `GetPutAwayTaskByIdQuery`, `SearchPutAwayTasksQuery` (filterable by Status).
- **Company isolation applied from this feature's first line of code** - `PutAwayTaskCompanyGuard`.
- **API**: single `PutAwayTasksController` - `POST/GET /api/v1/warehouse-management/put-away-tasks`, `GET /{id}`, `POST /{id}/confirm-bin|confirm-item|resolve-exception|complete`. Permissions: `WarehouseManagement.PutAway.Create/Read/ConfirmBin/ConfirmItem/ResolveException/Complete` (owning-module-named).
- **Frontend**: `frontend/src/modules/warehouse-management/put-away/` - `PutAwayTaskListView.vue` (search, Create dialog) and `PutAwayTaskDetailView.vue` (Confirm Bin/Confirm Item/Resolve Exception/Complete actions, gated by Status and permission), wired into the router (`/warehouse-management/put-away-tasks`) and nav.
- **Migration**: `AddPutAwayTask` - adds the `PutAwayTask` table to the existing `warehouse_management` schema; no existing table altered. RF Device Foundation's own `AddTargetEntityId` migration shipped alongside this sprint as its prerequisite.
- **`docs/standards/module-boundary-standard.md`**'s "Warehouse Management Module" section extended with "Put-away," and a new paragraph documents the `PutAwayTask`↔`WarehouseTask` same-module reference plus the new BuildingBlocks-hosted `RfScanCommandDispatched` subscription mechanism.

### Fixed

- **Pre-existing SQLite EF Core provider bug in three read stores** (`BinSearchReadStore`, `WarehouseTaskSearchReadStore`, and the new `PutAwayTaskSearchReadStore`), surfaced because `CreatePutAwayTaskCommandHandler` is the first real caller of `IBinSearchReadStore.SearchAsync` against the SQLite-backed integration-test database. SQLite's EF Core provider cannot translate **any** `ORDER BY` expression, or member access (including `.UtcTicks`), over a `DateTimeOffset` column - an attempted `.OrderByDescending(x => x.CreatedAt.UtcTicks)` fix still threw `InvalidOperationException: ... could not be translated`. All three read stores now materialize the filtered/counted query via `ToListAsync()` first, then sort and paginate client-side - the same pattern already proven for `WarehouseTaskHistoryStore.GetHistoryAsync`. SQL Server (production) has no such limitation.
- **Two test-harness gaps in the new `PutAwayRfScanIntegrationTests`** (the first test in this sprint to build its own minimal `ServiceCollection`/`AddMediatR` container rather than reuse a shared fixture): missing `services.AddLogging()` before `AddMediatR` (`MediatR requires ILoggerFactory to be registered`), and a missing `IWarehouseTaskHistoryWriter` registration (`CreatePutAwayTaskCommand` triggers `WarehouseTaskHistoryEventHandler` via the real MediatR pipeline, which requires it).

### Tests

- 18 new unit tests: `PutAwayTaskTests` (Create/confirmation/exception/completion guards, Directed vs Manual mismatch tolerance, `ResolveException` reset), `BinSuggestionPolicyTests` (per-Strategy resolution, explicit-Bin cross-Warehouse rejection, no-candidate failure).
- 22 new integration tests: `PutAwayTaskRepositoryTests` (round-trip), `PutAwayPermissionTests` (reflection-based, all 6 permissions across all 6 endpoints), `PutAwayCompanyGuardTests`, `PutAwayPipelineEndToEndTests` (Create with NearestEmptyBin suggestion; full `Create→Assign+Start(WarehouseTask)→ConfirmBin→ConfirmItem→Confirmed→Complete` lifecycle asserting both `PutAwayTask` and its linked `WarehouseTask` reach `Completed`; Directed Bin-mismatch→Exception; Manual Bin-substitution→no Exception; Item-mismatch→Exception; `ResolveException` reset; cross-company guard), `PutAwayRfScanIntegrationTests` (publishes a real `RfScanCommandDispatched` through a real MediatR pipeline scanning this module's own Application assembly plus `AddSharedApplicationPipeline()`, against real SQLite-backed repositories/read-stores and mocked cross-module validation ports - proving the cross-module subscription actually works end-to-end for both a Value-field scan confirming a Bin and a GTIN-field scan confirming an Item, and that a mismatched `TargetEntityType` is correctly ignored).
- Measured: WarehouseManagement Unit 36 → 54 (+18), WarehouseManagement Integration 41 → 63 (+22). Full solution suite re-run afterward with 0 failures across all 48 test assemblies (frontend `vue-tsc -b` and `vite build` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx` / `dotnet build src/Host/ERP.WebHost/ERP.WebHost.csproj`: 0 errors (only pre-existing unrelated NuGet-advisory warnings).
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1666 tests), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Put-away is fully completed" instruction - no other
Phase 6 feature (Wave Picking, Cross Dock) was started.**

## Phase 6 — Warehouse Management: Picking (2026-07-23)

Built per `docs/specifications/usecases/warehouse/Picking.md`, scoped explicitly to "Implement ONLY the Picking feature" within Phase 6's sprint sequence. Verified Put-away, Warehouse Task, Barcode Foundation, and RF Device Foundation (all four prior Phase 6 sprints) were already complete before starting. `PickList`/`PickListLine` live inside the existing `ERP.Modules.WarehouseManagement` module as a same-module companion to `WarehouseTask`/`Bin`/`PutAwayTask` - not a separate module.

### Added

- **`PickList`/`PickListLine` aggregate** (Company-owned, new `warehouse_management.PickList`/`PickListLine` tables, unique on `ShipmentId`): this module's **first header/owned-lines aggregate shape** - `Bin`/`WarehouseTask`/`PutAwayTask` are all flat; `PickList` mirrors Purchase's own `GoodsReceipt`/`GoodsReceiptLine` shape instead. `PickingStrategy` (`Directed`/`Manual`, immutable), `Status` (`Pending`→`InProgress`→`Completed`, `Cancel` only while `Pending`). Each owned `PickListLine`: `ShipmentLineId`/`ProductId`/`RequestedQuantity` (derived, never hand-typed), `PickedQuantity` (accumulates across multiple Confirm calls), `SuggestedBinId` (set per `BinSuggestionPolicy` under Directed, left `null` under Manual), `IsDirected`, `WarehouseTaskId` (one linked `WarehouseTask`, `TaskType = Picking`, created at the same time as the Line), `LineStatus` (`Pending`/`InProgress`/`Picked`/`ShortPicked`/`Exception`), `ConfirmedBinId`/`ConfirmedLotNumber`/`ConfirmedBatchNumber`/`ConfirmedSerialNumbers`, `ShortPickReason`/`ExceptionReason`.
- **Partial Picking and Short Pick are one mechanism**: `ConfirmPickListLineCommand` may be called multiple times per Line, each call adding to `PickedQuantity` (rejected via `PICK_QUANTITY_EXCEEDS_REQUESTED` if it would exceed `RequestedQuantity`); a Line reaches `Picked` only once fully accumulated. `ShortPickPickListLineCommand` is the separate, explicit action that freezes a Line at whatever quantity it has already reached as a terminal `ShortPicked` outcome, with a required reason.
- **Bin confirmation** mirrors Put-away's own Directed-mismatch rule (`PICK_BIN_MISMATCH`) exactly, reusing `BinSuggestionPolicy` unchanged; **Product confirmation** is a hard rejection on mismatch (`PICK_PRODUCT_MISMATCH`), never an Exception; **Lot/Batch/Serial** are recorded as fact, not validated, since (unlike Put-away's Goods-Receipt-sourced expectations) `ShipmentLine` carries no upstream Lot/Batch/Serial commitment to compare against.
- **Exception Handling** covers both a system-detected Bin mismatch and a new staff-initiated `ReportPickExceptionCommand` (free-form reason code, e.g. `PICK_STOCK_NOT_FOUND`/`PICK_DAMAGED_GOODS`). `ResolvePickListLineExceptionCommand` clears the flag and resets confirmation state to `Pending` - **unlike Put-away**, it deliberately **retains** any `PickedQuantity` already banked from prior successful Confirm calls on that Line, since Picking's own Confirm may legitimately be called many times per Line before a mismatch occurs on one later attempt.
- **The one architecture decision worth calling out**: Picking Completion is this platform's **first outbound write from Warehouse Management into another module**. `CompletePickListCommand` requires every Line already `Picked`/`ShortPicked` (`PICK_LIST_HAS_INCOMPLETE_LINES` otherwise), completes every linked `WarehouseTask` in the same handler (same module, no HTTP hop), then - the new cross-module call - invokes a new `IShipmentPickingService.ConfirmPickingAsync` HTTP port to Sales' own **pre-existing** `PATCH /api/v1/sales/shipments/{id}/confirm-picking` endpoint (`Picking` → `Packing`; no new Sales endpoint was needed). The call happens **before** `SaveChangesAsync`: if it throws, nothing commits, so `PickList`/`WarehouseTask` remain `InProgress` on disk, safe to retry once Sales is reachable again. A companion new `IShipmentReadService` HTTP port (`GET /api/v1/sales/shipments/{id}`) derives every `PickListLine` from the referenced Shipment's own Lines at Create time and validates `Shipment.Status == Picking` - Lines are never hand-typed, and Sales' own pre-existing `GeneratePickListCommand` (`Draft` → `Picking`) remains completely untouched, still called separately and first by a Warehouse Supervisor exactly as today. This is the structural satisfaction of "Shipment status changes only after Picking completion."
- **RF Integration**: reuses RF Device Foundation's shared `RfScanCommandDispatched` notification exactly as Put-away's `PutAwayRfScanConfirmationHandler` does - `PickRfScanConfirmationHandler` filters on `TargetEntityType == "WarehouseManagement.PickListLine"`, resolves the owning `PickList` via a new `IPickListRepository.GetByLineIdAsync` (needed because `PickListLine` is an owned child, not independently addressable like `PutAwayTask`), and re-dispatches to the exact same `ConfirmPickListLineCommand` a manual UI call would use. Additionally reads an optional GS1 AI 30 "Quantity" scan field (defaulting to `1` per scan event when absent) - a capability Put-away's own Item/Bin scans never needed.
- **No Workflow-module approval routing** - mirrors every prior Phase 6 sprint's own "no Workflow" decision.
- **Company isolation applied from this feature's first line of code** - `PickListCompanyGuard.EnsureBelongsToCompany`, enforced on every load-by-id command/query handler.
- **API**: single `PickListsController` - `POST/GET /api/v1/warehouse-management/pick-lists`, `GET /{id}`, `POST /{id}/lines/{lineId}/confirm|short-pick|report-exception|resolve-exception`, `POST /{id}/complete`, `POST /{id}/cancel`. Permissions: `WarehouseManagement.Picking.Create/Read/Confirm/ShortPick/ReportException/ResolveException/Complete/Cancel` (8 total, owning-module-named).
- **Frontend**: `frontend/src/modules/warehouse-management/picking/` - `PickListListView.vue` (search, Create dialog - `ShipmentId`/`PickingStrategy`/optional `ZoneCode`) and `PickListDetailView.vue` (per-Line Confirm/Short Pick/Report Exception/Resolve Exception actions gated by `LineStatus` and permission, plus header-level Complete/Cancel), wired into the router (`/warehouse-management/pick-lists`) and nav next to Put-away's own entry.
- **Migration**: `AddPickList` - adds the `PickList`/`PickListLine` tables to the existing `warehouse_management` schema; no existing table altered.
- **`docs/standards/module-boundary-standard.md`** updated: "Warehouse Management Module" section gained "Picking" under Owns, a new "May Read: Sales (Shipment, read-only)" line, and a new "May Write (single documented transition only): Sales" line; "Sales Module" section's own "Owns" list gained the previously-missing `Shipment` entry (a pre-existing documentation gap - `Shipment` was already listed under "Public APIs" but not "Owns" - corrected alongside this sprint, not introduced by it).

### Security

- A dedicated security review (`security-reviewer` skill) of every Picking command/query handler, `PickListsController`'s permission-policy attributes, the two new outbound HTTP ports, and `PickRfScanConfirmationHandler` found **no findings**. Every load-by-id path enforces `PickListCompanyGuard.EnsureBelongsToCompany`; the RF-scan handler resolves an entity by `TargetEntityId` but its re-dispatch still flows through the same company-scoped, authenticated command handlers a manual UI call uses - a spoofed `TargetEntityId` targeting another company's `PickList` throws `EntityNotFoundException` at the handler boundary, not a silent cross-tenant read/write.

### Tests

- 24 new unit tests: `PickListTests` (Create guards, Cancel guard), `PickListLineTests` (Bin confirmation Directed/Manual mismatch, Product-mismatch rejection, quantity accumulation and over-request rejection, Short Pick guards, Exception report/resolve including `PickedQuantity` retention, terminal-state detection).
- 32 new integration tests: `PickListRepositoryTests` (round-trip persistence of the owned `PickListLine` collection), `PickingPermissionTests` (reflection-based, all 8 permissions), `PickingCompanyGuardTests` (cross-company isolation), `PickListPipelineEndToEndTests` (Directed and Manual Create; partial-then-full Confirm accumulation; Directed Bin-mismatch Exception; Product-mismatch rejection; Short Pick path; Complete blocked while a Line is non-terminal; ResolveException retaining prior `PickedQuantity`; full Create→Confirm→Picked→Complete asserting linked `WarehouseTask`s reach `Completed` and `IShipmentPickingService` invoked exactly once), `PickRfScanIntegrationTests` (a real `RfScanCommandDispatched` - GTIN-shaped including a GS1 AI 30 Quantity field, and Value-shaped - published through a real MediatR pipeline, asserting the correct `ConfirmPickListLineCommand` fields and resulting `PickListLine` state).
- Measured: WarehouseManagement Unit 76/76 passing (+24), WarehouseManagement Integration 95/95 passing (+32). Full solution suite re-run afterward with 0 failures across all 48 test assemblies (frontend `vue-tsc -b` and `vite build` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (~1722 tests), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Picking is fully completed" instruction - no other
Phase 6 feature (Wave Picking, Cross Dock) was started.**

## Phase 6 — Warehouse Management: Wave Picking (2026-07-23)

Built per `docs/specifications/usecases/warehouse/WavePicking.md`, scoped explicitly to "Implement ONLY the Wave Picking feature" within Phase 6's sprint sequence. Verified Picking, Put-away, Warehouse Task, Barcode Foundation, and RF Device Foundation (all five prior Phase 6 sprints) were already complete before starting. `Wave`/`WaveLine` live inside the existing `ERP.Modules.WarehouseManagement` module as a same-module companion to `PickList` - not a separate module.

### Added

- **`Wave`/`WaveLine` aggregate** (Company-owned, new `warehouse_management.Wave`/`WaveLine` tables): this module's **second header/owned-lines aggregate shape** after `PickList`, and a **pure grouping-and-release layer**. `WarehouseId` (derived from members at Create, immutable), `Priority` (`WavePriority`: Low/Medium/High/Urgent, changeable pre-terminal), `Status` (`WaveStatus`: `Draft`→`Released`→`Completed`, or `Draft`/`Released`→`Cancelled`), `Remark`. Each owned `WaveLine` carries only `PickListId` (immutable, same-module reference, no navigation) and a denormalized `ShipmentId` - **no Product/Quantity/Bin/Status field of its own**, the structural satisfaction of "Wave groups Pick Lists only": everything about *what* is being picked stays exactly where the Picking sprint already put it, on `PickListLine`.
- **Two Creation paths, one factory**: Manual Wave Generation (`CreateWaveCommand`, explicit `PickListId` list) and Automatic Wave Generation (`GenerateWaveCommand`, selects `Pending` Pick Lists in a given Warehouse not already an active Wave member, oldest-`CreatedAt`-first via a new `IPickListRepository.GetPendingByWarehouseIdAsync`, capped at `MaxPickLists`) call the exact same `Wave.Create` factory - mirrors Put-away's own "one factory, two ways to decide inputs" precedent. Every supplied/selected Pick List is checked once, at Create: must exist and belong to the same Company (`EntityNotFoundException` otherwise), must be `Pending` (`WAVE_PICK_LIST_NOT_PENDING`), must share the command's own `WarehouseId` (`WAVE_PICK_LIST_WAREHOUSE_MISMATCH`), must not already belong to another `Draft`/`Released` Wave (`WAVE_PICK_LIST_ALREADY_ASSIGNED`). Membership is immutable afterward - no Add/Remove-Pick-List command exists this sprint.
- **The one architecture decision worth calling out**: `ReleaseWaveCommand` has **zero side effect** on any `PickList`/`WarehouseTask` - it only transitions `Wave.Status` from `Draft` to `Released`, no Picking command is called and no `IPickListRepository` write happens. **Wave Completion has no direct command at all** - a new `WaveCompletionEventHandler` (`INotificationHandler<DomainEventNotification<PickListCompleted>>`, a plain same-module, in-process domain-event subscription - no BuildingBlocks-shared notification needed since both aggregates live in the same assembly) reacts to every completed Pick List and, once every other member of that Pick List's own `Released` Wave has also reached `Completed`, calls `Wave.Complete()` automatically. `CancelWaveCommand` mirrors this same discipline - available from `Draft` or `Released`, it never cascades to member Pick Lists; a Supervisor who also wants to stop the underlying picking work must separately cancel each Pick List through Picking's own `CancelPickListCommand`. Together these three commands are the structural proof that "Picking remains responsible for execution" - no Wave command ever writes to a `PickList`/`WarehouseTask` row, and no handler in this feature injects an `IInventoryPostingService`-shaped port ("Wave never modifies Inventory").
- **Shipment Grouping / Picking Consolidation is a computed read, never stored state**: `GetWaveConsolidatedLinesQuery` loads every member `PickList`'s own `Lines` (same-module `IPickListRepository`, no HTTP hop) and groups them by `(ProductId, SuggestedBinId)`, summing `RequestedQuantity` across every contributing `PickListLine` (and listing which Shipments/Lines contributed) - a picker sees "pick this Product from this Bin once, satisfying N Shipments" with zero new persisted consolidation entity.
- **RF integration - Release only**: `WaveRfScanConfirmationHandler` reuses the exact shared `RfScanCommandDispatched` notification Put-away/Picking already consume - filters `TargetEntityType == "WarehouseManagement.Wave"`, resolves the `Wave` by `TargetEntityId`, and re-dispatches via `ISender` to the same `ReleaseWaveCommand` a manual UI action calls (silently ignored if the type/id don't resolve, mirroring Put-away's/Picking's own identical handling). RF Device continues to only dispatch events (unchanged); this sprint adds no new direct Wave dependency on Barcode Foundation - `"WarehouseManagement.Wave"` is documented as a future Barcode `EntityType` candidate for a printed Wave label, not built this pass.
- **Wave History**: mirrors Warehouse Task's own mechanism exactly - `WaveHistoryEventHandler` subscribes to `WaveCreated`/`WavePriorityChanged`/`WaveReleased`/`WaveCompleted`/`WaveCancelled` and writes a `WaveHistoryEntry` row per event via a new `IWaveHistoryWriter`, read back via `GetWaveHistoryQuery`.
- **No Workflow-module approval routing** - mirrors every prior Phase 6 sprint's own "no Workflow" decision.
- **Company isolation applied from this feature's first line of code** - `WaveCompanyGuard.EnsureBelongsToCompany`, enforced on every load-by-id command/query handler.
- **API**: single `WavesController` - `POST/GET /api/v1/warehouse-management/waves`, `POST /generate`, `GET /{id}`, `GET /{id}/consolidated-lines`, `GET /{id}/history`, `POST /{id}/priority`, `POST /{id}/release`, `POST /{id}/cancel`. Permissions: `WarehouseManagement.Wave.Create/Generate/Read/ChangePriority/Release/Cancel` (6 total, owning-module-named).
- **Frontend**: `frontend/src/modules/warehouse-management/waves/` - `WaveListView.vue` (search, Manual Create dialog, Generate dialog) and `WaveDetailView.vue` (member Pick Lists linking into Picking's own detail view at `/warehouse-management/pick-lists/{id}`, a Consolidated Pick View table, a History table, and Change Priority/Release/Cancel actions gated by `Status` and permission), wired into the router (`/warehouse-management/waves`) and nav next to Picking's own entry.
- **Migration**: `AddWave` - adds the `Wave`, `WaveLine`, and `WaveHistoryEntry` tables to the existing `warehouse_management` schema; no existing table altered. `Picking`'s `IPickListRepository`/`PickListRepository` gained one additive read method (`GetPendingByWarehouseIdAsync`) for Automatic Wave Generation's own eligibility selection - no existing Picking behavior changed.
- **`docs/standards/module-boundary-standard.md`**'s "Warehouse Management Module" section gained "Wave (groups Pick Lists only, never modifies Inventory, no new external dependency)" under Owns - no change to its May Read/Write/Never Updates lists, since Wave introduces no new external dependency beyond what Picking/Put-away already established.

### Security

- A dedicated security review of every Wave command/query handler, `WavesController`'s permission-policy attributes, and `WaveRfScanConfirmationHandler` found **no findings**. Every load-by-id path enforces `WaveCompanyGuard.EnsureBelongsToCompany`; `CreateWaveCommandHandler`'s own Pick List eligibility loop independently re-checks `pickList.CompanyId` before accepting a supplied `PickListId`; the RF-scan handler's re-dispatch still flows through the same company-scoped, authenticated `ReleaseWaveCommand` handler a manual UI call uses.

### Tests

- 12 new unit tests: `WaveTests` (Create guards, ChangePriority guard, Release guard, Cancel guard, Complete guard).
- 28 new integration tests: `WaveRepositoryTests` (round-trip persistence of the owned `WaveLine` collection), `WavePermissionTests` (reflection-based, all 6 permissions), `WaveCompanyGuardTests` (cross-company isolation), `WavePipelineEndToEndTests` (manual Create; Automatic Generation respecting `MaxPickLists`/FIFO ordering/eligibility filtering; duplicate-membership and Warehouse-mismatch rejection; Release with zero side effect on member Pick Lists/Warehouse Tasks; automatic Completion once every member Pick List completes via Picking's own real handlers; Cancel leaving members untouched; Consolidated Pick View grouping across two Shipments), `WaveRfScanIntegrationTests` (a real `RfScanCommandDispatched` published through a real MediatR pipeline, asserting the Wave reaches `Released`).
- Measured: WarehouseManagement Unit 100 → 112 (+12), WarehouseManagement Integration 123 → 151 (+28). Full solution suite re-run afterward with 0 failures across all 48 test assemblies (frontend `vue-tsc -b` and `vite build` also 0 errors).

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (~1762 tests), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Wave Picking is fully completed" instruction - no
other Phase 6 feature (Cross Dock) was started.**

### Amendment — Batch Picking, Zone Picking, Route Optimization (2026-07-23)

A same-sprint follow-up instruction added three more named capabilities to Wave Picking's own Business Requirements. Updated `docs/specifications/usecases/warehouse/WavePicking.md` with an "Amendment" section (Business Rules 12-14) documenting how all three are satisfied without any new domain state.

#### Added

- **Batch Picking required zero new code** - `GetWaveConsolidatedLinesQuery` (already shipped in this same sprint) already *is* the platform's Batch Picking capability: picking one Product's total quantity across every contributing Shipment/Pick List Line in a single trip. This is a documentation clarification only.
- **`WaveConsolidationBuilder`** (new `Application/Waves/Services/` helper) - the consolidation loop `GetWaveConsolidatedLinesQuery` already had, extracted so Zone Picking and Route Optimization can reuse it unchanged rather than duplicating it a second and third time.
- **Zone Picking** (`GetWaveZonePickViewQuery`) - groups the same consolidated `(ProductId, SuggestedBinId)` rows by the resolved Bin's own `ZoneCode` (existing `IBinRepository`, reused unchanged), letting a Wave's picking work be split across multiple Warehouse Staff working different Zones in parallel. A row with no resolved `SuggestedBinId` (Manual strategy never resolves one) falls into an explicit `"Unassigned"` group rather than being dropped.
- **Route Optimization** (`GetWaveRouteQuery`) - orders the same consolidated rows by each resolved Bin's own `(ZoneCode, AisleCode, RackCode, ShelfCode)` path, ascending ordinal (these are already trimmed/upper-cased by `Bin.Create`). This is a **documented proxy for real travel-distance optimization** - this platform has no physical coordinate/layout model, the same honest limitation Put-away's own `NearestEmptyBin` strategy already carries; a future sprint with real Bin coordinates could replace the ordering function without changing the query's shape. Rows with no resolved Bin sort last, in original order.
- **No new domain state, aggregate, write command, or permission** - both queries are read-only projections gated by the existing `WarehouseManagement.Wave.Read` policy, reachable only from an already-loaded, company-scoped `Wave` (`WaveCompanyGuard.EnsureBelongsToCompany` enforced identically to every other Wave handler).
- **API**: `GET /api/v1/warehouse-management/waves/{id}/zone-pick-view`, `GET /api/v1/warehouse-management/waves/{id}/route`.
- **Frontend**: `WaveDetailView.vue` gained a "Zone Picking" section (per-zone subheadings with tables) and a "Route" section (numbered pick sequence including each row's Bin Code), alongside the existing Consolidated Pick View.

#### Tests

- 4 new unit tests: `WaveZonePickingAndRouteTests` (Zone grouping across two Zones, Manual-strategy rows under `"Unassigned"`, Route ordering across Zone/Aisle/Rack/Shelf, unresolved-Bin rows sorting last) - built against mocked repositories rather than the real end-to-end pipeline, since `BinSuggestionPolicy`'s own Bin selection isn't deterministic enough to assert an exact ordering.
- Measured: WarehouseManagement Unit 112 → 116 (+4); Integration unchanged at 151. Full solution suite re-run afterward with 0 failures across all 48 test assemblies (`dotnet build ERP.slnx` 0 errors; `npm run type-check`/`npm run build` both 0 errors).

#### Security

- A review of both new query handlers found **no findings** - both enforce `wave.EnsureBelongsToCompany(companyId)` before any data access, identical to every other Wave handler reviewed in this sprint's own main entry above.

**Stopping here - Batch Picking, Zone Picking, and Route Optimization close out this amendment; no other
Phase 6 feature (Cross Dock) was started.**

## Phase 6 — Warehouse Management: Cross Dock (2026-07-24)

Built per `docs/specifications/usecases/warehouse/CrossDock.md`, the sixth and final Phase 6 sprint. Preceded by a read-only architecture review of the full Warehouse Management module (DDD/CQRS/Workflow/Task/Put-away/Picking/Wave/Barcode/RF Device/Inventory boundary/events/permissions/API/performance/security/commercial readiness) delivered as a standalone report, no code changes. Verified Warehouse Task, Put-away, Picking, Barcode Foundation, and RF Device Foundation (all five prior Phase 6 sprints) were already complete before starting. `CrossDockTask` lives inside the existing `ERP.Modules.WarehouseManagement` module as a same-module companion to `WarehouseTask`/`Bin` - not a separate module. **With this sprint, Phase 6 - Warehouse Management is fully closed.**

### Added

- **`CrossDockTask` aggregate** (Company-owned, flat - no owned children, thin companion to a `WarehouseTask`, the exact same split Put-away established): `WarehouseTaskId` (immutable, unique), `SourceBinId`/`DestinationBinId` (both immutable), `Status` (`Identified`→`Confirmed`→`Completed`, or `Identified`/`Confirmed`→`Exception`→`Identified` via `ResolveException`, or any non-terminal state→`Cancelled`), `IsSourceBinConfirmed`/`IsItemConfirmed`/`IsDestinationBinConfirmed`, `ConfirmedLotNumber`/`ConfirmedBatchNumber`/`ConfirmedSerialNumbers`, `ExceptionReason`, optional `SourceReferenceType`/`SourceReferenceId` (e.g. `"Purchase.GoodsReceipt"`) and `DemandReferenceType`/`DemandReferenceId` (e.g. `"WarehouseManagement.PickListLine"`) - both plain, unvalidated, never-dereferenced traceability metadata, mirroring `WarehouseTask`'s own polymorphic-reference convention.
- **`WarehouseTaskType` gains an additive `CrossDock` value** (`PutAway=0/Picking=1/Movement=2/Replenishment=3` unchanged, `CrossDock=4` added) requiring both a Source and Destination Bin - the identical requirement shape `Movement`/`Replenishment` already have. `ValidateBinRequirement` gained `CrossDock` to the same `case` label as `Movement`/`Replenishment`.
- **Three-way confirmation, not two**: Put-away tracks a Bin confirmation and an Item confirmation; Cross Dock tracks Source Bin, Item, and Destination Bin, since a cross dock move has two physical endpoints. All three are always Directed (both Bins explicitly assigned at Create - there is no "Manual cross dock"). A Bin mismatch on either endpoint flags an Exception (`CROSS_DOCK_SOURCE_BIN_MISMATCH`/`CROSS_DOCK_DESTINATION_BIN_MISMATCH`); a Product mismatch on Item confirmation is a hard rejection (`CROSS_DOCK_PRODUCT_MISMATCH`), never an Exception - mirrors Picking's own distinction between the two failure categories.
- **The one architecture decision worth calling out**: `BinType` is validated as a business rule for the first time in this module - `CreateCrossDockTaskCommandHandler` requires `SourceBinId`'s Bin to be `BinType == Receiving` and `DestinationBinId`'s Bin to be `Staging` or `Shipping`, both `Active`, both in the same Warehouse, before creating anything.
- **RF integration**: `CrossDockRfScanConfirmationHandler` reuses the shared `RfScanCommandDispatched` notification exactly like Put-away/Picking/Wave. The one genuinely new piece of scan-routing logic this sprint adds: since a Bin scan alone can't say *which* of the two Bins was scanned, the handler resolves the scanned Bin's own Id and compares it against the Task's recorded `SourceBinId`/`DestinationBinId`, dispatching to whichever matches; an unmatched Bin scan is routed to Confirm Source Bin by convention, so it still surfaces a visible Exception rather than being silently dropped.
- **Manual Identification only** - no automatic Goods-Receipt-to-Shipment-demand matching engine is built. Purchase's `GoodsReceipt` posts straight to Inventory and creates no `WarehouseTask`/event today, so there is no live trigger to react to; inventing a matching algorithm without one would be the demo code CLAUDE.md forbids (documented in "Integration Points", not silently built).
- **Cross Dock never writes to `PickList`/`PickListLine`**, even when `DemandReferenceType` references one - mirrors Wave's own "never cascades into a member Pick List" discipline exactly (Business Rule 8). If a cross-docked quantity was going to be satisfied by an existing `PickListLine`, a Supervisor must separately reconcile that Line through Picking's own existing Short Pick/Report Exception actions - an explicitly accepted operational gap, the same category of limitation Wave's own "stuck Wave" gap already documents.
- **Never calls Inventory's Posting Service** - identical reasoning to every prior execution feature's own guarantee: a Bin-to-Bin move within one Warehouse has no Warehouse-level On-Hand effect to post, since Inventory's Stock Ledger has no Bin-level granularity yet.
- **No Workflow-module approval routing** - mirrors every prior Phase 6 sprint's own "no Workflow" decision.
- **Company isolation applied from this feature's first line of code** - `CrossDockTaskCompanyGuard.EnsureBelongsToCompany`, enforced on every load-by-id command/query handler.
- **API**: single `CrossDockTasksController` - `POST/GET /api/v1/warehouse-management/cross-dock-tasks`, `GET /{id}`, `GET /{id}/history`, `POST /{id}/confirm-source-bin|confirm-item|confirm-destination-bin|resolve-exception|complete|cancel`. Permissions: `WarehouseManagement.CrossDock.Create/Read/ConfirmSourceBin/ConfirmItem/ConfirmDestinationBin/ResolveException/Complete/Cancel` (8 total, owning-module-named).
- **Frontend**: `frontend/src/modules/warehouse-management/cross-dock/` - `CrossDockTaskListView.vue` (search, Create dialog) and `CrossDockTaskDetailView.vue` (three confirmation actions, Resolve Exception, Complete, Cancel, and a History table - the last two combining Put-away's confirmation/action pattern with Warehouse Task's own History+Cancel pattern, since Put-away itself has neither), wired into the router (`/warehouse-management/cross-dock-tasks`) and nav next to Wave's own entry.
- **Migration**: `AddCrossDockTask` - adds the `CrossDockTask` and `CrossDockHistoryEntry` tables to the existing `warehouse_management` schema; no existing table altered beyond the additive `WarehouseTaskType` enum value (no column change).
- **`docs/standards/module-boundary-standard.md`**'s "Warehouse Management Module" section gained "Cross Dock (Receiving to Staging/Shipping moves ... groups no Pick Lists, never writes to PickList/PickListLine even when its own DemandReferenceType references one)" under Owns, and "Warehouse Task" now lists `CrossDock` alongside its other TaskTypes.

### Security

- A dedicated security review of every Cross Dock command/query handler, `CrossDockTasksController`'s permission-policy attributes, and `CrossDockRfScanConfirmationHandler` found **no findings**. Every load-by-id path enforces `CrossDockTaskCompanyGuard.EnsureBelongsToCompany`; the RF-scan handler's re-dispatch still flows through the same company-scoped, authenticated command handlers a manual UI call uses.

### Tests

- New unit tests: `CrossDockTaskTests` (Create guards, three-way confirmation Directed-mismatch handling for each of Source/Item/Destination independently, Product-mismatch rejection, Exception resolution clearing all three confirmations, Complete guard, Cancel guard).
- New integration tests: `CrossDockTaskRepositoryTests` (round-trip), `CrossDockPermissionTests` (reflection-based, all 8 permissions), `CrossDockCompanyGuardTests` (cross-company isolation), `CrossDockPipelineEndToEndTests` (`BinType` validation at Create - both positive and rejection cases; full Create→ConfirmSourceBin→ConfirmItem→ConfirmDestinationBin→Confirmed→Complete lifecycle asserting the linked `WarehouseTask` also reaches `Completed`; each of the three mismatch→Exception paths; ResolveException reset; Cancel from each non-terminal state), `CrossDockRfScanIntegrationTests` (a real `RfScanCommandDispatched` published through a real MediatR pipeline for GTIN-shaped and both Value-shaped - Source and Destination - payloads). The existing `PickRfScanIntegrationTests`/`PutAwayRfScanIntegrationTests`/`WaveRfScanIntegrationTests` test-only DI wiring each gained an `ICrossDockTaskRepository` registration, since `CrossDockRfScanConfirmationHandler` now also subscribes to the shared notification those suites publish - a wiring-only change, no other module's production code or business-rule assertion changed.
- Measured live via a full `dotnet test ERP.slnx` run: WarehouseManagement Unit 110/110 passing, Integration 155/155 passing. Solution total 1814 tests across all 48 test assemblies, 0 failures.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1814 tests, 48 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**With Cross Dock complete, Phase 6 - Warehouse Management is fully closed** - all eight sprints (Bin /
Location Management, Warehouse Task, Barcode Foundation, RF Device Foundation, Put-away, Picking, Wave
Picking, Cross Dock) are done. Every named Phase 6 feature from `MODULES.md` has been implemented in some
form except Packing/Loading/Dock, which remain informally represented inside Sales' own Shipment Detail
screen per Phase 6's original Objective statement - tracked in Backlog if ever promoted to their own sprint.
**Stopping here per this session's "Implement exactly ONE Sprint" / "Stop after exactly ONE Sprint"
instruction.**

## Phase 7 — Finance: Chart of Accounts (2026-07-24)

Built per `docs/specifications/usecases/finance/ChartOfAccounts.md`, the first Phase 7 sprint and this platform's first-ever Finance module. Verified Sales, Purchase, Inventory, and Warehouse Management (all four milestone prerequisites) were already complete before starting. `ERP.Modules.Finance` is a brand-new top-level module, scaffolded from scratch - four projects (`.Domain`/`.Application`/`.Infrastructure`/`.Api`), `tests/Finance/ERP.Modules.Finance.{UnitTests,IntegrationTests}`, a new `finance` schema, registered in `ERP.slnx`, wired into `src/Host/ERP.WebHost` - mirroring `ERP.Modules.WarehouseManagement`'s own scaffolding exactly, since it is this platform's most recent prior example of a top-level module built from scratch.

### Added

- **`Account` aggregate** (Company-owned, new `finance.Account` table, unique on `(CompanyId, AccountCode)`): `AccountCode` (unique per Company, immutable)/`AccountName` (mutable)/`AccountGroup` (`Asset`/`Liability`/`Equity`/`Revenue`/`Expense`, immutable - the five classic double-entry classifications)/`AccountType` (a finer classification, mutable but validated consistent with its own `AccountGroup` - `ACCOUNT_TYPE_GROUP_MISMATCH` otherwise)/`ParentAccountId` (nullable self-reference, mutable only via a dedicated `Reparent` command, never `Update`)/`IsPostingAllowed` (declared-only this sprint)/`CurrencyId` (optional, validated when set)/`Status` (`Active`⇄`Inactive`→`Closed`, the last terminal)/`EffectiveDate`/`ClosingDate` (set only by `Close`)/`Remark`.
- **Self-referencing multi-level hierarchy - reused, not reinvented**: `Account`'s tree structure (nullable `ParentAccountId`, no materialized path/closure table, unlimited depth, a dedicated `ReparentAccountCommand` separate from `UpdateAccountCommand`, an `ACCOUNT_CANNOT_BE_OWN_PARENT` guard) reuses Organization's own `Department` hierarchy pattern exactly - this platform's only prior precedent for a self-referencing business hierarchy, and its first reuse by a second module.
- **Real domain validation, not two independent enums**: a child Account's `AccountGroup` must equal its parent's own `AccountGroup` (`ACCOUNT_GROUP_MUST_MATCH_PARENT`), checked at both Create (when `ParentAccountId` is supplied) and Reparent - an Asset-group Account can never nest under a Liability-group parent. Every `AccountType` value belongs to exactly one `AccountGroup` (`CurrentAsset`/`FixedAsset`/`OtherAsset`→`Asset`; `CurrentLiability`/`LongTermLiability`→`Liability`; `OwnerEquity`/`RetainedEarnings`→`Equity`; `OperatingRevenue`/`OtherRevenue`→`Revenue`; `CostOfGoodsSold`/`OperatingExpense`/`OtherExpense`→`Expense`).
- **The one architecture decision worth calling out**: this sprint is deliberately scoped **structurally, not transactionally** - no Journal Entry, no AP/AR, no posting logic exists anywhere. `IsPostingAllowed` is stored and returned by every read but enforced against nothing, since nothing exists yet to enforce it against - the honest reading of this sprint's own "No posting logic" architecture rule.
- **Closing Account is a distinct, permanent lifecycle state** - `Active`⇄`Inactive` is a reversible toggle (`Activate`/`Deactivate`); `Close` is a separate, one-way, terminal transition (`ClosingDate` set), deliberately not a third value of the same reversible switch. A `Closed` Account is fully immutable to every other command (`ACCOUNT_CLOSED_IMMUTABLE`).
- **Cross-module validation**: new `ICurrencyValidationService` (Finance's own module-local copy, identical shape to Purchase's/Sales'/Inventory's own copies) → `GET /api/v1/master/currencies/{id}`. **No new Organization/Company port** - Company integration is purely structural via `CompanyOwnedAggregateRoot<Guid>`/`ICurrentUserContext.CompanyId`, exactly like every other Company-owned aggregate in this platform.
- **Multi-level Account Tree** (`GetAccountTreeQuery`) is a computed read - loads every Account for the caller's Company flat, assembles the parent/child tree in memory, zero persisted tree state - mirrors Wave Picking's own "computed read, never stored state" convention.
- **A real, pre-existing platform gap was flagged, not silently ignored**: Phase 3.4's own Security Hardening (MFA, OIDC federation, Argon2id, rate limiting, CORS, security headers) remains incomplete despite being a documented Phase 7 prerequisite. Chart of Accounts itself is non-transactional master data so this sprint proceeded, but Journal/Voucher/AP/AR (real money movement) must not be built until Security Hardening closes.
- **No Workflow-module approval routing** - mirrors the Master Data precedent (Warehouse/Product/Customer/Supplier are all direct, permission-gated CRUD), not the transactional-document precedent, since a Chart of Accounts is structural master data.
- **Company isolation applied from this feature's first line of code** - `AccountCompanyGuard.EnsureBelongsToCompany`, enforced on every load-by-id command/query handler; cross-company parent-Account references are independently rejected at both Create and Reparent (not just on the Account being acted on).
- **API**: single `AccountsController` - `POST/GET /api/v1/finance/accounts`, `GET .../tree`, `GET .../{id}`, `PUT .../{id}`, `POST .../{id}/reparent|activate|deactivate|close`. Permissions: `Finance.Account.Create/Read/Update/Reparent/Activate/Deactivate/Close` (7 total, owning-module-named, no central registry).
- **Frontend**: `frontend/src/modules/finance/accounts/` - `AccountListView.vue` (search, Create/Edit/Reparent dialogs, inline Activate/Deactivate/Close actions gated by Status and permission) and a new `AccountTreeView.vue` (a read-only tree browser using PrimeVue's `Tree` component - this platform's first hierarchical-tree UI), wired into the router (`/finance/accounts`, `/finance/accounts/tree`) and a new "Finance" nav section.
- **Migration**: `InitialCreate` - the `finance` schema's first migration, adding the `Account` table.
- **`src/Modules/Finance/README.md`** (new) documents the full module.

### Security

- A dedicated security review of every Account command/query handler and `AccountsController`'s permission policies found **no findings**. Every load-by-id path enforces `AccountCompanyGuard.EnsureBelongsToCompany`; `CreateAccountCommandHandler`/`ReparentAccountCommandHandler` both independently verify a supplied `ParentAccountId`'s own `CompanyId` matches the caller's before trusting its `AccountGroup`, closing the cross-tenant reference-leak class of bug before it could exist.

### Tests

- 18 new unit tests: `AccountTests` (Create guards - Code required, Group/Type consistency, Group/Parent consistency; self-parent rejection via Reparent; Status transitions Activate/Deactivate/Close; Closed-immutability guard on every mutating method; Update guards).
- 22 new integration tests: `AccountRepositoryTests` (round-trip), `AccountPermissionTests` (reflection-based, all 7 permissions), `AccountCompanyGuardTests` (cross-company isolation), `AccountPipelineEndToEndTests` (Create→Update→Reparent→Deactivate→Activate→Close full lifecycle; duplicate-Code rejection scoped per Company; Group/Type mismatch rejection; Group/Parent mismatch rejection; Closed-immutability across every mutating command; Account Tree assembly across a multi-level hierarchy).
- Measured live via a full `dotnet test ERP.slnx` run: Finance Unit 18/18 passing, Integration 22/22 passing. Solution total 1854 tests across 50 test assemblies (48 → 50, Finance's own two new assemblies), 0 failures - zero regressions in any other module, confirming the new Host/`ERP.slnx` wiring introduced no breakage.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1854 tests, 50 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**Stopping here per this sprint's explicit "Stop after Chart of Accounts is fully completed" instruction -
no other Phase 7 feature (General Ledger, Journal, Voucher, AR, AP, and the rest) was started.**

### Amendment — Account Category (three-tier classification) (2026-07-25)

A same-sprint follow-up instruction named **Account Category** as its own distinct requirement, separate from the sprint's original Account Group / Account Type pair. Updated `docs/specifications/usecases/finance/ChartOfAccounts.md` with an "Amendment" section documenting the change.

#### Added

- **Renamed the sprint's original `AccountType` enum to `AccountCategory`** (same values - `CurrentAsset`/`FixedAsset`/`OtherAsset`/`CurrentLiability`/`LongTermLiability`/`OwnerEquity`/`RetainedEarnings`/`OperatingRevenue`/`OtherRevenue`/`CostOfGoodsSold`/`OperatingExpense`/`OtherExpense`, same `ACCOUNT_CATEGORY_GROUP_MISMATCH`-shaped validation against `AccountGroup`, now correctly named for what it always represented in standard Chart of Accounts design).
- **Introduced a new, more granular `AccountType`** one tier below `AccountCategory` (e.g. `CurrentAsset` → `Cash`/`Bank`/`AccountsReceivable`/`Inventory`/`PrepaidExpense`/`OtherCurrentAsset`; `FixedAsset` → `Land`/`Building`/`MachineryEquipment`/`Vehicle`/`AccumulatedDepreciation`/`OtherFixedAsset`; and 10 more Category groupings - 39 `AccountType` values total across 12 Categories, the full mapping documented in the spec's own Amendment section), validated consistent with its own `AccountCategory` (`ACCOUNT_TYPE_CATEGORY_MISMATCH` otherwise) - the true three-tier `AccountGroup` → `AccountCategory` → `AccountType` hierarchy a commercial Chart of Accounts needs, all three stored explicitly on the aggregate rather than derived-only at read time.
- **`AccountType` is mutable**, exactly like `AccountCategory` already was - refining an Account's classification after Create (e.g. `Bank` → `Cash` within the same `CurrentAsset` Category) never requires Close-and-recreate, since neither `AccountCode` nor `AccountGroup` changes.
- **Migration `AddAccountCategory`** - hand-edited after `dotnet ef migrations add` to use a true column rename (`AccountType` → `AccountCategory`) plus a new `AccountType` column addition, rather than EF's naive auto-generated add-only diff - no data loss, every existing row's original `AccountType` value becomes its `AccountCategory` value unchanged.
- **API/Frontend**: `CreateAccountRequest`/`UpdateAccountRequest`/`AccountDto`/`SearchAccountsQuery` all gained `AccountCategory` alongside the (now more granular) `AccountType`. `AccountListView.vue`'s Create/Edit dialogs gained a third cascading dropdown (Group → Category → Type, each filtering the next); `AccountTreeView.vue` gained a Category detail row.
- **`src/Modules/Finance/README.md`** updated throughout to reflect the three-tier model.

#### Tests

- Unit tests: 18 → 20 (`AccountTests` gained coverage for `ACCOUNT_TYPE_CATEGORY_MISMATCH` alongside the renamed `ACCOUNT_CATEGORY_GROUP_MISMATCH`).
- Integration tests: 22 → 23.
- Full solution `dotnet test ERP.slnx` re-run afterward: 0 failures across all 50 test assemblies, no regressions in any other module. `npm run type-check`/`npm run build` both 0 errors.

**No Journal Entry/GL/AP/AR code was added or touched by this amendment - it remains purely structural Chart
of Accounts scope. Stopping here per the same "Stop after Chart of Accounts is fully completed" instruction.**

## Phase 3.4 — Security Hardening: Rate Limiting, CORS, Security Headers (2026-07-26)

A Chief Architect audit (2026-07-25) of ROADMAP.md/PROGRESS.md/BACKLOG.md against the actual repository confirmed - with direct code evidence, not just the PROGRESS.md checkbox - that Security Hardening remained the real open blocker flagged during the Chart of Accounts sprint. This sprint closes exactly the three sub-items with the smallest blast radius and zero domain/schema impact: **Rate Limiting**, **CORS allow-listing**, and **Security Headers**. MFA, OIDC external IdP federation, Argon2id password hashing, and account lockout/brute-force throttling are each separate, larger sprints and remain not started.

### Added

- **Rate Limiting** (`src/Shared/ERP.BuildingBlocks.Security/RateLimiting/`) - ASP.NET Core's built-in `Microsoft.AspNetCore.RateLimiting`. A **global** sliding-window policy (`RateLimiting:Global:PermitLimit`/`WindowSeconds`, configuration-driven, default 100 requests/60s) partitioned by authenticated `ICurrentUserContext.UserId` when available, falling back to caller IP for anonymous requests - so one busy authenticated user cannot starve capacity from every other caller. A stricter named **`"auth"`** fixed-window policy (`RateLimiting:Auth:PermitLimit`/`WindowSeconds`, default 5 requests/60s), always IP-partitioned (no user id exists pre-authentication), applied via `[EnableRateLimiting("auth")]` to Identity's `AuthController.Login`/`.Refresh` only - the single, minimal, additive change to that otherwise-untouched completed module (no logic change, one attribute per action). `OnRejected` returns HTTP 429 with a `Retry-After` header and the same `ApiErrorResponse` JSON envelope shape `ExceptionHandlingMiddleware` already produces for thrown exceptions, so every API error response has a consistent shape regardless of source.
- **CORS** (`src/Shared/ERP.BuildingBlocks.Security/Cors/`) - a named `"erp-cors"` policy built from an explicit `Cors:AllowedOrigins` configuration array, never `AllowAnyOrigin` (security-standard.md: "Whitelist origins. No wildcard in production."). `appsettings.json`'s production-shaped array is empty (`WithOrigins([])` matches no origin - a safe, explicit deny-by-default rather than a permissive fallback); `appsettings.Development.json` includes `http://localhost:5173` (the Vite dev server, verified against `frontend/vite.config.ts`). `AllowCredentials()` is deliberately omitted - the frontend sends its JWT via an `Authorization: Bearer` header (`frontend/src/api/http.ts`), not cookies, so credentialed CORS is not needed and was not added.
- **Security Headers** (`src/Shared/ERP.BuildingBlocks.Api/Middleware/SecurityHeadersMiddleware.cs`) - sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: geolocation=(), microphone=(), camera=()`, and a Swagger-UI-compatible `Content-Security-Policy` on every response (including error responses, since it runs immediately after `ExceptionHandlingMiddleware`); `Strict-Transport-Security` is added only when `Request.IsHttps`, never forced over plain HTTP (would break local HTTP dev/testing). The CSP's `'unsafe-inline'` relaxation for script/style is a documented, intentional trade-off for the Development-only Swagger UI, not an oversight.
- **Middleware ordering verified correct**: `ExceptionHandlingMiddleware → SecurityHeadersMiddleware → (Swagger in Development) → UseHttpsRedirection → UseCors → UseAuthentication → UseAuthorization → UseRateLimiter → MapControllers` - the documented ASP.NET Core recommended order (CORS before authentication/authorization, rate limiter before endpoint execution). A misordered call here silently no-ops, so this was checked directly against Microsoft's own documented order rather than assumed.
- **Documentation-hygiene fix, not new functionality**: PROGRESS.md's Phase 3.4 "Attachment / Document Storage" checkbox had remained unchecked since 2026-07-12 even though that exact capability shipped standalone as Phase 3.5 on 2026-07-14 (`src/Modules/Core/Attachment/README.md`) - corrected to `[x]` with a cross-reference during this same pass, found by the preceding Chief Architect audit.

### Security

- A dedicated review of the rate limiter, CORS policy, and security-headers middleware found **no findings**. Verified directly: middleware ordering matches ASP.NET Core's documented recommendation; rate-limit thresholds are configuration-driven, not hardcoded; the CORS policy is explicit-deny-by-default (`WithOrigins([])` on an empty/unset allow-list matches no origin, never falls back to a permissive default); HSTS is never sent over plain HTTP; the 429/error response shape matches the platform's existing envelope convention so no new inconsistent error format was introduced.

### Tests

- 9 new tests in a new `tests/Host/ERP.WebHost.SecurityHardeningTests` project (added to `ERP.slnx`) - the platform's first Host-level test project. No `WebApplicationFactory`/Host-test pattern existed anywhere before this sprint (Event Bus/Caching/Observability, the prior Phase 3.4 capabilities, also have zero dedicated tests), and the full `Program.cs` requires live SQL Server/RabbitMQ/Redis/Hangfire, making it unsuitable as a direct `WebApplicationFactory` target - so a lightweight `TestServer`-based harness wires only the new DI/middleware in isolation. Coverage: exceeding the `"auth"` rate limit returns 429; a request from a non-allow-listed Origin receives no CORS headers; every response carries the expected security headers; `Strict-Transport-Security` is present only on HTTPS requests, absent on HTTP.
- Measured live via a full `dotnet test ERP.slnx` run: solution total 1866 tests across 51 test assemblies (50 → 51, the new Host test assembly), 0 failures - zero regressions in any other module, confirming the `Program.cs` pipeline changes introduced no breakage.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1866 tests, 51 assemblies), all modules green.

**MFA, OIDC external IdP federation, Argon2id password hashing, and account lockout/brute-force throttling
remain not started** - Journal/Voucher/AP/AR (Phase 7's remaining real-money Finance features) must not be
built until these close, per this sprint's own Security Review and the Chart of Accounts sprint's own earlier
flag. **Stopping here per this sprint's explicit "Stop after exactly ONE Security Hardening Sprint is
completed" instruction - no Finance feature was implemented.**

## Phase 3.4 — Security Hardening: Argon2id Password Hashing (2026-07-26)

Closes the next named item from the Phase 3.4 Security Hardening checklist after the prior Rate Limiting/CORS/Security Headers sprint: **Argon2id password hashing**, replacing the PBKDF2-HMACSHA256 implementation that shipped as a documented Phase 1 deviation. MFA, OIDC federation, and account lockout remain separate, not-started sprints - untouched here.

### Added

- **`Argon2idPasswordHasher`** (`src/Modules/Core/Identity/ERP.Modules.Identity.Infrastructure/Security/Argon2idPasswordHasher.cs`) - the live `IPasswordHasher`, using `Konscious.Security.Cryptography.Argon2` (MIT-licensed; no BCL Argon2id exists). Parameters are configuration-driven via a new `Argon2idOptions` (`Identity:Argon2id` section, bound the same way `RateLimitingOptions` binds `RateLimiting`), defaulting to OWASP's second recommended configuration: `MemorySize` 65536 KB (64 MiB), `Iterations` 3, `DegreeOfParallelism` 4. Each hash is a self-describing, PHC-string-like encoding - `$argon2id$m={memory},t={iterations},p={parallelism}$base64(salt)$base64(hash)` - so a hash keeps verifying under its own embedded parameters even after `Argon2idOptions`'s defaults change later. 16-byte salt via `RandomNumberGenerator`; comparisons use `CryptographicOperations.FixedTimeEquals`.
- **Backward-compatible verification, no forced reset**: `Argon2idPasswordHasher.Verify` recognizes both the current `$argon2id$...` format and the legacy `{iterations}.{salt}.{hash}` PBKDF2 encoding, dispatching the latter to the now-DI-unregistered `Pbkdf2PasswordHasher` (kept in the codebase purely as this composed legacy-verification dependency - its own doc comment had named itself the intended swap-in point). Every existing user's current password keeps working on their very next login; nothing is invalidated.
- **`IPasswordHasher.NeedsRehash(string)`** - new interface member (additive; both `Hash`/`Verify` signatures unchanged so every other caller keeps compiling). `true` for any legacy PBKDF2 hash, or an Argon2id hash whose embedded parameters no longer match the configured `Argon2idOptions` (so a future parameter bump migrates transparently too, not just this one-time algorithm switch); `false` only for an Argon2id hash matching current parameters exactly.
- **Transparent rehash-on-login**: `LoginCommandHandler` checks `NeedsRehash(user.PasswordHash)` right after `RecordLogin()` and, if true, re-hashes the just-verified plaintext password and persists it via a new, narrow `User.RehashPassword(string, Guid)` domain method - deliberately not `ChangePassword`, which raises `UserPasswordChanged` and updates `LastPasswordChangedAt` (both wrong for an upgrade the user didn't request). `RehashPassword` raises a new, distinct `UserPasswordRehashed` domain event instead, so the audit trail never confuses an automatic format migration with the user actually changing their credentials. Persisted in the same transaction/`SaveChangesAsync` call as the login itself.
- **Configuration**: `Identity:Argon2id` added to `src/Host/ERP.WebHost/appsettings.json` only (`MemorySize`/`Iterations`/`DegreeOfParallelism` are not environment-specific, matching the precedent that `RateLimiting` is base-only while only CORS's origin allow-list varies in `appsettings.Development.json`).
- **DI**: `Identity.Infrastructure`'s `DependencyInjection.cs` now binds `Argon2idOptions` from `Identity:Argon2id` and registers `Argon2idPasswordHasher` (still a singleton) as `IPasswordHasher`, replacing `Pbkdf2PasswordHasher`'s direct registration.

### Fixed

- **Pre-existing latent bug found by this sprint's own login integration test, fixed in the same file**: `UserConfiguration`'s `UserSession` owned-collection mapping relied on EF Core's default Guid-key convention (`ValueGeneratedOnAdd`), which infers a non-default `Id` means "already exists in the database". Since `UserSession.Id` is always assigned client-side (`Guid.NewGuid()` in its constructor), issuing a new session for an *already-tracked* `User` (exactly what every login does via `IssueSession`) made EF mark the new row `Modified` instead of `Added`, producing an `UPDATE` against a non-existent row and a spurious `DbUpdateConcurrencyException` on every login that persists a session against a real relational provider - previously unobserved because no prior test exercised `LoginCommandHandler` against a real `DbContext` (only Moq-based unit tests, or repository tests that never issue a session). Fixed by adding `session.Property(s => s.Id).ValueGeneratedNever()` to `UserConfiguration`, with a corresponding empty-`Up`/`Down` EF Core migration (`20260725162242_UserSessionIdNeverGenerated`) confirming this is a client-tracking-model change only, not a schema/DDL change.
- **Same bug, confirmed and fixed in `UserRole`/`UserCompany` too**: flagged as a candidate follow-up above, then verified directly (both constructors also assign `Id = Guid.NewGuid()` client-side, same as `UserSession`) and fixed identically - `role.Property(r => r.Id).ValueGeneratedNever()` and `company.Property(c => c.Id).ValueGeneratedNever()` added to `UserConfiguration`, with a second schema-neutral migration (`20260725162728_UserRoleCompanyIdNeverGenerated`). This closes the same live risk for granting a role or adding a company assignment to an already-tracked `User` (e.g. `AssignRoleCommand`/`AssignCompanyCommand`, wherever those handlers load-then-mutate an existing `User`), not just login's own `UserSession` path. No new tests added for this specific extension - the fix is mechanically identical to the already-tested `UserSession` case and the full solution suite (1879 tests) re-ran clean afterward.
- `LoginCommandHandler` no longer calls the now-redundant `userRepository.Update(user)` before `SaveChangesAsync` - `user` is already tracked by the same scoped `DbContext` it was loaded from, so the explicit call was dead weight that (combined with the bug above) actively made the concurrency failure worse by force-walking the tracked graph.

### Tests

- `tests/Identity/ERP.Modules.Identity.UnitTests`: new `UserTests.RehashPassword_...` (updates the hash, leaves `LastPasswordChangedAt` untouched, raises `UserPasswordRehashed` and never `UserPasswordChanged`) and `LoginCommandHandlerTests.Handle_Should_RehashPassword_When_PasswordHasherSignalsNeedsRehash`. `TestPasswordHasher`/the integration tests' `FakePasswordHasher` updated for the new `NeedsRehash` interface member.
- `tests/Identity/ERP.Modules.Identity.IntegrationTests`: new `Argon2idPasswordHasherTests` (fresh hash round-trips; legacy PBKDF2 hash still verifies; wrong password rejected both formats; `NeedsRehash` true for legacy/parameter-mismatched hashes, false for a current-parameter Argon2id hash; a hash created under old parameters still verifies against a hasher configured with different current parameters) and new `LoginRehashIntegrationTests` - full `LoginCommandHandler` against a real (SQLite) `IdentityDbContext`: a user seeded with a legacy PBKDF2 hash logs in successfully and ends up with a persisted `$argon2id$...` hash afterward; wrong password still rejected; an already-current-format hash is left untouched by login.
- Identity: 31 unit tests (was 29), 14 integration tests (was 3) - all pass.
- Full `dotnet test ERP.slnx`: 1879 tests across 51 assemblies (was 1866/51), 0 failures - zero regressions in any other module.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures (1879 tests, 51 assemblies).

**MFA, OIDC external IdP federation, and account lockout/brute-force throttling remain not started.**

## Phase 3.4 — Security Hardening: Account Lockout / Brute-Force Throttling (2026-07-27)

Closes the third and final named item from the Phase 3.4 Security Hardening checklist, after the prior Rate Limiting/CORS/Security Headers and Argon2id sprints: **account lockout / brute-force throttling on login**, per `docs/specifications/usecases/core/AccountLockout.md`. MFA and OIDC external IdP federation remain separate, larger, still-not-started sprints — untouched here. This closes Security Hardening in full; Journal/Voucher/AP/AR (Phase 7's remaining real-money Finance features) may now proceed.

### Added

- **`User.RecordFailedLoginAttempt(int maxAttempts, TimeSpan lockoutDuration)` / `User.IsLockedOut()`** (`ERP.Modules.Identity.Domain.Users.User`) — two new fields, `FailedLoginAttempts` (int, default 0) and `LockedUntil` (`DateTimeOffset?`), structurally independent of `Status` per the spec's Business Rule 1: a deliberately separate mechanism from the existing admin-invoked `Lock`/`Unlock` (permanent, `Status`-based, requires an explicit admin `Unlock`). Auto-lockout is temporary and self-expiring by time, never touches `Status`, and needs no admin action. Reaching `maxAttempts` sets `LockedUntil = UtcNow + lockoutDuration`, resets `FailedLoginAttempts` to 0, and raises the new `UserAutoLocked` event; below threshold raises the new `UserLoginAttemptFailed` event (both in `Events/UserEvents.cs`, mirroring `UserLoggedIn`/`UserPasswordRehashed`'s style). `User.RecordLogin()` now also clears both fields on a successful login.
- **`LoginCommandHandler` restructured** to check `user.IsLockedOut()` *before* calling `VerifyPassword` at all — a locked-out account never reaches `passwordHasher.Verify`, avoiding wasted (deliberately expensive) Argon2id work against an account that cannot succeed regardless of password, and throws `ACCOUNT_TEMPORARILY_LOCKED`. On a failed verification (wrong password, or user not found), a failed attempt is now persisted (`user.RecordFailedLoginAttempt` + `userRepository.Update` + `unitOfWork.SaveChangesAsync`) *before* throwing `INVALID_CREDENTIALS` — previously the failure path threw immediately with no save at all, so every failed attempt was silently lost and lockout could never trigger. A nonexistent username still throws the exact same `INVALID_CREDENTIALS` with no new behavior (no aggregate exists to record against) — no new user-enumeration signal introduced.
- **New `AccountLockoutOptions`** (`Identity:AccountLockout` section: `MaxFailedAttempts` default 5, `LockoutDurationMinutes` default 15) — configuration-driven, mirroring `RateLimitingOptions`/`Argon2idOptions`'s exact binding pattern. Deliberately placed in `ERP.Modules.Identity.Application.Contracts` (not `Infrastructure`, unlike `Argon2idOptions`) because `LoginCommandHandler` — an Application-layer handler, not an Infrastructure adapter — is the direct consumer; Clean Architecture's inward-only dependency rule means Application must never reference Infrastructure. `Identity.Infrastructure`'s `DependencyInjection.cs` still owns the actual `services.Configure<AccountLockoutOptions>(configuration.GetSection(...))` binding, and `src/Host/ERP.WebHost/appsettings.json` gained the `Identity:AccountLockout` section (base file only, not environment-specific, matching the prior two sprints' own precedent that thresholds aren't environment-varying).
- **EF Core mapping + migration**: `UserConfiguration` maps the two new columns (`FailedLoginAttempts` int not-null default 0, `LockedUntil` nullable datetimeoffset). New migration `AddAccountLockout` — the first genuine schema/DDL change across all three Security Hardening sprints (the prior two were schema-neutral tracking-model fixes only).

### Security

- Verified directly, not just by end-result: a locked-out account's login attempt never calls `passwordHasher.Verify` at all (checked via the restructured control flow itself, not just the thrown exception) — closing the timing/CPU-cost side-channel Argon2id's deliberate expense would otherwise create against an account already known to be locked.
- Verified `Lock`/`Unlock`/`UserStatus` were not touched anywhere in this sprint — the auto-lockout mechanism's independence from the admin-invoked lock is structural (two entirely separate property pairs, separate event types, separate check in `LoginCommandHandler`), not just documentation.
- Thresholds confirmed configuration-driven end-to-end (`AccountLockoutOptions` bound from `Identity:AccountLockout`, no hardcoded `5`/`15` anywhere in `LoginCommandHandler`/`User`).

### Tests

- `tests/Identity/ERP.Modules.Identity.UnitTests`: new `UserTests` coverage — `RecordFailedLoginAttempt` increments below threshold and raises `UserLoginAttemptFailed`; locks and resets the counter at threshold while raising `UserAutoLocked`; `IsLockedOut` true/false around the `LockedUntil` boundary; `RecordLogin` clears both fields. New `LoginCommandHandlerTests` coverage — a failed attempt is persisted (`Update`/`SaveChangesAsync` both called) before the throw; repeated wrong passwords up to the configured threshold lock the account and a subsequent correct-password attempt still throws `ACCOUNT_TEMPORARILY_LOCKED`; a nonexistent username throws `INVALID_CREDENTIALS` without ever calling `Update`/`SaveChangesAsync` (no new behavior for a missing aggregate).
- `tests/Identity/ERP.Modules.Identity.IntegrationTests`: new `LoginLockoutIntegrationTests` — full `LoginCommandHandler` sequence against a real SQLite-backed `IdentityDbContext`, mirroring `LoginRehashIntegrationTests`'s own style: repeated wrong-password attempts up to the threshold lock the account; a locked account rejects even the correct password with `ACCOUNT_TEMPORARILY_LOCKED`; a lockout window simulated as already-elapsed (`LockedUntil` set directly in test setup, no actual sleep) allows a subsequent correct login to succeed and clears both `FailedLoginAttempts`/`LockedUntil`.
- Identity: 39 unit tests (was 31), 17 integration tests (was 14) — all pass.
- Full `dotnet test ERP.slnx`: 1890 tests across 51 assemblies (was 1879/51), 0 failures — zero regressions in any other module.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures (1890 tests, 51 assemblies).

**Phase 3.4 Security Hardening is now complete: Rate Limiting/CORS/Security Headers, Argon2id password hashing, and Account Lockout/brute-force throttling have all shipped.** MFA and OIDC external IdP federation remain separate, larger, not-started sprints and are not prerequisites named by this checklist's remaining scope for General Ledger. Per the Chart of Accounts sprint's own flag and this sprint's Security Review, Journal/Voucher/AP/AR (Phase 7's real-money Finance features) may now proceed.

## Phase 7 — Finance: General Ledger (2026-07-27)

Built per `docs/specifications/usecases/finance/GeneralLedger.md`, Phase 7's second sprint - proceeding only after the Account Lockout sprint above closed the Security Hardening gate that had explicitly paused a direct request to build this feature. This is **Phase 7's first real-money feature**: five new aggregates inside the existing `ERP.Modules.Finance` module, turning Chart of Accounts (purely structural) into an operating double-entry ledger.

### Added

- **`FiscalYear`** (Company-owned, owns `FiscalPeriod[]` - mirrors `PickList`'s own header/owned-lines shape) - **Year Opening** (`OpenFiscalYearCommand`) generates a configurable count of periods (default 12) evenly spanning `StartDate`..`EndDate`, rejecting any date-range overlap with another Fiscal Year in the same Company. Each `FiscalPeriod` carries its own three-value **Accounting Period Status** (`Open`⇄`Locked`→`Closed`, with `Reopen` gated by a separate, more sensitive permission than routine Close/Lock). **Year Closing Preparation** (`PrepareFiscalYearClosingCommand`) is a readiness gate only - validates every Period is `Closed` and no `JournalEntry` referencing the year is still `Draft`, then marks the year `PendingClose`; it never rolls balances forward or locks the year permanently - that remains Phase 7's own separately-listed, still-future "Financial Closing" feature, deliberately not conflated with this one.
- **`PostingRule`** (Company-owned, flat) - `(EventType, Direction)` → `DebitAccountId`/`CreditAccountId`, both validated (`IsPostingAllowed`/`Active`/same-Company). At most one Active rule per event/direction per Company. Makes every automatic posting fully configuration-driven - no Account is ever named in code (CLAUDE.md's own "never hardcode business logic" rule, applied to postings).
- **`JournalEntry`** (Company-owned, owns `JournalEntryLine[]`) - **Journal Posting**: `Create` requires at least 2 Lines, each exactly Debit-or-Credit (never both/neither), the whole entry balanced (`sum(Debit) == sum(Credit)`, `JOURNAL_ENTRY_NOT_BALANCED`), and every Line's Account `IsPostingAllowed`/`Active` (`ACCOUNT_NOT_POSTING_ALLOWED`/`ACCOUNT_NOT_ACTIVE`) - **the real enforcement Chart of Accounts' own spec explicitly deferred** ("the field exists because a future Journal/Voucher feature will need it" - this is that feature). `Post` (only from `Draft`, re-checks the target `FiscalPeriod` is still `Open` at Post time, not just Create time) updates `LedgerBalance`. `Reverse` (only from `Posted`) creates a **new**, separate Posted entry with every Line's Debit/Credit swapped and traces back to the original via `SourceReferenceType = "Finance.JournalEntry"` - the original is marked `Reversed`, never mutated or deleted.
- **`LedgerBalance`** (Company-owned, flat, one row per `(AccountId, FiscalPeriodId)`) - the one aggregate in this feature maintaining incrementally-updated state rather than a computed read (a deliberate divergence from this platform's own repeated "computed read, never stored state" convention - a General Ledger balance is genuinely too expensive to replay from full posting history on every read). `ClosingBalance` computed from the posting Account's own `AccountGroup` normal-balance direction (`Opening + Debit - Credit` for Asset/Expense; `Opening + Credit - Debit` for Liability/Equity/Revenue), `OpeningBalance` carried forward from the prior period's own `ClosingBalance` (0 for an Account's first period). **Trial Balance** (`GetTrialBalanceQuery`) is a computed read over `LedgerBalance` for one Period, joined with `Account`, asserting `sum(Debit totals) == sum(Credit totals)` across every row - the double-entry invariant made platform-visible.
- **The one architecture decision worth calling out**: automatic Journal Entries are triggered entirely by Inventory's own pre-existing Phase 5.8 "Inventory Finance Readiness" events (`InventoryTransactionPosted`/`InventoryValuePosted`/`InventoryCostAdjusted`) - which were Inventory-Domain-local, not shared-BuildingBlocks-hosted like `RfScanCommandDispatched`, a real gap `InventoryFinanceReadiness.md`'s own text anticipated but did not close. This sprint closes it the **exact same way Put-away's own RF integration closed the identical gap for RF Device Foundation**: three new, additive, field-mirrored notifications in a new `src/Shared/ERP.BuildingBlocks.Application/Inventory/` folder, published by Inventory's own existing Application-layer handlers/services (`InventoryPostingService`'s `PostReceiptAsync`/`PostIssueAsync`/`PostAdjustmentAsync`, `RecalculateCostCommand`'s handler, `CreateCostAdjustmentCommand`'s handler) **alongside** their own unchanged internal domain-event raise - via an optional, DI-resolved `IPublisher` parameter so all pre-existing Inventory test call sites that construct these types manually keep compiling unchanged. Enum fields on the shared contracts (`TransactionType`/`Direction`/`Method`) became plain strings, since `ERP.BuildingBlocks.Application` cannot reference Inventory's own Domain enum types. **Inventory's own 179 unit + 206 integration tests all pass completely unchanged**, confirming the mirrored publish is purely additive.
- **Finance's own `InventoryTransactionPostedHandler`/`InventoryValuePostedHandler`/`InventoryCostAdjustedHandler`** (Application layer, referencing only `ERP.BuildingBlocks.Application.Inventory`, never `ERP.Modules.Inventory.*`) resolve the current Open `FiscalPeriod` for the event's Company/date and an Active `PostingRule` for `(EventType, Direction)` via a shared `AutomaticPostingResolver`; if both resolve plus a real, positive monetary amount exists, they post through the **exact same** `CreateJournalEntryCommand`/`PostJournalEntryCommand` a manual UI action would use - zero duplicated posting logic between manual and automatic paths. **No amount is ever invented** - an Issue transaction's null `UnitCost` (cost not yet derived by Cost Recalculation, a documented pre-existing gap) or a missing `PostingRule` is silently skipped and logged; any exception the posting pipeline itself raises is caught and logged too, **never propagated back to Inventory**, which must never know or care whether Finance is even installed.
- **Purchase and Sales integration is realized transitively through Inventory's own events only** - satisfying "Inventory, Sales and Purchase remain independent of Finance" for all three simultaneously: neither Purchase nor Sales gains any new dependency on Finance (both already post through Inventory's own `IInventoryPostingService`, unchanged), and Finance gains no dependency on either. Confirmed via direct grep: zero project references from `ERP.Modules.Finance.*` to `ERP.Modules.Inventory.*`/`ERP.Modules.Purchase.*`/`ERP.Modules.Sales.*` anywhere.
- **All postings occur through Finance's own commands, never a bypass** - `CreateJournalEntryCommand`/`PostJournalEntryCommand` are the only way a `LedgerBalance` row is ever mutated, whether the caller is a Finance Manager's manual entry or Finance's own internal event handler.
- **No Workflow-module approval routing** - manual Journal Entry Create/Post/Reverse are direct, permission-gated Finance Manager actions, mirroring the Master-Data-shaped precedent (not the transactional-document-with-approval one) since a Journal Entry here is closer to a direct professional action.
- **Company isolation applied from this feature's first line of code** across all five new aggregates, plus cross-Company `Account`/`FiscalPeriod` reference rejection on every command that accepts one as input (not just the aggregate being acted on directly).
- **API**: `FiscalYearsController`, `PostingRulesController`, `JournalEntriesController`, `LedgerBalancesController` - every route from the spec's "API Candidates" section. Permissions: 15 new `Finance.FiscalYear.*`/`Finance.FiscalPeriod.*`/`Finance.PostingRule.*`/`Finance.JournalEntry.*`/`Finance.LedgerBalance.Read` (owning-module-named, no central registry, same attribute-based convention as every other module).
- **Frontend**: `frontend/src/modules/finance/{fiscal-years,posting-rules,journal-entries,ledger-balances}/` - Fiscal Year list (Create dialog, Prepare Closing action) and detail (Period table with inline Close/Lock/Reopen), a flat Posting Rule list (reusing the existing Account search for Debit/Credit dropdowns), Journal Entry list (a dynamic Lines editor with a running Debit/Credit total and a client-side balanced/not-balanced indicator - the backend remains authoritative) and detail (Post/Reverse actions), and a Trial Balance view (Period picker, a Debit=Credit footer check) - all wired into the existing "Finance" nav section and router under `/finance/*`.
- **Migration**: `AddGeneralLedger` - adds all six new tables to the existing `finance` schema; no existing table altered.
- **`docs/standards/module-boundary-standard.md`**'s "Finance Module" section updated: gained Fiscal Year/Period, Posting Rule, Journal Entry, Ledger Balance under Owns; corrected a stale "May Read: Sales, Purchase, Inventory" (Finance never reads any of the three directly - only subscribes to Inventory's own events) into an explicit integration note describing the transitive, event-only relationship.

### Security

- A dedicated security review of `CreateJournalEntryCommandHandler`/`PostJournalEntryCommandHandler`, the shared `JournalEntryLineAccountValidation`/`FiscalPeriodResolution` helpers, and `AutomaticPostingResolver` found **no findings**. Verified directly: company-scoping is enforced on every load-by-id path and on every cross-Company reference a command accepts as input (a `ParentAccountId`-style check applied here to `AccountId`/`FiscalPeriodId`); the automatic-posting resolver's broad exception catch is a deliberate, documented architectural choice (never let a Finance-side failure propagate into Inventory's own request pipeline), not an oversight; `IPublisher` resolution for the mirrored Inventory events is confirmed to work correctly in production via the container-wide MediatR registration, independent of the optional-parameter-for-test-compatibility design choice.

### Tests

- 50 new Finance unit tests (`FiscalYearTests`, `PostingRuleTests`, `JournalEntryTests`, `LedgerBalanceTests`) and 74 new Finance integration tests (`FiscalYearRepositoryTests`, `JournalEntryRepositoryTests`, `PostingRuleRepositoryTests`, `LedgerBalanceRepositoryTests`, `GeneralLedgerPermissionTests`, `GeneralLedgerCompanyGuardTests`, `JournalEntryPipelineEndToEndTests`, `InventoryEventAutoPostingIntegrationTests` - a real MediatR-driven test publishing the shared Inventory notifications and asserting the correct automatic Journal Entry was created and posted, or correctly skipped).
- One additive Inventory-side test (`InventoryFinanceMirroredPublishTests`) confirming the mirrored shared-notification publish happens alongside the existing internal domain event, without altering any pre-existing Inventory test's own assertions.
- Measured live via a full `dotnet test ERP.slnx` run: Finance 50/50 unit + 74/74 integration; Inventory's own pre-existing 179 unit + 206 integration tests all pass completely unchanged; solution total 1975 tests across 51 test assemblies (1890 → 1975), 0 failures.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1975 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**This closes Phase 7's General Ledger feature.** Journal, Voucher, Accounts Receivable, Accounts Payable,
Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial
Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's
explicit "Stop after General Ledger is fully completed" instruction.**

## Phase 3.4 — Security Hardening: Token Revocation via Logout / Logout-All-Sessions (2026-07-27)

The fourth Security Hardening sprint, per `docs/specifications/usecases/core/TokenRevocation.md` — a repo-wide security audit finding (2026-07-27), not a re-opened Journal-Posting-style gate (that decision already closed in full with the Account Lockout sprint above). Closes `security-standard.md`'s Session Management gap: "Forced Logout: Supported" / "Token Revocation: Required" had no endpoint anywhere in the platform before this sprint. MFA, OIDC federation, and access-token revocation/denylisting remain separate, larger, not-started gaps — untouched here.

### Added

- **`User.RevokeAllSessions()`** (`ERP.Modules.Identity.Domain.Users.User`) — iterates every currently-`IsActive` `UserSession`, calls the existing (already-`internal`) `UserSession.Revoke()` on each, and raises one new `UserSessionRevoked` event per session actually revoked. Idempotent by construction: a session that is already revoked or naturally expired is skipped entirely — no event, no re-revoke — and zero active sessions is a silent no-op that never throws. Composed entirely from the same primitives `RefreshTokenCommandHandler`'s own rotation step already used (`RevokeSession`), no new session-lookup mechanism.
- **New `UserSessionRevoked(Guid UserId, Guid SessionId)` domain event** (`Events/UserEvents.cs`, mirrors `UserAutoLocked`/`UserLoggedIn`'s own style).
- **`LogoutCommand(string RefreshToken)` + `LogoutCommandHandler`** (`Application/Authentication/Logout/`) — loads the authenticated caller's own `User` via `ICurrentUserContext.UserId` (never from the token being revoked, since the endpoint is itself `[Authorize]`-gated and already knows who is calling), hashes the supplied token via the same `IAuthTokenIssuer.HashRefreshToken` Login/Refresh already use, finds the matching session via the existing `User.FindActiveSession`, and revokes it via the existing `User.RevokeSession`. An unknown or already-revoked token is a **successful no-op** — returns without throwing — per the spec's Business Rule 2 (logging out of a session that no longer exists is not a failure from the caller's own point of view). `IAuditableCommand`, `Action = "Logout"`.
- **`LogoutAllSessionsCommand` + `LogoutAllSessionsCommandHandler`** (`Application/Authentication/LogoutAllSessions/`) — loads the caller's own `User` via `ICurrentUserContext.UserId`, calls the new `User.RevokeAllSessions()`. No refresh token input — targets every session for the calling user, the account-compromise "log out everywhere" response. `IAuditableCommand`, `Action = "LogoutAllSessions"`.
- **`AuthController` gains `POST /api/v1/core/auth/logout` (body: `{ refreshToken }`) and `POST /api/v1/core/auth/logout-all` (no body)** — both `[Authorize]`, a deliberately different attribute from this same controller's existing `Login`/`Refresh` actions (`[AllowAnonymous]`), since both new endpoints require an already-authenticated caller acting on their own session(s). Both return `204 NoContent` on success. New `LogoutRequest(string RefreshToken)` contract added alongside the existing `LoginRequest`/`RefreshTokenRequest` in `Contracts/LoginRequest.cs`.
- **No new permission** — both commands are gated only by `[Authorize]` (any authenticated user, acting only on their own session(s)), mirroring how the existing, unaudited-by-permission `ChangePassword` self-service action already works. No Permission-module policy string was added.

### Security

- Confirmed access tokens remain entirely stateless and untouched by this sprint — a revoked refresh token stops future token *refreshes* only; it does not invalidate an already-issued access token before its own natural ≤15-minute expiry. Access-token revocation/a denylist remains a real, larger, separate, explicitly-documented future gap (would require a stateful revocation check on every request, e.g. Redis-backed — a meaningful architecture change from today's pure signature/expiry JWT validation).
- Verified `LoginCommandHandler`/`RefreshTokenCommandHandler`/Account Lockout/Argon2id/Rate Limiting/CORS/Security Headers were not touched anywhere in this sprint — purely additive to `AuthController`/`User`/two new commands.
- Verified an unknown/already-revoked refresh token on Logout never throws and never leaks whether the token was ever valid — a successful no-op response in both cases, closing the enumeration concern the spec's own Business Rule 2 called out.
- `AuditBehavior`'s existing pipeline now also captures `Logout`/`LogoutAllSessions` on success automatically, closing `security-standard.md`'s "Logout... shall be logged" requirement for the one new action this sprint adds. **Not fixed by this sprint** (explicitly out of scope, matching the spec's own "Integration Points"): `AuditBehavior` only fires on successful completion, so a failed `Login`/lockout event still does not reach the Audit trail — a separate, already-identified gap.

### Tests

- `tests/Identity/ERP.Modules.Identity.UnitTests`: new `UserTests.RevokeAllSessions_*` coverage — revokes every active session and raises one `UserSessionRevoked` event per session actually revoked; leaves already-revoked/expired sessions untouched and raises no event for them; idempotent (a second call after all sessions are already revoked, or a user with zero sessions at all, raises nothing and never throws).
- `tests/Identity/ERP.Modules.Identity.IntegrationTests`: new `LogoutIntegrationTests` against a real SQLite-backed `IdentityDbContext`, mirroring `LoginLockoutIntegrationTests`'s/`LoginRehashIntegrationTests`'s own style — a valid, active refresh token is revoked by `LogoutCommandHandler` and a subsequent `RefreshTokenCommandHandler` call with the same token then fails with `INVALID_REFRESH_TOKEN`; an unknown/already-revoked token on Logout still returns success with no exception; `LogoutAllSessionsCommandHandler` revokes every one of a user's 3 active sessions (each subsequently fails to Refresh) while leaving a different user's own session completely untouched (cross-user isolation).
- Identity: 43 unit tests (was 39), 20 integration tests (was 17) — all pass.
- Full `dotnet test ERP.slnx`: 1982 tests across 51 assemblies (was 1975), 0 failures — zero regressions in any other module.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures (1982 tests, 51 assemblies).

**This closes the Token Revocation gap named in the repo-wide security audit.** Access-token revocation/a denylist, `AuditBehavior` not capturing failed-login/lockout events, and MFA/OIDC federation all remain separate, larger, not-started/not-closed items for future sprints.

## Phase 7 — Finance: Journal (2026-08-01)

Built per `docs/specifications/usecases/finance/Journal.md`, Phase 7's third sprint - the Security Hardening gate on real-money Finance features (closed by the Account Lockout sprint before General Ledger proceeded) remains closed, so this sprint proceeded directly. Layers classification and reporting on top of General Ledger's own already-complete `JournalEntry` Create/Post/Reverse - **does not rebuild any of General Ledger's own posting mechanics, balance invariant, or automatic-posting pipeline**.

### Added

- **`JournalEntryType`** (`General`/`Adjustment`/`Opening`/`Closing`/`Reversal`) - one new enum, and one new property, `JournalEntry.JournalType`, set once at Create and immutable afterward, orthogonal to the pre-existing `Status` lifecycle (`Draft`→`Posted`→`Reversed`). Manual `Create` defaults to `General` when the caller omits a Type - matches every one of Finance's own pre-existing automatic-posting call sites (`InventoryEventHandlers`), which needed **zero code change**. `Reversal` is system-reserved: `Create` rejects a caller-supplied `Reversal` (`JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED`); only the pre-existing `CreateReversal` produces one, assigning it internally every time regardless of the original entry's own Type.
- **Journal Register** (`GetJournalRegisterQuery`/`IJournalRegisterReadStore`) - a second, total-bearing read-model over the same `JournalEntry`/`JournalEntryLine` tables the pre-existing `SearchJournalEntries` already reads. Filterable by Fiscal Period, a `PostingDate` range (`DateFrom`/`DateTo`), `JournalType`, `Status`, and/or `AccountId` (matches if *any* Line on the entry references that Account); returns one row per matching entry plus a footer (`TotalDebit`, `TotalCredit`, `Count`) summed across **every** matching entry, not just one page - the one capability `SearchJournalEntries` (paged, no Account filter, no totals) does not provide. An inverted date range or a filter matching zero entries returns an empty result with zero totals, never an error.
- **No new permission** - the Journal Register reuses the pre-existing `Finance.JournalEntry.Read` policy (it is a read-only view over the same aggregate `SearchJournalEntries`/`GetJournalEntryById` already gate with it); `JournalType` on Create is gated by the pre-existing `Finance.JournalEntry.Create`.
- **API**: `POST /api/v1/finance/journal-entries` gains an optional `journalType` field; `GET .../journal-entries` gains an optional `journalType` filter; new `GET .../journal-entries/register`.
- **Frontend**: Journal Entry list gained a Journal Type filter and table column; the Create dialog gained a Journal Type selector (restricted to the four caller-selectable Types, `Reversal` excluded from the option list); the detail view displays it. New `frontend/src/modules/finance/journal-entries/views/JournalRegisterView.vue`, mounted at `/finance/journal-register` and wired into the existing "Finance" nav section - a filterable register table with a Debit/Credit/Count totals footer, mirroring `TrialBalanceView`'s own footer pattern (`ColumnGroup`/`Row` with a client-side Balanced/Mismatch `Tag`).
- **Migration**: `AddJournalType` - adds `JournalEntry.JournalType int NOT NULL DEFAULT 0` plus its own index to the existing `finance` schema; every pre-existing row defaults to `General`, no data loss, no other table touched.

### Security

- No new permission surface (Business Rule 5 of the spec) - the Journal Register was verified to require exactly the same `Finance.JournalEntry.Read` policy as the pre-existing `SearchJournalEntries`/`GetJournalEntryById` actions, via the same reflection-based `GeneralLedgerPermissionTests` this platform already uses to guard every controller action having an explicit policy.
- `JournalType` is immutable after Create (mirrors `FiscalPeriodId`/Line `AccountId`'s own precedent) - correcting a misclassified entry is Reverse-and-recreate, never edit-in-place, consistent with this platform's own "never mutate a posted document" convention.

### Tests

- New `JournalEntryTests` cases: `Create` defaults `JournalType` to `General` when omitted; `Create` accepts each of `General`/`Adjustment`/`Opening`/`Closing`; `Create` throws `JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED` for a caller-supplied `Reversal`; `CreateReversal` always produces `JournalType == Reversal`, parameterized across every possible original Type.
- New `JournalRegisterQueryTests` (integration, real SQLite-backed repositories): Journal Type filter correctness with footer totals summed only across matching entries; Account filter matching any Line; empty result (never an error) for an inverted date range.
- `GeneralLedgerPermissionTests` extended with the new Register endpoint, asserting it requires the pre-existing `Finance.JournalEntry.Read` policy.
- Measured live via a full `dotnet test ERP.slnx` run: Finance 60 unit tests (was 20 for this suite) + 78 integration tests (was 74); solution total 1996 tests across 51 test assemblies (1982 → 1996), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (1996 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**This closes Phase 7's Journal feature.** Voucher, Accounts Receivable, Accounts Payable, Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "implement exactly one Finance sprint, then stop" instruction.**

## Phase 7 — Finance: Voucher (2026-08-02)

Built per `docs/specifications/usecases/finance/Voucher.md`, Phase 7's fourth sprint. **Architecture: Voucher owns the accounting document and its approval; Journal owns the accounting entry; Ledger owns the balance - Voucher never updates a balance directly.** This is Finance's first sprint integrating with the Workflow module (approval routing) and the Attachment module (supporting documents), both reused entirely unchanged via the exact patterns Purchase Order/Sales Order already established platform-wide - Chart of Accounts, General Ledger, and Journal (Phase 7's first three sprints) are untouched by this one.

### Added

- **`Voucher`** (Company-owned aggregate root, owns `VoucherLine[]` - identical shape to `JournalEntry`/`JournalEntryLine`) - `VoucherNumber` (unique per Company, caller-supplied, immutable - an auto-numbering sequence is a documented, deliberately deferred future enhancement)/`VoucherType` (`Payment`/`Receipt`/`Contra`/`Journal`, immutable)/`FiscalPeriodId` (must be `Open` at Create, reuses the pre-existing `FiscalPeriodResolution.RequireOpenAsync`)/`PostingDate`/`Description`/`Status` (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed`)/`SourceReferenceType`/`SourceReferenceId` (polymorphic, the same convention `JournalEntry`'s own field pair already established - populated only by this sprint's own Reverse mechanism)/`WorkflowInstanceId` (nullable, set once Submitted)/`JournalEntryId` (nullable, set only once `Posted` - the *only* place a Voucher ever touches a balance-affecting object, and even then only by reference)/`RejectionReason` (nullable). **`Create`** requires at least 2 Lines, each exactly Debit-or-Credit (`VOUCHER_LINE_MUST_BE_DEBIT_OR_CREDIT`), the whole Voucher balanced (`VOUCHER_NOT_BALANCED`) - the identical invariant shape `JournalEntry` already established, checked at Create so a Voucher can never even reach Submit unbalanced. `VoucherNumber` uniqueness within the Company is enforced at Create (`VOUCHER_NUMBER_ALREADY_EXISTS`).
- **`VoucherLineAccountValidation`** (Application layer) - a Voucher-local mirror of `JournalEntryLineAccountValidation`, not a reuse of it (the two features remain independently evolvable even though their Line shapes currently match) - the real enforcement of Account existence/same-Company/`IsPostingAllowed`/`Active` (`ACCOUNT_NOT_POSTING_ALLOWED`/`ACCOUNT_NOT_ACTIVE`).
- **Workflow integration, the only path to `Posted`/`Rejected`**: `Submit` (`Draft`→`PendingApproval`) starts an approval instance via a new **Finance-local** `IWorkflowService`/`HttpWorkflowService` pair (`src/Modules/Finance/ERP.Modules.Finance.Application/Common/Ports/IWorkflowService.cs` / `ERP.Modules.Finance.Infrastructure/ExternalServices/HttpWorkflowService.cs`) - an own copy per the platform's established no-shared-library convention, HTTP call to Workflow's own `POST /api/v1/core/workflow`, `WorkflowDefinitionId` resolved from configuration key `Workflow:Definitions:VoucherApproval` (workflows are configured data, never hardcoded). Its `HttpClient` is registered under the explicit name `"Finance.IWorkflowService"` (Inventory's own copy already set this `"{Module}.IWorkflowService"` naming precedent) since `AddHttpClient<TClient,TImpl>` keys registrations by type name only, ignoring namespace, and Purchase/Sales/Inventory already register their own identically-named `IWorkflowService`/`HttpWorkflowService` pair. **New `VoucherWorkflowOutcomeHandler : INotificationHandler<ApprovalOutcomeAnnounced>`** (the pre-existing, shared `ERP.BuildingBlocks.Application.Workflow` notification) is, byte for byte, `PurchaseOrderWorkflowOutcomeHandler`'s own shape - the *only* place `Voucher.Post()`/`Reject()` are ever called from; there is no public Post/Approve/Reject API endpoint on Voucher itself. On a final Approval, it delegates to a new **`VoucherPostingService`**, which builds `JournalEntryLineRequest[]` directly from the Voucher's own Lines and posts through the *exact same* `CreateJournalEntryCommand`/`PostJournalEntryCommand` a manual Journal Entry or an automatic Inventory posting already use (`SourceReferenceType = "Finance.Voucher"`/`SourceReferenceId = voucher.Id` for traceability), then calls `voucher.Post(journalEntryId, actorId)` - storing only a `Guid` reference, never mutating a balance itself. On rejection, it calls `voucher.Reject(reason, actorId)` directly - no Journal Entry is ever created for a rejected Voucher.
- **No Finance-side approve/reject endpoint or permission** - the frontend calls Workflow's own generic `PATCH /api/v1/core/workflow/{workflowInstanceId}/approve|reject` directly using the Voucher's own `workflowInstanceId`, gated by Workflow's own pre-existing `Workflow.Approve`/`Workflow.Reject` policies, exactly mirroring Purchase Order's own precedent.
- **`Voucher.Post(journalEntryId, actorId)` deliberately accepts two predecessor states** - `PendingApproval` (the normal, Workflow-approved path) or `Draft` (the Reverse path below) - a documented, deliberate divergence from the platform's usual one-predecessor-state transition guard: a reversal Voucher is a system-generated correction of an already-approved original, so re-routing it through a second approval would be redundant, the same reasoning `JournalEntry.Reverse` already applies.
- **`Reverse`** (only from `Posted`) - `Voucher.CreateReversal` builds a new Voucher (`Draft`, every Line's Debit/Credit swapped, `VoucherNumber = "REV-" + original`, `SourceReferenceType = "Finance.Voucher"`/`SourceReferenceId = original.Id`), exactly mirroring `JournalEntry.CreateReversal`'s own shape. `ReverseVoucherCommandHandler` then reverses the *original's own* `JournalEntryId` through the pre-existing `ReverseJournalEntryCommand` (General Ledger's own reversal mechanism, completely unchanged), Posts the reversal directly (the Draft-predecessor path above), then marks the original `Reversed` - the original's own Lines/`JournalEntryId` are never mutated or deleted.
- **Attachment integration is frontend-only, zero backend dependency** - `AttachmentFile` is entity-agnostic by design (`EntityType`/`EntityId`, no per-consumer schema); the Voucher detail page simply embeds the pre-existing, generic `AttachmentPanel.vue` with `entity-type="Finance.Voucher"`, identical to Purchase Order's own embed. No new Attachment-side code, no Finance-side Attachment port.
- **Company isolation applied identically to every prior Finance feature** - `VoucherCompanyGuard.EnsureBelongsToCompany` on every caller-suppliable-id load path (`GetById`/`Submit`/`Reverse`), plus cross-Company `FiscalPeriodId`/Line `AccountId` rejection on every command that accepts one as input. `VoucherWorkflowOutcomeHandler` looks its Voucher up by `WorkflowInstanceId` (system-triggered, not an arbitrary caller-suppliable id), mirroring `PurchaseOrderWorkflowOutcomeHandler`'s own identical omission of a company check there.
- **API**: `VouchersController` - `POST/GET /api/v1/finance/vouchers`, `GET /{id}`, `POST /{id}/submit`, `POST /{id}/reverse`. Permissions: 4 new `Finance.Voucher.Create/Read/Submit/Reverse` (owning-module-named, no central registry, same attribute-based convention as every other module) - no Finance-side approve/reject permission.
- **Frontend**: `frontend/src/modules/finance/vouchers/{api.ts,types.ts,views/VoucherListView.vue,views/VoucherDetailView.vue}` - a list view (Voucher Type/Status/Fiscal Period filters, a dynamic Lines editor with a running Debit/Credit total in the Create dialog) and a detail view (Submit/Approve/Reject/Reverse actions calling `workflowApi`/`vouchersApi` directly, an embedded `AttachmentPanel`) - mounted under `/finance/vouchers*`, wired into the existing "Finance" nav section.
- **Migration**: `AddVoucher` - adds `Voucher`/`VoucherLine` to the existing `finance` schema (including a unique `(CompanyId, VoucherNumber)` index); no existing table altered.
- **`docs/standards/module-boundary-standard.md`**'s "Finance Module" section gained an integration note: Workflow integration is HTTP + the shared `ApprovalOutcomeAnnounced` notification (own local port/adapter copy); Attachment integration is frontend-only. Zero project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Workflow.*`/`ERP.Modules.Attachment.*` anywhere (confirmed via direct grep).

### Security

- A dedicated security review of `CreateVoucherCommandHandler`/`SubmitVoucherCommandHandler`/`ReverseVoucherCommandHandler`/`VoucherWorkflowOutcomeHandler`/`VoucherPostingService` found **no findings**. Verified directly: `LedgerBalance` is never referenced anywhere under the new `Vouchers/` folders in any project - the architecture rule "Voucher never updates balances directly" holds structurally, not just by convention; company-scoping is enforced on every load-by-id path a caller can supply an id to; `VoucherWorkflowOutcomeHandler`'s `TargetModule` filter (`"Finance.Voucher"`) and `WorkflowInstanceId` lookup correctly no-op for any other module's workflow outcome or an unknown/stale instance id, mirroring `PurchaseOrderWorkflowOutcomeHandler` exactly; no Finance-side approve/reject endpoint exists, closing off any risk of a Finance-specific authorization gap on that action (Workflow's own `Workflow.Approve`/`Workflow.Reject` policies are the single source of truth).

### Tests

- 18 new Finance unit tests (`VoucherTests` - Create guards including minimum Lines/balance/Line debit-xor-credit/VoucherNumber-required, Submit transition and guard, AttachWorkflowInstance guard, `Post` accepting both `PendingApproval` and `Draft` predecessors and rejecting a repeat Post, Reject transition/guard/reason capture, `CreateReversal`/`MarkReversed` transitions and Line-swap/VoucherNumber-prefix correctness) and 14 new Finance integration tests (`VoucherRepositoryTests` - round-trip persistence, `VoucherNumber` uniqueness-per-Company; `VoucherPermissionTests` - reflection-based, every new permission; `VoucherCompanyGuardTests` - cross-Company isolation; `VoucherPipelineEndToEndTests` - a real MediatR-container-driven Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipeline asserting a real, Posted `JournalEntry`/`LedgerBalance` were created exactly as a manual entry would; a Reject path asserting zero `JournalEntry` was ever created; a Reverse path asserting the reversal Voucher/JournalEntry/LedgerBalance triple).
- Measured live via a full `dotnet test ERP.slnx` run: Finance 78/78 unit (was 60) + 92/92 integration (was 78); solution total 2028 tests across 51 test assemblies (1996 → 2028), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2028 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**This closes Phase 7's Voucher feature.** Accounts Receivable, Accounts Payable, Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "implement ONLY the Voucher feature... Stop after Voucher is fully completed" instruction.**

## Phase 7 — Finance: Accounts Payable (2026-08-02)

Built per `docs/specifications/usecases/finance/AccountsPayable.md`, Phase 7's fifth sprint. **Architecture: AP owns supplier liabilities; AP creates accounting vouchers through Finance's own existing services (`CreateVoucherCommand`/`VoucherPostingService`); AP never updates General Ledger directly; Journal Posting remains entirely inside Finance.** Chart of Accounts, General Ledger, Journal, and Voucher (Phase 7's first four sprints) are untouched by this one; Purchase (Phase 4) is complete and consumed read-only via HTTP.

### Added

- **`SupplierInvoice`** (Company-owned aggregate root, owns `SupplierInvoiceLine[]`) - `InvoiceNumber` (unique per Company)/`SupplierId` (validated exists/Active via a new Finance-local `ISupplierValidationService`, mirroring Purchase's own identically-shaped port)/`PurchaseOrderId`/`GoodsReceiptId` (both nullable)/`PayableAccountId` (the AP control Account each Invoice credits, validated posting-allowed/Active)/`FiscalPeriodId` (must be `Open` at Create)/`InvoiceDate`/`DueDate` (must be ≥ `InvoiceDate`, `AP_DUE_DATE_BEFORE_INVOICE_DATE`)/`Status` (`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→`Cancelled`)/`MatchStatus` (`NotMatched`/`Matched`/`Variance`)/`WorkflowInstanceId`/`VoucherId` (nullable, set only once `Approved` - the *only* place a Supplier Invoice ever touches a balance-affecting object, and even then only by reference)/`PaidAmount` (drives a computed `PaymentStatus`, never stored). Unlike `JournalEntry`/`VoucherLine`, a `SupplierInvoiceLine` carries no separate Debit/Credit split - every Line is implicitly the Debit (Expense/Asset) side, with the header's own single `PayableAccountId` always the Credit side, the natural shape of a supplier invoice.
- **`SupplierNote`** (Company-owned aggregate root, owns `SupplierNoteLine[]`) - one aggregate with a `NoteType` discriminator (`Credit`/`Debit`), mirroring `Voucher`'s own "one aggregate + Type enum" shape rather than two near-identical classes. Must reference an `Approved` `SupplierInvoice` (`AP_SUPPLIER_INVOICE_NOT_APPROVED` otherwise - a Note can only adjust an already-posted liability); inherits that Invoice's own `PayableAccountId` at posting time, never caller-supplied separately.
- **Three-Way Matching, header-total level** (`ThreeWayMatchingService`, run once at Submit) - compares the Invoice against its linked Purchase Order/Goods Receipt, read via a new Finance-local `IPurchaseDocumentValidationService` (HTTP, mirrors `ICurrencyValidationService`'s own pattern exactly - Finance never references `ERP.Modules.Purchase.*`). `Matched` requires the Purchase Order exists, `Status == Approved`, its own `SupplierId` equal to the Invoice's own, and (if a Goods Receipt is linked) it exists, `Status == Received`, its own `PurchaseOrderId` matching, and the Invoice's own `TotalAmount` within a `0.01` tolerance of the Purchase Order's own computed total (`sum(Lines.LineTotal)` - Purchase Order carries no stored header total). Any mismatch, or an unreachable/stale reference, degrades `MatchStatus` to `Variance` - **never blocks Submit**, a flag for the human Approver, not an automatic rejection. No Purchase Order linked at all is `NotMatched` (a legitimate, common standalone-invoice scenario). **Line-level Product/Quantity reconciliation against `PurchaseOrderLine`/`GoodsReceiptLine` is a deliberately deferred future enhancement** - `GoodsReceiptLine` carries no pricing at all (only `PurchaseOrderLine` does), making true line-level matching a materially larger integration than this sprint's own scope.
- **Workflow integration reused entirely unchanged from the Voucher sprint** - no new Workflow-integration code this sprint. `Submit` starts an approval instance via Finance's own **pre-existing** `IWorkflowService`/`HttpWorkflowService` (`documentType = "SupplierInvoiceApproval"`/`"SupplierNoteApproval"`, `targetModule = "Finance.SupplierInvoice"`/`"Finance.SupplierNote"`). **New `SupplierInvoiceWorkflowOutcomeHandler`/`SupplierNoteWorkflowOutcomeHandler`** (both `INotificationHandler<ApprovalOutcomeAnnounced>`, the pre-existing shared notification) are, byte for byte, `VoucherWorkflowOutcomeHandler`'s own shape - the *only* place `Approve()`/`Reject()` are ever called from; there is no public Approve/Reject API endpoint on either aggregate.
- **New `AccountsPayablePostingService`** - the only place a Supplier Invoice/Note ever creates a real accounting posting: builds `VoucherLineRequest[]`, calls the **pre-existing** `CreateVoucherCommand` (`VoucherType.Journal`, `VoucherNumber = "AP-" + InvoiceNumber` / `"SN-" + NoteNumber`) - satisfying "AP creates accounting vouchers through Finance's own existing services" literally - then the **pre-existing** `VoucherPostingService.PostAsync` directly, posting the new Voucher immediately from `Draft`, **skipping Voucher's own Submit/Workflow-approval step entirely**, since the Invoice's/Note's own approval already authorized it (the same Draft-predecessor path `Voucher.Post` already supports for its own system-generated Reverse). **AP never calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` itself anywhere, and never references `LedgerBalance`** - confirmed via direct grep, zero occurrences under the new `AccountsPayable/` folders in any project.
- **Credit Note reduces the payable; Debit Note increases it - structural mirror images, like a Journal Entry reversal swaps Debit/Credit.** `AccountsPayablePostingService.BuildDebitShapedLines`/`BuildCreditShapedLines` implement the two shapes once, shared by a fresh Invoice posting (Debit-shaped, identical to Debit Note) and Credit Note (Credit-shaped) respectively: Credit Note → Debit `PayableAccountId` (reduces the liability) / Credit each Note Line (reverses the original expense); Debit Note → Debit each Note Line / Credit `PayableAccountId` (increases the liability, identically shaped to a fresh Invoice).
- **`RecordPayment(amount)`** (only from `Approved`) tracks `PaidAmount`/computed `PaymentStatus` (`Unpaid`/`PartiallyPaid`/`Paid`) only - rejects an amount that would exceed `TotalAmount` (`AP_PAYMENT_EXCEEDS_OUTSTANDING`). **Does not create a Payment Voucher or move cash this sprint** - a documented, deliberately deferred Integration Point (Cash/Bank remain Backlog, already flagged as a Voucher-sprint Integration Point too).
- **Aging** (`GetAccountsPayableAgingQuery`/`AccountsPayableAgingReadStore`) - a computed read, one row per Supplier, bucketing every `Approved` Invoice's own net outstanding (`TotalAmount - PaidAmount - approved Credit Notes + approved Debit Notes`) into `Current`/`1-30`/`31-60`/`61-90`/`90+` by `DueDate` vs an as-of date - mirrors Trial Balance's/Journal Register's own "computed read, never stored state" convention; fully paid/adjusted Invoices are excluded.
- **Vendor Statement** (`GetVendorStatementQuery`/`VendorStatementReadStore`) - a computed read for one Supplier over a date range: every `Approved` Invoice/Note in chronological order plus a running balance - mirrors Journal Register's own rows-plus-totals shape.
- **Attachment integration is frontend-only, zero backend dependency** - identical to Voucher's own precedent; the Supplier Invoice/Note detail pages embed the pre-existing, generic `AttachmentPanel.vue` with `entity-type="Finance.SupplierInvoice"`/`"Finance.SupplierNote"`.
- **Company isolation applied identically to every prior Finance feature** - `SupplierInvoiceCompanyGuard`/`SupplierNoteCompanyGuard` on every caller-suppliable-id load path, plus cross-Company `FiscalPeriodId`/`AccountId`/linked-Invoice rejection on every command that accepts one as input.
- **API**: `SupplierInvoicesController` (`POST/GET /api/v1/finance/supplier-invoices`, `GET /{id}`, `POST /{id}/submit`, `POST /{id}/record-payment`, `POST /{id}/cancel`), `SupplierNotesController` (`POST/GET .../supplier-notes`, `GET /{id}`, `POST /{id}/submit`), `AccountsPayableController` (`GET .../accounts-payable/aging`, `GET .../accounts-payable/vendor-statement`). Permissions: 9 new `Finance.SupplierInvoice.Create/Read/Submit/RecordPayment/Cancel`/`Finance.SupplierNote.Create/Read/Submit`/`Finance.AccountsPayable.Read` - no AP-side approve/reject permission, per the Voucher precedent (Workflow's own `Workflow.Approve`/`Workflow.Reject` gate that action).
- **Frontend**: `frontend/src/modules/finance/{supplier-invoices,supplier-notes,accounts-payable}/` - Supplier Invoice list (Type/Status/Payment-Status filters, a dynamic Lines editor) and detail (Submit/Approve/Reject/Record Payment/Cancel actions, an embedded `AttachmentPanel`); Supplier Note list/detail (same Submit/Approve/Reject shape); an Aging report (As-Of-Date picker, per-Supplier bucket table with a Total footer); a Vendor Statement report (Supplier/date-range filters, running-balance table) - all mounted under `/finance/supplier-invoices*`/`/finance/supplier-notes*`/`/finance/accounts-payable/*`, wired into the existing "Finance" nav section.
- **Migration**: `AddAccountsPayable` - adds `SupplierInvoice`/`SupplierInvoiceLine`/`SupplierNote`/`SupplierNoteLine` to the existing `finance` schema (including unique `(CompanyId, InvoiceNumber)`/`(CompanyId, NoteNumber)` indexes); no existing table altered.
- **`docs/standards/module-boundary-standard.md`**'s "Finance Module" section updated: "AP" under Owns now names Supplier Invoice/Supplier Note explicitly; "May Read" gains "Purchase (read-only, via HTTP)" and "Supplier (read-only, via HTTP)". Zero project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Purchase.*`/`ERP.Modules.Supplier.*` anywhere (confirmed via direct grep).

### Security

- A dedicated security review of `CreateSupplierInvoiceCommandHandler`/`SubmitSupplierInvoiceCommandHandler`/`RecordSupplierInvoicePaymentCommandHandler`/`CreateSupplierNoteCommandHandler`/both `WorkflowOutcomeHandler`s/`AccountsPayablePostingService` found **no findings**. Verified directly: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced anywhere under `AccountsPayable/` in any project - the architecture rule "AP never updates General Ledger directly" holds structurally, not just by convention; company-scoping is enforced on every load-by-id path a caller can supply an id to; `SupplierInvoiceWorkflowOutcomeHandler`/`SupplierNoteWorkflowOutcomeHandler`'s own `TargetModule` filters and `WorkflowInstanceId` lookups correctly no-op for any other module's workflow outcome or an unknown/stale instance id, mirroring `PurchaseOrderWorkflowOutcomeHandler`/`VoucherWorkflowOutcomeHandler` exactly; no AP-side approve/reject endpoint exists, closing off any risk of an AP-specific authorization gap on that action.

### Tests

- 24 new Finance unit tests (`SupplierInvoiceTests` - Create guards including minimum Lines/DueDate-≥-InvoiceDate/positive-Amounts, `RecordMatchResult`/Submit/Approve/Reject/Cancel transitions and guards, `RecordPayment` guard and `PaymentStatus` computation; `SupplierNoteTests` - Create/Submit/Approve/Reject transitions and guards, parameterized across both `NoteType`s) and 38 new Finance integration tests (`SupplierInvoiceRepositoryTests` - round-trip persistence, `InvoiceNumber` uniqueness-per-Company, `GetApprovedByCompanyAsync`; `AccountsPayablePermissionTests` - reflection-based, every new permission; `AccountsPayableCompanyGuardTests` - cross-Company isolation for both aggregates; `ThreeWayMatchingServiceTests` - Matched/Variance/NotMatched outcomes against a mocked `IPurchaseDocumentValidationService`; `SupplierInvoicePipelineEndToEndTests` - a real MediatR-container-driven Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Approved pipeline asserting a real, Posted `Voucher`/`JournalEntry`/`LedgerBalance`; a Reject path asserting zero `Voucher` created; `RecordPayment`; a Credit Note pipeline asserting its own reversing Voucher/`LedgerBalance`; `AccountsPayableAgingQueryTests`/`VendorStatementQueryTests` - bucket/running-balance correctness, fully-paid exclusion, empty-result cases).
- One additive fix to the pre-existing `VoucherPipelineEndToEndTests`' own test DI container: publishing the shared `ApprovalOutcomeAnnounced` notification broadcasts to *every* `INotificationHandler<ApprovalOutcomeAnnounced>` in the scanned assembly, now including the two new AP handlers - MediatR must be able to construct all of them even though the Voucher test never exercises AP; each new handler still correctly no-ops on its own `TargetModule` mismatch. Confirmed via a full re-run: zero regressions.
- Measured live via a full `dotnet test ERP.slnx` run: Finance 102/102 unit (was 78) + 130/130 integration (was 92); solution total 2090 tests across 51 test assemblies (2028 → 2090), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2090 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**This closes Phase 7's Accounts Payable feature.** Accounts Receivable, Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "implement ONLY the Accounts Payable feature... Stop after Accounts Payable is fully completed" instruction.**

## Phase 7 — Finance: Accounts Receivable (2026-08-02)

Built per `docs/specifications/usecases/finance/AccountsReceivable.md`, Phase 7's sixth sprint - the structural mirror image of Accounts Payable, on the opposite ledger side. **Architecture: AR owns customer receivables; AR creates accounting vouchers through Finance's own existing services (`CreateVoucherCommand`/`VoucherPostingService`); AR never updates General Ledger directly; Journal Posting remains entirely inside Finance.** Chart of Accounts, General Ledger, Journal, Voucher, and Accounts Payable (Phase 7's first five sprints) are untouched by this one; Sales (Phase 3) is complete and consumed read-only via HTTP.

### Added

- **`CustomerInvoice`** (Company-owned aggregate root, owns `CustomerInvoiceLine[]`, mirrors `SupplierInvoice`'s own shape) - `InvoiceNumber` (unique per Company)/`CustomerId` (validated exists/Active via a new Finance-local `ICustomerValidationService`, mirroring Sales' own identically-shaped port)/`InvoiceRequestId` (nullable)/`ReceivableAccountId` (the AR control Account each Invoice debits, validated posting-allowed/Active)/`FiscalPeriodId` (must be `Open` at Create)/`InvoiceDate`/`DueDate` (must be ≥ `InvoiceDate`, `AR_DUE_DATE_BEFORE_INVOICE_DATE`)/`Status` (`Draft`→`PendingApproval`→`Approved`/`Rejected`, `Draft`/`Rejected`→`Cancelled`)/`MatchStatus` (`NotMatched`/`Matched`/`Variance`)/`WorkflowInstanceId`/`VoucherId` (nullable, set only once `Approved` - the *only* place a Customer Invoice ever touches a balance-affecting object, and even then only by reference)/`ReceivedAmount` (drives a computed `CollectionStatus`, never stored). Unlike `JournalEntry`/`VoucherLine`, a `CustomerInvoiceLine` carries no separate Debit/Credit split - every Line is implicitly the **Credit** (Revenue) side, with the header's own single `ReceivableAccountId` always the **Debit** side - the exact structural mirror of `SupplierInvoiceLine` (Debit lines/Credit `PayableAccountId`), since Receivable is an Asset (normal Debit balance) where Payable is a Liability (normal Credit balance).
- **`CustomerNote`** (Company-owned aggregate root, owns `CustomerNoteLine[]`) - one aggregate with a `NoteType` discriminator (`Credit`/`Debit`), mirroring `SupplierNote`'s/`Voucher`'s own "one aggregate + Type enum" shape. Must reference an `Approved` `CustomerInvoice` (`AR_CUSTOMER_INVOICE_NOT_APPROVED` otherwise); inherits that Invoice's own `ReceivableAccountId` at posting time.
- **Invoice Request Matching, not a three-way match** (`InvoiceRequestMatchingService`, run once at Submit) - compares the Invoice against its linked `InvoiceRequest`, read via a new Finance-local `ISalesDocumentValidationService` (HTTP, mirrors `IPurchaseDocumentValidationService`'s own pattern exactly - Finance never references `ERP.Modules.Sales.*`). Unlike Accounts Payable's own `PurchaseOrder`+`GoodsReceipt` pattern, Sales' own `InvoiceRequest` - discovered already carrying a class-doc comment explicitly naming it *"the source document Finance's future Accounts Receivable will consume"* - is already a purpose-built, single AR source document combining `SalesOrderId`+`ShipmentId`+`CustomerId` at its own `Approved` gate, the direct Sales-side equivalent of Purchase Order's own "Approved = ready to invoice against". `Matched` requires the Invoice Request exists, `Status == Approved`, its own `CustomerId` equal to the Invoice's own, and the Invoice's own `TotalAmount` within a `0.01` tolerance of the Invoice Request's own `RequestedAmount`. Any mismatch, or an unreachable/stale reference, degrades `MatchStatus` to `Variance` - **never blocks Submit**, a flag for the human Approver. No Invoice Request linked at all is `NotMatched` (a legitimate, common standalone-invoice scenario).
- **Workflow integration reused entirely unchanged from the Voucher sprint** - no new Workflow-integration code this sprint. `Submit` starts an approval instance via Finance's own **pre-existing** `IWorkflowService`/`HttpWorkflowService` (`documentType = "CustomerInvoiceApproval"`/`"CustomerNoteApproval"`, `targetModule = "Finance.CustomerInvoice"`/`"Finance.CustomerNote"`). **New `CustomerInvoiceWorkflowOutcomeHandler`/`CustomerNoteWorkflowOutcomeHandler`** (both `INotificationHandler<ApprovalOutcomeAnnounced>`) are, byte for byte, `SupplierInvoiceWorkflowOutcomeHandler`'s own shape - the *only* place `Approve()`/`Reject()` are ever called from; there is no public Approve/Reject API endpoint on either aggregate.
- **New `AccountsReceivablePostingService`** - the only place a Customer Invoice/Note ever creates a real accounting posting: builds `VoucherLineRequest[]` (one Debit line for `ReceivableAccountId` summing `TotalAmount` plus one Credit line per Invoice Line), calls the **pre-existing** `CreateVoucherCommand` (`VoucherType.Journal`, `VoucherNumber = "AR-" + InvoiceNumber` / `"CN-" + NoteNumber`) - satisfying "AR creates accounting vouchers through Finance's own existing services" literally - then the **pre-existing** `VoucherPostingService.PostAsync` directly, posting the new Voucher immediately from `Draft`, **skipping Voucher's own Submit/Workflow-approval step entirely**, since the Invoice's/Note's own approval already authorized it. **AR never calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` itself anywhere, and never references `LedgerBalance`** - confirmed via direct grep, zero occurrences under the new `AccountsReceivable/` folders in any project.
- **Credit Note reduces the receivable; Debit Note increases it - structural mirror images, and themselves the structural mirror image of Accounts Payable's own Credit/Debit Note shapes**, since Receivable (Asset) and Payable (Liability) sit on opposite sides of the normal-balance ledger. `AccountsReceivablePostingService.BuildDebitShapedLines`/`BuildCreditShapedLines` implement the two shapes once, shared by a fresh Invoice posting (Debit-shaped, identical to Debit Note) and Credit Note (Credit-shaped) respectively: Credit Note → Credit `ReceivableAccountId` (reduces the asset) / Debit each Note Line (reverses the original revenue); Debit Note → Debit `ReceivableAccountId` (increases the asset) / Credit each Note Line (adds revenue/correction).
- **`RecordCollection(amount)`** (only from `Approved`) tracks `ReceivedAmount`/computed `CollectionStatus` (`Uncollected`/`PartiallyCollected`/`Collected`) only - rejects an amount that would exceed `TotalAmount` (`AR_COLLECTION_EXCEEDS_OUTSTANDING`). **Does not create a Receipt Voucher or move cash this sprint** - the identical, deliberately deferred scope boundary Accounts Payable's own `RecordPayment` already established (Cash/Bank remain Backlog).
- **Aging** (`GetAccountsReceivableAgingQuery`/`AccountsReceivableAgingReadStore`) - a computed read, one row per Customer, bucketing every `Approved` Invoice's own net outstanding (`TotalAmount - ReceivedAmount - approved Credit Notes + approved Debit Notes`) into `Current`/`1-30`/`31-60`/`61-90`/`90+` by `DueDate` vs an as-of date - mirrors `AccountsPayableAgingReadStore` exactly, on the receivable side; fully collected Invoices are excluded.
- **Customer Statement** (`GetCustomerStatementQuery`/`CustomerStatementReadStore`) - a computed read for one Customer over a date range: every `Approved` Invoice/Note in chronological order plus a running balance - mirrors `VendorStatementReadStore`'s own rows-plus-totals shape exactly.
- **Attachment integration is frontend-only, zero backend dependency** - identical to Voucher's/AP's own precedent; the Customer Invoice/Note detail pages embed the pre-existing, generic `AttachmentPanel.vue` with `entity-type="Finance.CustomerInvoice"`/`"Finance.CustomerNote"`.
- **Company isolation applied identically to every prior Finance feature** - `CustomerInvoiceCompanyGuard`/`CustomerNoteCompanyGuard` on every caller-suppliable-id load path, plus cross-Company `FiscalPeriodId`/`AccountId`/linked-Invoice rejection on every command that accepts one as input.
- **API**: `CustomerInvoicesController` (`POST/GET /api/v1/finance/customer-invoices`, `GET /{id}`, `POST /{id}/submit`, `POST /{id}/record-collection`, `POST /{id}/cancel`), `CustomerNotesController` (`POST/GET .../customer-notes`, `GET /{id}`, `POST /{id}/submit`), `AccountsReceivableController` (`GET .../accounts-receivable/aging`, `GET .../accounts-receivable/customer-statement`). Permissions: 9 new `Finance.CustomerInvoice.Create/Read/Submit/RecordCollection/Cancel`/`Finance.CustomerNote.Create/Read/Submit`/`Finance.AccountsReceivable.Read` - no AR-side approve/reject permission, per the Voucher/AP precedent.
- **Frontend**: `frontend/src/modules/finance/{customer-invoices,customer-notes,accounts-receivable}/` - Customer Invoice list (Status/Collection-Status filters, a dynamic Lines editor) and detail (Submit/Approve/Reject/Record Collection/Cancel actions, an embedded `AttachmentPanel`); Customer Note list/detail (same Submit/Approve/Reject shape); an Aging report (As-Of-Date picker, per-Customer bucket table with a Total footer); a Customer Statement report (Customer/date-range filters, running-balance table) - all mounted under `/finance/customer-invoices*`/`/finance/customer-notes*`/`/finance/accounts-receivable/*`, wired into the existing "Finance" nav section.
- **Migration**: `AddAccountsReceivable` - adds `CustomerInvoice`/`CustomerInvoiceLine`/`CustomerNote`/`CustomerNoteLine` to the existing `finance` schema (including unique `(CompanyId, InvoiceNumber)`/`(CompanyId, NoteNumber)` indexes); no existing table altered.
- **`docs/standards/module-boundary-standard.md`**'s "Finance Module" section updated: "AR" under Owns now names Customer Invoice/Customer Note explicitly; "May Read" gains "Sales (read-only, via HTTP)" and "Customer (read-only, via HTTP)". Zero project reference from `ERP.Modules.Finance.*` to `ERP.Modules.Sales.*`/`ERP.Modules.Customer.*` anywhere (confirmed via direct grep).

### Security

- A dedicated security review of `CreateCustomerInvoiceCommandHandler`/`SubmitCustomerInvoiceCommandHandler`/`RecordCustomerInvoiceCollectionCommandHandler`/`CreateCustomerNoteCommandHandler`/both `WorkflowOutcomeHandler`s/`AccountsReceivablePostingService` found **no findings**. Verified directly: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced anywhere under `AccountsReceivable/` in any project - the architecture rule "AR never updates General Ledger directly" holds structurally, not just by convention; company-scoping is enforced on every load-by-id path a caller can supply an id to; `CustomerInvoiceWorkflowOutcomeHandler`/`CustomerNoteWorkflowOutcomeHandler`'s own `TargetModule` filters and `WorkflowInstanceId` lookups correctly no-op for any other module's workflow outcome or an unknown/stale instance id, mirroring `SupplierInvoiceWorkflowOutcomeHandler`/`SupplierNoteWorkflowOutcomeHandler` exactly; no AR-side approve/reject endpoint exists, closing off any risk of an AR-specific authorization gap on that action.

### Tests

- 24 new Finance unit tests (`CustomerInvoiceTests` - Create guards including minimum Lines/DueDate-≥-InvoiceDate/positive-Amounts, `RecordMatchResult`/Submit/Approve/Reject/Cancel transitions and guards, `RecordCollection` guard and `CollectionStatus` computation; `CustomerNoteTests` - Create/Submit/Approve/Reject transitions and guards, parameterized across both `NoteType`s) and 38 new Finance integration tests (`CustomerInvoiceRepositoryTests` - round-trip persistence, `InvoiceNumber` uniqueness-per-Company, `GetApprovedByCompanyAsync`; `AccountsReceivablePermissionTests` - reflection-based, every new permission; `AccountsReceivableCompanyGuardTests` - cross-Company isolation for both aggregates; `InvoiceRequestMatchingServiceTests` - Matched/Variance/NotMatched outcomes against a mocked `ISalesDocumentValidationService`; `CustomerInvoicePipelineEndToEndTests` - a real MediatR-container-driven Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Approved pipeline asserting a real, Posted `Voucher`/`JournalEntry`/`LedgerBalance`; a Reject path asserting zero `Voucher` created; `RecordCollection`; a Cancel path; a Credit Note pipeline asserting its own reversing Voucher/`LedgerBalance`; `AccountsReceivableAgingQueryTests`/`CustomerStatementQueryTests` - bucket/running-balance correctness, fully-collected exclusion, empty-result cases).
- Two additive fixes to the pre-existing `VoucherPipelineEndToEndTests`'/`SupplierInvoicePipelineEndToEndTests`' own test DI containers: publishing the shared `ApprovalOutcomeAnnounced` notification broadcasts to *every* `INotificationHandler<ApprovalOutcomeAnnounced>` in the scanned assembly, now including the two new AR handlers - MediatR must be able to construct all of them even though those tests never exercise AR; each new handler still correctly no-ops on its own `TargetModule` mismatch. Confirmed via a full re-run: zero regressions.
- Measured live via a full `dotnet test ERP.slnx` run: Finance 126/126 unit (was 102) + 168/168 integration (was 130); solution total 2152 tests across 51 test assemblies (2090 → 2152), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2152 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**This closes Phase 7's Accounts Receivable feature.** Cash, Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "implement ONLY the Accounts Receivable feature... Stop after Accounts Receivable is fully completed" instruction.**

## Phase 7 — Finance: Cash (2026-08-02)

Built per `docs/specifications/usecases/finance/CashManagement.md`, Phase 7's seventh sprint. **Architecture: Cash owns Cash Accounts and Cash Transactions only; Cash creates accounting vouchers through Finance's own existing services (`CreateVoucherCommand`/`VoucherPostingService`); Cash never updates General Ledger directly; Journal Posting remains entirely inside Finance.** Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, and Accounts Receivable (Phase 7's first six sprints) are untouched by this one, and this sprint closes the "Cash/Bank remain Backlog" deferred Integration Point both AP's and AR's own `RecordPayment`/`RecordCollection` specs originally flagged.

### Added

- **`CashAccount`** (Company-owned aggregate root, flat) - `AccountCode` (unique per Company)/`AccountName`/`CashAccountType` (`Cash`/`Bank`/`PettyCash`, immutable)/`LinkedGlAccountId` (a Chart of Accounts `Account.Id`, immutable, validated `IsPostingAllowed`/`Active`/same-Company via the same shape `VoucherLineAccountValidation` already established)/`CurrencyId`/`Custodian` (a plain descriptive string, meaningful only for `PettyCash` - never a foreign key to an Employee record, since no HR module exists yet)/`OpeningBalance`/`Status` (`Active`⇄`Inactive`→`Closed`, mirrors `Account`'s own lifecycle). `EnsurePostingAllowed()` rejects any new Cash Transaction against a non-`Active` account.
- **`CashTransaction`** (Company-owned aggregate root, flat - no owned children) - `TransactionNumber` (unique per Company, caller-supplied)/`CashAccountId`/`TransactionType` (`Receipt`/`Payment`/`TransferOut`/`TransferIn`/`Adjustment`, immutable)/`Amount` (always positive)/`FiscalPeriodId` (must be `Open` at Create)/`CounterpartAccountId` (a Chart of Accounts `Account.Id` - the other side of the eventual Voucher Line)/`CounterpartCashAccountId`/`TransferGroupId` (both populated only for `TransferOut`/`TransferIn`)/`Status` (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed` - identical shape to `VoucherStatus`)/`VoucherId` (nullable, set only once `Posted` - the *only* place a Cash Transaction ever touches a balance-affecting object, and even then only by reference)/`IsIncrease` (implied `true` for `Receipt`/`TransferIn`, `false` for `Payment`/`TransferOut`, caller-supplied for `Adjustment` - the one Type with no inherent direction)/`SignedAmount => IsIncrease ? Amount : -Amount`/`CashReconciliationId` (set once cleared).
- **Manual Receipt/Payment/Adjustment go through Cash's own Submit/Workflow approval, byte-for-byte the same pattern Voucher established** - `Submit` starts a Workflow instance (`documentType = "CashTransactionApproval"`, `targetModule = "Finance.CashTransaction"`) via Finance's own **pre-existing** `IWorkflowService`. **New `CashTransactionWorkflowOutcomeHandler` (`INotificationHandler<ApprovalOutcomeAnnounced>`)** is the only place `Post()`/`Reject()` are called from that path, mirroring `VoucherWorkflowOutcomeHandler` exactly - on final Approval it resolves the Cash Account's own `LinkedGlAccountId`, orders Debit/Credit by the Transaction's own `IsIncrease`, and delegates to a new **`CashPostingService.PostTwoLineVoucherAsync`** (builds a 2-line Voucher, calls the **pre-existing** `CreateVoucherCommand`/`VoucherPostingService.PostAsync` - `VoucherType.Journal`).
- **A Cash Transfer posts immediately through exactly one shared Voucher, skipping Submit/Workflow entirely - a real architecture decision made mid-sprint.** The first design (each side of a Transfer independently Submitted/approved) was found, while writing this sprint's own end-to-end test, to produce **two separate Vouchers** for what must be one atomic movement - breaking the assumption `ReverseCashTransactionCommandHandler` needed (that a Transfer's linked pair shares one `VoucherId` so a single `ReverseVoucherCommand` call can reverse both sides together). Corrected: `CreateCashTransferCommand` creates a linked `TransferOut`/`TransferIn` pair (one `TransferGroupId`), calls `CashPostingService.PostTwoLineVoucherAsync` **once** (`VoucherType.Contra`, Debit Destination's own `LinkedGlAccountId` / Credit Source's own `LinkedGlAccountId`), and Posts **both** Cash Transactions with the **same** `VoucherId` - rationale: a Transfer only ever moves money between this Company's own Cash Accounts, never externally, and a two-sided document has no single natural Workflow approver the way a one-sided Receipt/Payment does.
- **"AP Payment creates Cash Payment, AR Collection creates Cash Receipt"** - `RecordSupplierInvoicePaymentCommand`/`RecordCustomerInvoiceCollectionCommand` each gained a required `CashAccountId`/`PaymentDate`(`CollectionDate`) parameter (an additive signature change, not a rebuild of either feature). After recording `PaidAmount`/`ReceivedAmount` exactly as before, each now calls a new **`CashTransactionAutoPostingService.PostAsync`** - creates a Cash Payment/Receipt Draft (`CounterpartAccountId = SupplierInvoice.PayableAccountId`/`CustomerInvoice.ReceivableAccountId`, `FiscalPeriodId` reused from the Invoice itself, `SourceReferenceType = "Finance.SupplierInvoice"`/`"Finance.CustomerInvoice"`) and Posts it **immediately** via `CashPostingService`, skipping Submit/Workflow entirely - the Invoice's own approval already authorized the payment/collection, the identical reasoning AP's/AR's own Voucher postings already apply to skip Voucher's own approval.
- **Reverse** mirrors `Voucher.CreateReversal` exactly - `CashTransaction.CreateReversal` flips `IsIncrease`, prefixes `TransactionNumber` with `REV-`. `ReverseCashTransactionCommandHandler` reverses the original's own Voucher through the **pre-existing** `ReverseVoucherCommand` (General Ledger's own reversal mechanism, completely unchanged), Posts the reversal directly with the returned reversal `VoucherId`, then `MarkReversed`s the original. **A Transfer's linked pair is reversed together in one call** - if the Transaction being reversed has a `TransferGroupId`, its pair (found via a new `GetTransferPairAsync` repository method) is reversed with the *same* reversal `VoucherId`.
- **New `CashReconciliation`** (Company-owned aggregate root, owns `CashReconciliationLine[]` - header/owned-lines, mirrors `Voucher`/`VoucherLine`'s own shape) - `CashAccountId`/`StatementDate`/`OpeningBalance` (the latest Completed Reconciliation's own `ClearedBalance` for this Cash Account, or the Cash Account's own `OpeningBalance` if none exists yet)/`StatementBalance` (caller-supplied)/`Status` (`Draft`→`Completed`, terminal). `Create` builds one uncleared Line per Posted, not-yet-reconciled Cash Transaction as of the Statement Date; `ToggleLine` flips a Line's own cleared flag (Draft only); `Complete` asserts `ClearedBalance == StatementBalance` within a `0.01` tolerance (the same tolerance Accounts Payable/Receivable's own matching services already use, `CASH_RECONCILIATION_NOT_BALANCED` otherwise), then the Application layer calls `CashTransaction.MarkReconciled` for every cleared Line's own `CashTransactionId` - the one cross-aggregate side effect this feature performs, applied only after `Complete` itself succeeds.
- **New `CashPeriodClosing`** ("Cash Closing", Company-owned, flat) - a readiness-gate-only record, one per `(CashAccountId, FiscalPeriodId)` pair, mirrors `PrepareFiscalYearClosingCommand`'s own pattern exactly - never rolls a balance forward itself. `CloseCashPeriodCommand` requires: no existing closing for that pair; a Completed Cash Reconciliation whose own `StatementDate` already covers the Fiscal Period's own `EndDate`; and no remaining `Draft`/`PendingApproval` Cash Transaction for that Cash Account. Its mere existence is the lock - enforcing it against new Cash Transaction Create is a documented, deliberately deferred future enhancement, the same scope boundary Fiscal Year Closing Preparation already drew for General Ledger.
- **Cash never updates General Ledger directly** - verified via direct grep: zero reference to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `Cash/` folders in any project.
- **Company isolation applied identically to every prior Finance feature** - `CashCompanyGuard` (`EnsureBelongsToCompany`) on every caller-suppliable-id load path for `CashAccount`/`CashTransaction`/`CashReconciliation`/`CashPeriodClosing`.
- **API**: `CashAccountsController` (`POST/GET /api/v1/finance/cash-accounts`, `GET /{id}`, `GET /{id}/balance`, `PUT /{id}`, `POST /{id}/activate|deactivate|close`), `CashTransactionsController` (`POST /api/v1/finance/cash-transactions/receipts|payments|transfers|adjustments`, `GET .../cash-transactions`, `GET /{id}`, `GET .../register`, `POST /{id}/submit`, `POST /{id}/reverse`), `CashReconciliationController` (`POST/GET /api/v1/finance/cash-reconciliations`, `GET /{id}`, `POST /{id}/lines/{cashTransactionId}/toggle`, `POST /{id}/complete`), `CashClosingController` (`POST /api/v1/finance/cash-closings`). Permissions: 15 new `Finance.CashAccount.Create/Read/Update/Activate/Deactivate/Close` (6)/`Finance.CashTransaction.Create/Read/Submit/Reverse` (4)/`Finance.CashReconciliation.Create/Read/Update/Complete` (4)/`Finance.CashClosing.Create` (1) - no Finance-specific approve/reject permission, per the Voucher precedent.
- **Frontend**: `frontend/src/modules/finance/{cash-accounts,cash-transactions,cash-reconciliation}/` - a Cash Account list (Create/Activate/Deactivate/Close) and detail view (with a live Cash Balance query); a Cash Transaction list (one Create dialog covering all four kinds, conditional fields per kind) and detail view (Submit/Approve/Reject/Reverse actions); a Cash Reconciliation page (start a Reconciliation, toggle cleared Lines, Complete, then Close the Cash Period) - all mounted under `/finance/cash-accounts*`/`/finance/cash-transactions*`/`/finance/cash-reconciliation*`, wired into the existing "Finance" nav section.
- **Migration**: `AddCashManagement` - adds `CashAccount`/`CashTransaction`/`CashReconciliation`/`CashReconciliationLine`/`CashPeriodClosing` to the existing `finance` schema (including unique `(CompanyId, AccountCode)`/`(CompanyId, TransactionNumber)`/`(CompanyId, CashAccountId, FiscalPeriodId)` indexes); no existing table altered.

### Security

- A dedicated security review of `CreateCashAccountCommandHandler`/every `CreateCash{Receipt,Payment,Transfer,Adjustment}CommandHandler`/`SubmitCashTransactionCommandHandler`/`ReverseCashTransactionCommandHandler`/`CashTransactionWorkflowOutcomeHandler`/`CashPostingService`/`CashTransactionAutoPostingService` found **no findings**. Verified directly: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced anywhere under `Cash/` in any project - the architecture rule "Cash never updates General Ledger directly" holds structurally, not just by convention; company-scoping is enforced on every load-by-id path a caller can supply an id to; `CashTransactionWorkflowOutcomeHandler`'s own `TargetModule` filter and `WorkflowInstanceId` lookup correctly no-op for any other module's workflow outcome or an unknown/stale instance id, mirroring `VoucherWorkflowOutcomeHandler` exactly.

### Tests

- 41 new Finance unit tests (`CashAccountTests` - Create guards, Activate/Deactivate/Close transitions, `EnsurePostingAllowed`; `CashTransactionTests` - Create guards, `IsIncrease`/`SignedAmount` resolution per Type, Submit/Post/Reject transitions across both Draft- and PendingApproval-predecessor Post paths, `CreateReversal`/`MarkReversed`/`MarkReconciled`; `CashReconciliationTests` - Create/ToggleLine/Complete, balance-tolerance guard; `CashPeriodClosingTests` - Create guards) and 44 new Finance integration tests (`CashAccountRepositoryTests`/`CashTransactionRepositoryTests` - round-trip persistence, uniqueness, `GetUnreconciledPostedAsync`/`HasOpenTransactionsAsync`/`GetTransferPairAsync`; `CashPermissionTests` - reflection-based, every new permission across all four controllers; `CashCompanyGuardTests` - cross-Company isolation; `CashPipelineEndToEndTests` - a real MediatR-container-driven Receipt Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipeline asserting a real, Posted `Voucher`/`JournalEntry`/`LedgerBalance`; a Reject path; a Transfer pipeline asserting one shared Voucher and a joint Reverse of both sides; an Adjustment pipeline; a Reconciliation→Complete pipeline asserting `CashTransaction.CashReconciliationId` is set).
- Additive fixes to the pre-existing `VoucherPipelineEndToEndTests`'/`SupplierInvoicePipelineEndToEndTests`'/`CustomerInvoicePipelineEndToEndTests`' own test DI containers: publishing the shared `ApprovalOutcomeAnnounced` notification broadcasts to *every* `INotificationHandler<ApprovalOutcomeAnnounced>` in the scanned assembly, now including the new `CashTransactionWorkflowOutcomeHandler` - MediatR must be able to construct it even though those tests never exercise Cash; it still correctly no-ops on its own `TargetModule` mismatch. `SupplierInvoicePipelineEndToEndTests`'/`CustomerInvoicePipelineEndToEndTests`' own `RecordPayment`/`RecordCollection` assertions extended to confirm a Posted Cash Payment/Receipt is also created, with the correct `SourceReferenceType`/`SourceReferenceId`. Confirmed via a full re-run: zero regressions.
- Measured live via a full `dotnet test ERP.slnx` run: Finance 167/167 unit (was 126) + 212/212 integration (was 168); solution total 2237 tests across 51 test assemblies (2152 → 2237), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2237 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

**This closes Phase 7's Cash feature.** Bank, Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "Implement ONLY the Cash Management feature... Stop after Cash Management is fully completed" instruction.**

## Phase 7 — Finance: Bank (2026-08-23)

Built per `docs/specifications/usecases/finance/BankManagement.md`, Phase 7's eighth sprint. **Architecture: Bank Management owns Bank Accounts, Bank Transactions, Bank Statements, and Bank Reconciliations only; Bank creates accounting vouchers through Finance's own existing services (`CreateVoucherCommand`/`VoucherPostingService`); Bank never updates General Ledger directly; Journal Posting remains entirely inside Finance.** Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, and Cash (Phase 7's first seven sprints) are untouched by this one. Bank is Cash Management's structural sibling - not a rebuild under a new name: it reuses Cash's exact architecture (flat Account/Transaction aggregates, Submit/Workflow approval for manual entries, immediate one-Voucher posting for Transfers, `Reverse` mirroring `CreateReversal`, a `PeriodClosing` readiness gate) while introducing two capabilities Cash never needed - idempotent CSV Bank Statement Import and statement-driven Bank Reconciliation Matching - and deliberately keeps zero compile-time coupling to `Cash/`.

### Added

- **`BankAccount`** (Company-owned aggregate root, flat) - `AccountCode` (unique per Company)/`AccountName`/`BankName`/`BranchName`/`AccountNumber` (masked `****`+last4 in every list/search DTO - the one new sensitive-data-masking requirement Cash's own `Custodian` string never needed)/`Iban`/`SwiftCode`/`LinkedGlAccountId` (a Chart of Accounts `Account.Id`, immutable, validated the same shape `CashAccountGlValidation` already established)/`CurrencyId`/`OpeningBalance`/`OpeningBalanceDate`/`Status` (`Active`⇄`Inactive`→`Closed`, identical lifecycle to `CashAccount`). `EnsurePostingAllowed()` rejects any new Bank Transaction against a non-`Active` account.
- **`BankTransaction`** (Company-owned aggregate root, flat) - `TransactionNumber` (unique per Company)/`BankAccountId`/`TransactionType` (`Deposit`/`Withdrawal`/`TransferOut`/`TransferIn`/`Fee`/`Interest` - two more than `CashTransactionType`, since bank statements routinely carry bank-initiated Fee/Interest lines Cash never needed to model separately from `Adjustment`)/`Amount`/`CounterpartAccountId`/`Status` (`Draft`→`PendingApproval`→`Posted`/`Rejected`, `Posted`→`Reversed` - identical shape to `CashTransactionStatus`)/`VoucherId` (the only balance-affecting reference ever stored)/`BankStatementLineId` (set only once matched). Unlike Cash's own `Adjustment`, every Bank Transaction Type carries an inherent direction, so `IsIncrease` is never caller-supplied - always resolved from Type.
- **Manual Deposit/Withdrawal/Fee/Interest go through Bank's own Submit/Workflow approval, byte-for-byte the same pattern Cash established** - new `BankTransactionWorkflowOutcomeHandler` (`INotificationHandler<ApprovalOutcomeAnnounced>`, `targetModule = "Finance.BankTransaction"`) mirrors `CashTransactionWorkflowOutcomeHandler` exactly, delegating to a new **`BankPostingService`** (a sibling of `CashPostingService`, not shared code - builds a 2-line Voucher via the pre-existing `CreateVoucherCommand`/`VoucherPostingService.PostAsync`).
- **A Bank Transfer posts immediately through exactly one shared Voucher, skipping Submit/Workflow entirely** - identical rationale and mechanism to Cash Transfer: `CreateBankTransferCommand` creates a linked `TransferOut`/`TransferIn` pair (one `TransferGroupId`), posts once (`VoucherType.Contra`), Posts both sides with the same `VoucherId`.
- **Reverse** mirrors `CashTransaction.CreateReversal` exactly, including joint reversal of a Transfer's linked pair through the pre-existing `ReverseVoucherCommand`.
- **New `BankStatement`** (Company-owned aggregate root, owns `BankStatementLine[]`, immutable/append-only once Imported) - **Bank Statement Import is idempotent by construction, not by soft duplicate warning**: `ImportSourceHash = SHA256(BankAccountId, PeriodStartDate, PeriodEndDate, file bytes)` under a unique `(CompanyId, BankAccountId, ImportSourceHash)` index makes a byte-identical re-upload a no-op returning the existing Statement; each Line's own `LineHash = SHA256(BankAccountId, LineDate, Amount, ExternalReference, Description)` is deduplicated per Bank Account across *every* prior Statement under a `(CompanyId, BankAccountId, LineHash)` unique index, so a bank re-printing an overlapping date range across two statements never double-imports the same real-world Line; a duplicate Line within one file is silently skipped and reported, never a hard import failure.
- **New `BankReconciliation`** (Company-owned aggregate root, owns `BankReconciliationLine[]`) - richer than `CashReconciliation`'s own caller-typed-balance toggle: `Create` **auto-matches** the Statement's own unmatched Lines against this Bank Account's Posted, not-yet-reconciled Bank Transactions (amount + date within a ±3-day tolerance + reference, or a unique amount+date candidate when unambiguous; an ambiguous multi-candidate match is left `Unmatched` rather than guessed). `MatchLine` (manual match, Draft only) lets a Treasury Clerk pair a still-unmatched Line to a specific Bank Transaction by hand. `CreateReconciliationAdjustment` (a Line with no plausible match at all, e.g. a bank fee never separately recorded) creates a real **Posted** Bank Transaction through the same `BankPostingService` used everywhere else - preserving full auditability, never a balance edit with no accounting trail. `Complete` asserts `ClearedBalance == StatementBalance` within the same `0.01` tolerance Cash/AP/AR already use, then `BankTransaction.MarkReconciled` for every matched Line.
- **New `BankPeriodClosing`** ("Bank Closing", Company-owned, flat) - a readiness-gate-only record, one per `(BankAccountId, FiscalPeriodId)` pair, mirrors `CashPeriodClosing`'s own pattern exactly.
- **Bank never updates General Ledger directly** - verified via direct grep: zero code reference to `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `Bank/` folders (only doc-comment mentions explaining the constraint). **Bank also never references any `Cash*` type at compile time** - the two remain sibling aggregates under the same Finance module, not coupled, confirmed via grep.
- **Company isolation applied identically to every prior Finance feature** - `BankCompanyGuard` (`EnsureBelongsToCompany`) on every caller-suppliable-id load path for `BankAccount`/`BankTransaction`/`BankStatement`/`BankReconciliation`/`BankPeriodClosing`.
- **API**: `BankAccountsController` (`POST/GET /api/v1/finance/bank-accounts`, `GET /{id}`, `GET /{id}/balance`, `PUT /{id}`, `POST /{id}/activate|deactivate|close`), `BankTransactionsController` (`POST /api/v1/finance/bank-transactions/deposits|withdrawals|transfers|fees|interest`, `GET .../bank-transactions`, `GET /{id}`, `GET .../register`, `POST /{id}/submit`, `POST /{id}/reverse`), `BankStatementsController` (`POST /api/v1/finance/bank-statements/import` multipart CSV, `GET .../bank-statements`, `GET /{id}`), `BankReconciliationController` (`POST/GET /api/v1/finance/bank-reconciliations`, `GET /{id}`, `POST /{id}/lines/{bankStatementLineId}/match`, `POST /{id}/lines/{bankStatementLineId}/adjust`, `POST /{id}/complete`), `BankClosingController` (`POST /api/v1/finance/bank-closings`). Permissions: 18 new `Finance.BankAccount.Create/Read/Update/Activate/Deactivate/Close` (6)/`Finance.BankTransaction.Create/Read/Submit/Reverse` (4)/`Finance.BankStatement.Import/Read` (2)/`Finance.BankReconciliation.Create/Read/Match/Adjust/Complete` (5)/`Finance.BankClosing.Create` (1) - no separate permission-seed catalog file exists, the reflection-checked `[Authorize(Policy=...)]` attributes are the source of truth, added into the existing `FinancePermissions.cs`.
- **Frontend**: `frontend/src/modules/finance/{bank-accounts,bank-transactions,bank-statements,bank-reconciliation}/` - a Bank Account list (masked Account Number, Create/Activate/Deactivate/Close) and detail view (with a live Bank Balance query); a Bank Transaction list (one Create dialog per kind: Deposit/Withdrawal/Transfer/Fee/Interest) and detail view (Submit/Approve/Reject/Reverse, with an `AttachmentPanel` for `Finance.BankTransaction`); a Bank Statement list (CSV Import) and detail view (with an `AttachmentPanel` for `Finance.BankStatement`); a Bank Reconciliation page (auto-match on Create, Manual Match, Create Adjustment, Complete, then Close the Bank Period) - all mounted under `/finance/bank-accounts*`/`/finance/bank-transactions*`/`/finance/bank-statements*`/`/finance/bank-reconciliation*`, wired into the existing "Finance" nav section.
- **Migration**: `AddBankManagement` - adds `BankAccount`/`BankTransaction`/`BankStatement`/`BankStatementLine`/`BankReconciliation`/`BankReconciliationLine`/`BankPeriodClosing` (7 tables) to the existing `finance` schema (including unique `(CompanyId, AccountCode)`/`(CompanyId, TransactionNumber)`/`(CompanyId, BankAccountId, ImportSourceHash)`/`(CompanyId, BankAccountId, LineHash)`/`(CompanyId, BankAccountId, FiscalPeriodId)` indexes); no existing table altered.

### Security

- A dedicated security review of every new Bank command handler, `BankTransactionWorkflowOutcomeHandler`, `BankPostingService`, and the Bank Statement Import path found **no findings**. Verified directly: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced in code anywhere under `Bank/` in any project - the architecture rule "Bank never updates General Ledger directly" holds structurally; company-scoping is enforced on every load-by-id path a caller can supply an id to; `AccountNumber` is masked in every list/search DTO response, never exposing more than the last 4 digits outside the single-entity detail read gated by `Finance.BankAccount.Read`; `BankStatement` import is idempotent by hash, not by trusting client-supplied dedupe hints, closing the risk of a malicious or buggy retried upload inflating balances via duplicate Bank Transactions.

### Tests

- New Finance unit tests (`BankAccountTests`, `BankTransactionTests`, `BankStatementTests` - hash determinism, `BankReconciliationTests` - auto-match logic (exact match/ambiguous/no-match) and balance-tolerance guard, `BankPeriodClosingTests`) and new Finance integration tests (`BankAccountRepositoryTests`, `BankTransactionRepositoryTests`, `BankStatementImportTests` - asserting a re-import of an identical file is a no-op and an internally-duplicated Line is skipped, `BankReconciliationMatchingTests`, `BankPermissionTests` - reflection-based, mirrors `CashPermissionTests` exactly for every new controller action, `BankCompanyGuardTests`, `BankPipelineEndToEndTests` - a real MediatR-container-driven Deposit Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipeline asserting a real Voucher/JournalEntry/LedgerBalance; a Reject path; a Transfer pipeline asserting one shared Voucher and a joint Reverse; a Fee/Interest pipeline; an Import→Reconcile→Complete pipeline).
- Additive fixes to the pre-existing `CashPipelineEndToEndTests`'/`VoucherPipelineEndToEndTests`'/`SupplierInvoicePipelineEndToEndTests`'/`CustomerInvoicePipelineEndToEndTests`' own test DI containers: publishing the shared `ApprovalOutcomeAnnounced` notification now also constructs the new `BankTransactionWorkflowOutcomeHandler`, which correctly no-ops on its own `TargetModule` mismatch. Confirmed via a full re-run: zero regressions.
- Measured live via a full `dotnet test ERP.slnx` run: Finance 229/229 unit (was 167) + 275/275 integration (was 212); solution total 2362 tests across 51 test assemblies (2237 → 2362), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2362 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- Bank<->Cash Account transfers (both remain same-kind-only transfers).
- OFX/MT940/direct bank-API statement fetch (CSV only this sprint).
- Enforcing `BankPeriodClosing` against new Bank Transaction Create (today a readiness record only, the same documented gap `CashPeriodClosing` already carries).
- Multi-currency Bank Account FX revaluation posting (Exchange Difference remains its own separate, still-future Phase 7 roadmap line).
- Configurable auto-match tolerance (hardcoded ±3 days / exact amount this sprint; a per-Company configuration surface is a documented future enhancement).

**This closes Phase 7's Bank feature.** Budget, Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "Implement ONLY Bank Management... Stop after Bank Management is fully completed" instruction.**

## Phase 7 — Finance: Budget Management (2026-08-27)

Built per `docs/specifications/usecases/finance/BudgetManagement.md`, Phase 7's ninth sprint. **Architecture: Budget owns planning and control data only - `BudgetDefinition`/`BudgetVersion`/`BudgetLine`. Actuals are always derived, read-only, from the pre-existing `LedgerBalance` projection Journal/Voucher already maintain. Budget never writes to General Ledger, Journal, or Voucher, and never creates a Journal Entry** - the same "owns the document, never the balance" boundary Voucher's own spec established for itself relative to Journal/Ledger. Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, and Bank (Phase 7's first eight sprints) are untouched by this one.

### Added

- **`BudgetDefinition`** (Company-owned aggregate root) - the planning header for one Fiscal Year: `Name`/`FiscalYearId` (immutable)/`Scenario` (`Baseline`/`Optimistic`/`Pessimistic`/`Revised` - a classification enum, not a master-data aggregate, mirroring `Account.AccountGroup`'s own precedent for a small fixed vocabulary)/`Status` (`Draft`→`PendingApproval`→`Approved`/`Rejected`; `Approved`→`Frozen`; `Frozen`→`Revising`)/`Description`/`WorkflowInstanceId`/`RejectionReason`. Owns `BudgetVersion[]`.
- **`BudgetVersion`** (owned entity) - `VersionNumber` (monotonic per Definition)/`Status` (`Draft`/`PendingApproval`/`Approved`/`Rejected`/`Frozen`/`Superseded`)/`IsCurrent` (exactly one non-`Superseded` Version current per Definition)/`CreatedFromVersionId` (set on Revision)/`RowVersion` (optimistic concurrency). Every prior Version is retained forever, never deleted, once superseded. Owns `BudgetLine[]`.
- **`BudgetLine`** (owned entity) - `AccountId` (must be posting-allowed/Active in the same Company)/`FiscalPeriodId` (must belong to the Definition's own `FiscalYearId` - `FISCAL_PERIOD_NOT_IN_FISCAL_YEAR`)/`DepartmentId` (nullable, validated via a new `IDepartmentValidationService` port reusing Organization's existing `Department`, Purchase's own pattern)/`CostCenter`/`Project` (both plain nullable strings - **no dedicated Cost Center or Project master-data module exists anywhere in this platform**, confirmed by repository search; Purchase Request's own `CostCenter` header field already set this precedent)/`CurrencyId` (nullable, unset = functional currency, `Account.CurrencyId`'s own convention)/`Amount` (> 0 - `BUDGET_LINE_AMOUNT_MUST_BE_POSITIVE`)/`Category` (`OperatingExpense`/`CapitalExpenditure`/`Revenue`/`Other` - another small fixed-vocabulary enum, not an aggregate).
- **Create** requires an existing, Open `FiscalYear` in the caller's own Company and creates Version 1 as `Draft` with zero lines; lines are added afterward via `AddBudgetLineCommand`/`AllocateLinesCommand` (bulk).
- **Submit starts a real Workflow approval instance, byte-for-byte Voucher's own Submit pattern** - new `BudgetDefinitionWorkflowOutcomeHandler` (`INotificationHandler<ApprovalOutcomeAnnounced>`) is the only place Approve/Reject are ever applied: Approve moves Definition+Version to `Approved`; Reject moves both to `Rejected` with `RejectionReason` set, after which a new Draft Version may be created to retry. **No Finance-side Approve/Reject permission exists** - Workflow's own generic policies are the only approval path, mirroring Voucher exactly.
- **Freeze** (`FreezeBudgetVersionCommand`, `Finance.Budget.Freeze`) moves an `Approved` Version to `Frozen` - no further `BudgetLine` add/change/remove is permitted (`BUDGET_VERSION_IS_FROZEN`). **Revision** (`CreateBudgetRevisionCommand`, `Finance.Budget.Revise`) is Application-layer supersede-and-replay, mirroring RFQ's own Revision mechanism exactly: the source Version is marked `Superseded`/`IsCurrent = false` (retained forever), a new `Draft` Version `VersionNumber + 1` is created with `BudgetLine`s deep-copied from the source and `CreatedFromVersionId` set, ready to edit and resubmit.
- **Budget vs Actual / Utilization / Variance** (`GetBudgetVsActualQuery`/`GetBudgetUtilizationQuery`/`GetBudgetVarianceQuery`) - group a Version's `BudgetLine`s by Account (+ optional Fiscal Period/Department/Category filter) and join each group's summed Amount against `LedgerBalance` rows for the same Account/Fiscal Period/Company via a new `BudgetActualResolver` - Actual is `LedgerBalance`'s own posted net movement, never a second aggregation of raw Journal Entries. Utilization is `Actual / Budget`; Variance is `Actual - Budget` (absolute and %) - both pure projections over the same two numbers, no new persisted state.
- **Budget never updates General Ledger directly** - verified via direct grep: zero code reference to `LedgerBalance.ApplyPosting`/`CreateForFirstTouch`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` anywhere under the new `Budget/` folders (only doc-comment mentions explaining the constraint).
- **Company isolation applied from the start, not retrofitted** - `BudgetDefinitionCompanyGuard.EnsureBelongsToCompany` written into every load-by-id handler from Day 1 (the exact lesson Supplier Quotation's own spec recorded after its own review finding), confirmed by a dedicated cross-company IDOR regression test.
- **API**: `BudgetDefinitionsController` (`POST/GET /api/v1/finance/budget-definitions`, `GET /{id}`, `POST /{id}/lines`, `POST /{id}/lines/allocate`, `POST /{id}/submit`, `POST /{id}/freeze`, `POST /{id}/revise`, `GET /{id}/budget-vs-actual`, `GET /{id}/utilization`, `GET /{id}/variance`). Permissions: 5 new `Finance.Budget.Create/Read/Submit/Freeze/Revise` (no Approve/Reject permission), added into the existing `FinancePermissions.cs`.
- **Frontend**: `frontend/src/modules/finance/budgets/` - a Budget List (search/filter by Fiscal Year/Scenario/Status), Create page, Detail page (current Version/Status, generic Workflow Approve/Reject widget when `PendingApproval`, Submit/Freeze/Revise gated by permission and Status, `AttachmentPanel` for `Finance.BudgetDefinition`, Add-Line dialog and Bulk-Allocate editor, version-history table), and three sibling Budget vs Actual/Utilization/Variance routes (this codebase has no Tab component anywhere - matches how AP Aging/Vendor Statement are already registered as sibling routes; Utilization uses PrimeVue's own `ProgressBar`, since no charting library exists in `package.json`; Department/Currency remain free-text Id inputs, the same precedent `VoucherListView`/`PurchaseRequestCreateView` already set, since no Organization/Currency master-data frontend module exists to source a picker from) - wired into the existing "Finance" nav section.
- **Migration**: `AddBudgetManagement` - adds `BudgetDefinition`/`BudgetVersion`/`BudgetLine` (3 tables) to the existing `finance` schema, including a composite `(DefinitionId, VersionNumber)` index to keep the unbounded superseded-Version history cheap to query; no existing table altered.

### Security

- A dedicated review of every new Budget command handler, `BudgetDefinitionWorkflowOutcomeHandler`, and the Budget vs Actual/Utilization/Variance queries found **no findings**. Verified directly: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced anywhere under `Budget/` in any project; every load-by-id command and query applies `BudgetDefinitionCompanyGuard`; every mutating endpoint is `[Authorize(Policy = FinancePermissions.FinanceBudget*)]`-gated; no Finance-side Approve/Reject permission was introduced beyond what Workflow's own generic policies already provide; `RowVersion` optimistic concurrency prevents a Freeze-vs-AddLine race from silently corrupting a Version.

### Tests

- New Finance unit tests (`BudgetDefinitionTests` - Create/Submit/Approve/Reject/Freeze/Revise lifecycle, fiscal-period-in-fiscal-year guard, frozen-version-immutability guard, amount-must-be-positive guard) and new Finance integration tests (`BudgetDefinitionRepositoryTests`, `BudgetCompanyGuardTests` - the IDOR regression, `BudgetPermissionTests` - reflection-based mirroring `BankPermissionTests`/`CashPermissionTests` exactly, `BudgetPipelineEndToEndTests` - a real MediatR-container-driven Create→AddLine→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Approved pipeline, a Reject-then-retry path, a Freeze→Revise→re-Submit path, `BudgetVsActualQueryTests` - against real `LedgerBalance` fixture data, including the documented Department-filter-narrows-Budget-side-only case and the zero-Actual/zero-Budget edge cases).
- Additive fixes to the pre-existing `AccountsPayablePipelineEndToEndTests`'/`AccountsReceivablePipelineEndToEndTests`'/`BankPipelineEndToEndTests`'/`CashPipelineEndToEndTests`'/`VoucherPipelineEndToEndTests`' own test DI containers: publishing the shared `ApprovalOutcomeAnnounced` notification now also constructs the new `BudgetDefinitionWorkflowOutcomeHandler`. Confirmed via a full re-run: zero regressions.
- **One non-obvious fix worth recording**: Budget is the first Finance aggregate whose owned children (`BudgetVersion`/`BudgetLine`) are added to an *already-persisted* aggregate (every prior Finance owned collection - Voucher's Lines, Journal Entry's Lines - is populated only at Create time). EF Core's default `ValueGeneratedOnAdd` on a client-assigned Guid key caused an appended child to be tracked `Modified` instead of `Added`, emitting a spurious UPDATE against a row never inserted. Fixed with `ValueGeneratedNever()` on both owned entities' `Id` plus a repository `Update` override that leaves an already-tracked aggregate's change tracker alone - the identical class of EF tracking bug the Argon2id sprint's own `UserSession`/`UserRole`/`UserCompany` fix already closed for Identity, now closed for Finance's first aggregate to hit it.
- Measured live via a full `dotnet test ERP.slnx` run: Finance 253/253 unit (was 229) + 321/321 integration (was 275); solution total 2432 tests across 51 test assemblies (2362 → 2432), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2432 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- **Actual-side dimension gap**: `LedgerBalance` carries no Department/Cost Center/Project dimension today, so those filters narrow the Budget side of Budget vs Actual only, not the Actual side - a known limitation, not silently worked around.
- **No FX translation**: `BudgetLine.CurrencyId` is stored and validated, but the comparison queries sum `Amount` without converting to a functional currency - multi-currency Budget vs Actual is out of scope this sprint.
- **Budget-side-driven grouping**: an Account/Period with posted `LedgerBalance` activity but no Budget Line produces no row in Budget vs Actual/Utilization/Variance - documented, not invented as a phantom zero-budget row.
- Cost Center/Project remain free-text fields until a real master-data module for either exists - becomes an additive foreign-key migration then, not a redesign.

**This closes Phase 7's Budget feature.** Fixed Asset, Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "Implement ONLY Budget Management... Stop after Budget Management is fully completed" instruction.**

## Phase 7 — Finance: Fixed Asset Management (2026-08-28)

Built per `docs/specifications/usecases/finance/FixedAssetManagement.md`, Phase 7's tenth sprint. **Architecture: Fixed Asset owns the asset master and its lifecycle only - it never updates General Ledger directly.** Acquisition/Capitalization/Disposal/Retirement accounting is created exclusively through Finance's own pre-existing `CreateVoucherCommand`/`VoucherPostingService` pipeline, the same "owns the document, never the balance" boundary Voucher established and every subsequent Phase 7 sprint (AP, AR, Cash, Bank, Budget) has reused unchanged. Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, Bank, and Budget (Phase 7's first nine sprints) are untouched by this one. Depreciation calculation, Financial Closing, Exchange Difference, Tax Posting, Financial Dashboard, and Financial Reports remain separate, not-started, later Phase 7 sprints per this sprint's own explicit scope boundary.

### Added

- **`AssetCategory`** (Company-owned, flat aggregate) - `CategoryCode` (unique per Company, immutable)/`CategoryName`/`AssetClass` (`Land`/`Building`/`Machinery`/`Vehicle`/`FurnitureAndFixture`/`ComputerAndIT`/`Intangible`/`Other`)/`AssetAccountId` (validated `Active`/`IsPostingAllowed`/`AccountGroup = Asset`)/`AccumulatedDepreciationAccountId`/`DepreciationExpenseAccountId` (both declared-only extension points for the future Depreciation sprint, validated `Active`/`IsPostingAllowed` but not yet read by anything)/`DefaultUsefulLifeMonths` (declared-only)/`Status` (`Active`⇄`Inactive`).
- **`FixedAsset`** (Company-owned, header + three append-only owned history collections) - `AssetNumber` (system-generated via a new `IAssetNumberGenerator`, format `FA-{Year}-{Sequence:D6}`, mirroring RFQ's own Serializable-isolation read-increment-write sequence generator)/`AssetName`/`AssetCategoryId`/`AcquisitionDate`/`AcquisitionCost`/`AdditionalCost`/computed `CapitalizedCost`/`SupplierId`/`SupplierInvoiceId` (loose reference)/`WarehouseLocationId`/`LocationDescription`/`DepartmentId`/`CustodianName` (plain string - no HR/Employee module exists yet, the same documented limitation Cash Management's own `Custodian` field already accepted)/`CurrencyId`/`Status` (`Draft`→`Acquired`→`InService`→`Disposed`/`Retired`; Capitalization is a transition moment, not a separately-persisted status, per the spec)/`WorkflowInstanceId`/`CapitalizationVoucherId`/`DisposalVoucherId`.
- **Lifecycle**: `Create`→`Acquire`→`AddAdditionalCost` (Acquired/InService)→`SubmitForCapitalization` (starts a Workflow approval, `documentType = "Finance.FixedAssetCapitalization"`)→`Capitalize`/`RejectCapitalization` (only ever called by `FixedAssetCapitalizationWorkflowOutcomeHandler`, mirroring `SupplierInvoiceWorkflowOutcomeHandler` exactly)→`Transfer`/`Revalue` (InService only, append `AssetTransferHistory`/`AssetValuationHistory` rows, no accounting impact for Revalue - an explicit, documented scope decision)→`SubmitForDisposal` (`DisposalKind.Sale`/`Retirement`)→`Dispose`/`Retire`/`RejectDisposal` (only ever called by `FixedAssetDisposalWorkflowOutcomeHandler`). Every transition appends an `AssetStatusHistory` row; all three history collections are append-only, never edited or deleted. Terminal-state immutability (`EnsureNotTerminal`) is enforced as the first statement of every mutating Domain method once `Disposed`/`Retired`.
- **`FixedAssetPostingService`** - the only place a Fixed Asset ever creates a real accounting posting: `PostCapitalizationAsync` (Debit `AssetCategory.AssetAccountId` / Credit either the linked `SupplierInvoice`'s own `PayableAccountId` or a caller-staged Offset Account, for `CapitalizedCost`) and `PostDisposalAsync` (Credit the Asset Account for the full `CapitalizedCost`, Debit the Offset Account for proceeds when positive, and Debit/Credit a Gain/Loss Account for the difference - omitted when proceeds equal cost), both via the pre-existing `CreateVoucherCommand`(`VoucherType.Journal`)/`VoucherPostingService.PostAsync`, exactly the shape `AccountsPayablePostingService` already established. **Fixed Asset never calls `CreateJournalEntryCommand`/`PostJournalEntryCommand` or writes to `LedgerBalance`** - verified by direct grep, zero real references anywhere under the new `FixedAssets/` folders (only doc-comment mentions explaining the constraint).
- **Company isolation applied from the start** - `FixedAssetCompanyGuard`/`AssetCategoryCompanyGuard.EnsureBelongsToCompany` invoked in every load-by-id command and query handler, confirmed by a dedicated cross-company IDOR regression test suite.
- **API**: `AssetCategoriesController` (`POST/GET /api/v1/finance/asset-categories`, `GET/PUT /{id}`, `POST /{id}/activate|deactivate`); `FixedAssetsController` (`POST/GET /api/v1/finance/fixed-assets`, `GET/PUT /{id}`, `POST /{id}/acquire|add-additional-cost|submit-capitalization|transfer|revalue|submit-disposal`, `GET /{id}/history`). 13 new permissions (`Finance.AssetCategory.Create/Read/Update/Activate/Deactivate`, `Finance.FixedAsset.Create/Read/Update/Acquire/Capitalize/Transfer/Revalue/Dispose`) added into the existing `FinancePermissions.cs` - no Fixed-Asset-side Approve/Reject permission, Workflow's own generic policies gate that, per the established Voucher/AP/AR/Budget precedent.
- **Frontend**: `frontend/src/modules/finance/asset-categories/` (flat list+Create/Edit dialog+inline Activate/Deactivate, mirroring Chart of Accounts) and `frontend/src/modules/finance/fixed-assets/` (list with Category/Status/Department filters and a Create dialog; detail view with a visual lifecycle indicator, Status-gated action buttons each opening its own dialog, an embedded `AttachmentPanel` for `Finance.FixedAsset`, and a History section rendering all three append-only collections) - mounted under `/finance/asset-categories` and `/finance/fixed-assets*`, wired into the existing "Finance" nav section after Budget.
- **Migration**: `AddFixedAsset` - adds `AssetCategory`/`FixedAsset`/`AssetTransferHistory`/`AssetValuationHistory`/`AssetStatusHistory`/`FixedAssetNumberSequence` (6 tables) to the existing `finance` schema; no existing table altered.

### Security

- A dedicated review of every new command/query handler, the two Workflow outcome handlers, and `FixedAssetPostingService` found **two Low-severity findings, both fixed same-sprint**: (1) `PostCapitalizationAsync` loaded a linked `SupplierInvoice` and trusted its `PayableAccountId` without re-checking `invoice.CompanyId == asset.CompanyId` - fixed by adding the same company check every other cross-aggregate reference in this module already applies; (2) the Disposal Gain/Loss Account was validated for existence/same-Company/`IsPostingAllowed`/`Active` but not restricted to `AccountGroup ∈ {Revenue, Expense}` as the spec's own Preconditions describe - fixed by a new `AssetCategoryAccountValidation.ValidateGainLossAccountAsync` (`FIXED_ASSET_GAIN_LOSS_ACCOUNT_INVALID_GROUP`). No Critical/High findings. Independently re-verified: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced anywhere under `FixedAssets/`; every controller action is `[Authorize(Policy = FinancePermissions.FinanceFixedAsset*/FinanceAssetCategory*)]`-gated; every mutating command implements `IAuditableCommand`; `SubmitForDisposal`/`Transfer` enforce their `InService`-only precondition in the Domain aggregate, not just the frontend.
- **One EF Core tracking bug found by QA and fixed before merge**: the three owned history collections (`AssetTransferHistory`/`AssetValuationHistory`/`AssetStatusHistory`) left their client-generated Guid `Id` at EF's default `ValueGeneratedOnAdd`, causing a row appended to an *already-persisted* `FixedAsset` to be tracked `Modified` instead of `Added` and throw `DbUpdateConcurrencyException` - the identical class of bug Budget Management's own `BudgetVersion`/`BudgetLine` and, before that, Identity's `UserSession`/`UserRole`/`UserCompany` already hit. Fixed with `ValueGeneratedNever()` on all three owned collections' `Id` in `FixedAssetConfiguration.cs`.

### Tests

- New Finance unit tests (`AssetCategoryTests`, `FixedAssetTests` - 95 tests total, including a `[Theory]`/`[MemberData]` terminal-state-immutability sweep across all 13 mutating methods × Disposed/Retired) and new Finance integration tests (`AssetCategoryRepositoryTests`, `FixedAssetRepositoryTests`, `FixedAssetPermissionTests` - reflection-based, mirroring `AccountsPayablePermissionTests`, `FixedAssetCompanyGuardTests` - the IDOR regression, `FixedAssetCapitalizationPipelineEndToEndTests`/`FixedAssetDisposalPipelineEndToEndTests` - real MediatR-container-driven Create→Acquire→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipelines asserting a real Voucher/JournalEntry/LedgerBalance, Rejected-outcome paths, and all three Disposal Gain/Loss cases (proceeds > cost, < cost, = cost) - 54 tests total).
- Additive fixes to six pre-existing pipeline test DI containers (`SupplierInvoicePipelineEndToEndTests`, `CustomerInvoicePipelineEndToEndTests`, `BankIntegrationTestBase`, `BudgetIntegrationTestBase`, `CashPipelineEndToEndTests`, `VoucherPipelineEndToEndTests`) registering the new Fixed Asset repositories/services so MediatR can construct the two new `INotificationHandler<ApprovalOutcomeAnnounced>` handlers when those tests publish the shared notification.
- Measured live via a full `dotnet test ERP.slnx` run: solution total 2581 tests across 51 test assemblies (2432 → 2581, +149), 0 failures, zero regressions anywhere.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2581 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- **Depreciation calculation/schedule/posting** - `AccumulatedDepreciationAccountId`/`DepreciationExpenseAccountId`/`DefaultUsefulLifeMonths` are declared fields only, read by nothing; Disposal's Gain/Loss computation uses full `CapitalizedCost` as book value (no Accumulated Depreciation to net against yet), a documented simplification the future Depreciation sprint must revisit.
- **Revaluation accounting** - `Revalue` records `AssetValuationHistory` only, deliberately posting no Journal Entry/Voucher; the correct Equity/Reserve treatment depends on the not-yet-built Depreciation feature's own net-book-value calculation.
- **No Line-level Purchase Order/Goods Receipt three-way matching** - Fixed Asset links only to a `SupplierInvoiceId` at the header level, unlike AP's own Three-Way Matching.
- **Custodian remains a plain string** until a real HR/Employee module exists - additive nullable-to-real-reference migration then, not a redesign.

**This closes Phase 7's Fixed Asset feature.** Depreciation, Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "Implement ONLY Fixed Asset Management... Stop after Fixed Asset Management is fully completed" instruction.**

## Phase 7 — Finance: Depreciation Management (2026-08-28)

Built per `docs/specifications/usecases/finance/DepreciationManagement.md`, Phase 7's eleventh sprint, immediately following Fixed Asset Management. **Architecture: Depreciation owns the calculation, schedule, and posting-history of an asset's cost consumption only - it never updates General Ledger directly.** Every accounting posting is created exclusively through Finance's own pre-existing `CreateVoucherCommand`/`VoucherPostingService` pipeline, the same boundary every prior Phase 7 sprint has now applied eleven times running. Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, Bank, Budget, and Fixed Asset (Phase 7's first ten sprints) are untouched except for one deliberate, additive integration (see below). Financial Closing, Exchange Difference, Tax Posting, Financial Dashboard, and Financial Reports remain separate, not-started, later Phase 7 sprints.

### Added

- **`DepreciationSchedule`** (Company-owned, header + owned `DepreciationSchedulePeriod[]`) - one Active Schedule per `FixedAsset`, `Method` (`StraightLine`/`DecliningBalance`/`DoubleDecliningBalance`/`UnitsOfProduction`), `DepreciableBase` (snapshotted from the Asset's own `CapitalizedCostAsPosted`), `ResidualValue`, `UsefulLifeMonths`/`DepreciationRate`/`TotalProductionUnits` (method-specific), `DepreciationStartDate`/`DepreciationEndDate`, `Frequency`, `Status` (`Active`→`FullyDepreciated`/`Superseded`/`Suspended`). Computed (never stored) `AccumulatedDepreciation`/`NetBookValue`, re-summed from owned Periods on every read. Time-based Methods generate every Period up front at Create; Units of Production materializes periods as actuals arrive.
- **`DepreciationCalculationService`** - a pure, deterministic, zero-I/O function per Method (Straight-Line, Declining Balance with a capped terminal-period plug so the schedule always terminates exactly at Residual Value, Double Declining Balance at a fixed `2/UsefulLifeYears` rate, Units of Production proportional to actual/total units), rounding `MidpointRounding.AwayFromZero` to 2 decimal places with the final period absorbing any rounding remainder. Hosted in the **Domain** layer, not Application as originally planned - `ERP.Modules.Finance.Domain` has no reference to `Application` in this codebase, and `DepreciationSchedule.Create`'s own period-generation loop must call it directly; documented as a deliberate, narrowly-scoped Domain Service (zero MediatR/EF/repository dependency regardless of host project).
- **`DepreciationRun`** (Company-owned, header + owned `DepreciationRunLine[]`) - `RunNumber` (system-generated, `DEP-{Year}-{Sequence:D6}`, mirroring `IAssetNumberGenerator`), `Scope` (All Eligible / one Asset Category / an explicit Asset list), `Status` (`Draft`(Preview)→`PendingApproval`→`Posted`/`Rejected`→`Reversed`). **Preview** computes eligibility/amounts with zero persistence side effects, safe to call repeatedly; **Post** (only ever via `DepreciationRunWorkflowOutcomeHandler` on a final Workflow Approval) posts **one consolidated multi-Asset Voucher per Run** - one Debit line per distinct Depreciation Expense Account and one Credit line per distinct Accumulated Depreciation Account, summed across every eligible Asset sharing that Account, not one Voucher per Asset.
- **Depreciation Adjustment** is not a fourth aggregate - `CreateDepreciationAdjustmentCommand` appends one new `Scheduled` Period with a caller-supplied amount/reason, then flows through the exact same Run/Post pipeline as any calculated period. **Depreciation Method** is not master data either - a fixed enum plus a read-only `GET .../depreciation-methods` reference endpoint.
- **Reversal** (`ReverseDepreciationPeriodCommand`, hosted under `DepreciationSchedulesController` since it targets a Schedule/Period, not a Run) creates a real accounting reversal through the pre-existing `ReverseVoucherCommand`, marks the Period `Reversed`, and the Schedule's own computed `AccumulatedDepreciation` drops immediately (no separate recompute step, since it is never stored).
- **Fixed Asset Disposal netting - the documented gap Fixed Asset Management's own Risk section flagged, closed this sprint**: `FixedAssetPostingService.PostDisposalAsync` is additively enhanced (4th constructor parameter, a new `IAccumulatedDepreciationQuery` port) to net Accumulated Depreciation out of Disposal book value (`bookValue = CapitalizedCostAsPosted − AccumulatedDepreciation`) and add a third Voucher line removing Accumulated Depreciation from the books alongside the existing Credit-the-Asset-Account line - the standard disposal accounting shape. An Asset never configured for Depreciation queries `0`, falling back to the exact pre-Depreciation-sprint behavior - **fully backward compatible with every already-shipped Fixed Asset Disposal test**, confirmed live. `FixedAssetDisposalWorkflowOutcomeHandler` is additively enhanced to call a new `DepreciationScheduleSuspensionService.SuspendForAssetAsync` immediately after a successful Dispose/Retire, moving that Asset's own Active Schedule to `Suspended` - "Disposed/Retired assets cannot receive normal future depreciation."
- **API**: `DepreciationSchedulesController` (`POST/GET /api/v1/finance/depreciation-schedules`, `GET {id}`, `POST {id}/suspend`, `POST {id}/adjustments`, `POST {id}/periods/{periodId}/reverse`); `DepreciationRunsController` (`POST .../depreciation-runs/preview`, `POST/GET .../depreciation-runs`, `GET {id}`, `POST {id}/submit`); `DepreciationReferenceController` (`GET .../depreciation-methods`, `GET .../fixed-assets/{id}/depreciation-history`). 10 new permissions (`Finance.DepreciationSchedule.Create/Read/Suspend/Adjust`, `Finance.DepreciationRun.Create/Read/Preview/Submit/Reverse`, `Finance.DepreciationMethod.Read`) added into `FinancePermissions.cs`.
- **Frontend**: `frontend/src/modules/finance/depreciation/` - a Methods reference page, Schedule create/detail (Period table with running Accumulated Depreciation/Net Book Value columns, inline Reverse on Posted rows, Suspend action, Add Adjustment dialog), a Run Preview page (dry-run before Submit), Run list/detail (Submit action, per-Asset Line outcomes) - plus a small additive "Depreciation" summary section on the existing `FixedAssetDetailView.vue` linking to the Asset's own Schedule (or a "Create Depreciation Schedule" call-to-action if none exists yet) - mounted under `/finance/depreciation-*`, wired into the existing "Finance" nav section after Fixed Asset.
- **Migration**: `AddDepreciation` - adds `DepreciationSchedule`/`DepreciationSchedulePeriod`/`DepreciationRun`/`DepreciationRunLine`/`DepreciationRunNumberSequence` (5 tables) to the existing `finance` schema; **no `FixedAsset`/`AssetCategory` table altered** - the Disposal-netting enhancement is Application-layer code only.

### Security

- **A Critical bug was found by the sprint's own QA pass and fixed before merge**: `DepreciationRunWorkflowOutcomeHandler.PostRunAsync` originally called `DepreciationPostingService.PostAsync` (creating and Posting a real Voucher) **before** checking whether the targeted `DepreciationSchedulePeriod` was still `Scheduled` - a second independent Run targeting an already-Posted Period could commit a genuine duplicate accounting Voucher before its own idempotency guard exception ever fired (violating Acceptance Criterion 4). Fixed by moving the Period-Status check ahead of any Voucher-line construction or `PostAsync` call, so an already-Posted Period is excluded from that Run's postable set before any Voucher line is even built - re-verified independently by a dedicated security review pass.
- **That same security review found and fixed three further issues before this sprint closed**: (1) the EF configuration's own comment claimed a database-level filtered unique index enforced "no double depreciation," but the actual index (`(DepreciationRunId, Status)`, non-unique, unfiltered) enforced nothing - replaced with a real unique index on `(DepreciationScheduleId, FiscalPeriodId)` filtered to Posted/Adjusted rows (SQL Server honors the filter; SQLite's own EF provider collapses it to an unfiltered unique index, stricter than production, never weaker); (2) Business Rule 4 (closed periods reject postings) was only checked against the Run's own header `FiscalPeriodId`, not each targeted `DepreciationSchedulePeriod`'s own `FiscalPeriodId`, which can differ - fixed by re-checking `FiscalPeriodResolution.RequireOpenAsync` per-Line at Post time, failing only that Line rather than the whole Run; (3) the new `IAccumulatedDepreciationQuery` port queried by `FixedAssetId` alone with no `CompanyId` scoping, departing from this module's own "every repository read scoped by Company" convention (not exploitable via either current call site, but a defense-in-depth gap for any future caller) - fixed by adding a required `companyId` parameter enforced by the query itself.
- **One Critical-adjacent limitation is documented, not fixed, this sprint**: the fix above closes the single-process/single-call double-posting bug, and the new unique index rejects a second Posted/Adjusted row at the database level, but a fully concurrent pair of Runs (two separate `DbContext`/transaction scopes, both reading a Period as `Scheduled` before either commits) could still each independently create and Post their own real Voucher before the unique index rejects the second Period-row update - the second Voucher itself would already be committed with no automatic compensating reversal. Closing this fully requires restructuring the shared Voucher-posting transaction boundary every other Phase 7 posting-through-Voucher sprint (AP, AR, Cash, Bank, Budget, Fixed Asset) already depends on identically - out of proportion for this sprint alone per CLAUDE.md's "do not refactor unrelated completed modules" instruction. See `DepreciationManagement.md`'s own "Known Limitations" section. Related, also documented rather than fixed: `FinanceUnitOfWork` never translates a raw `DbUpdateConcurrencyException` into the existing `ConcurrencyConflictException`/clean-409 path - a pre-existing, module-wide gap, not introduced by this sprint.
- No Critical findings remain open; two Low-severity naming/consistency notes (the Reversal endpoint's permission constant name, and `GetDepreciationHistoryQuery` filtering by Company in-memory rather than at the DB level) were reported and accepted as-is (functionally correct, not a security gap). Independently re-verified: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand` are never referenced anywhere under `Depreciation/`; every controller action is `[Authorize(Policy = FinancePermissions.FinanceDepreciation*)]`-gated; every mutating command implements `IAuditableCommand`; company isolation applied on every caller-suppliable-id load path; the additive Fixed Asset changes introduce no new trust gap in already-verified Fixed Asset authorization.

### Tests

- New Finance unit tests (`DepreciationCalculationServiceTests`, `DepreciationScheduleTests`, `DepreciationRunTests` - 111 tests total, covering every calculation formula, every Create/transition guard and error code, period generation correctness, rounding, and the Status/Reject/Post lifecycle) and new Finance integration tests (`DepreciationScheduleRepositoryTests`, `DepreciationRunRepositoryTests`, `DepreciationPermissionTests` - reflection-based, `DepreciationCompanyGuardTests` - the IDOR regression, `DepreciationRunPipelineEndToEndTests` - real MediatR-container-driven Create Schedule→Preview→Create Run→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Posted pipelines against real Voucher/JournalEntry/LedgerBalance, a Rejected-outcome path, a fully-depreciated-Skip case, and a closed-Fiscal-Period-per-Line case; `DepreciationIdempotencyTests` - the two-independent-Runs-same-Period proof, now asserting the fixed (Skipped-without-double-posting) behavior; `DepreciationReversalTests`; `FixedAssetDisposalDepreciationIntegrationTests` - Disposal netting against real Accumulated Depreciation, byte-identical backward compatibility when no Schedule exists, and Suspend-on-Dispose/Retire wiring - 58 tests total).
- Additive fixes to seven pre-existing shared integration-test DI containers (`FixedAssetIntegrationTestBase`, `BudgetIntegrationTestBase`, `BankIntegrationTestBase`, `VoucherPipelineEndToEndTests`, `CashPipelineEndToEndTests`, `CustomerInvoicePipelineEndToEndTests`, `SupplierInvoicePipelineEndToEndTests`) registering the new Depreciation repositories/services so MediatR can construct both `FixedAssetPostingService`'s new dependency and the new `DepreciationRunWorkflowOutcomeHandler` (itself a fresh `INotificationHandler<ApprovalOutcomeAnnounced>`, broadcast to on every publish across all seven containers) when those pre-existing tests run.
- Measured live via a full `dotnet test ERP.slnx` run: solution total 2750 tests across 51 test assemblies (2581 → 2750, +169), 0 failures, zero regressions anywhere - including every pre-existing Fixed Asset test, confirmed unaffected by the `FixedAssetPostingService`/`FixedAssetDisposalWorkflowOutcomeHandler` constructor changes.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2750 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- Depreciation Method as configurable master data (remains a fixed enum, not an editable aggregate).
- Financial Closing integration, Exchange Difference, Tax Posting, a dedicated Financial Dashboard/Reports page beyond this sprint's own History/Status views, multi-currency depreciation conversion, tax-basis parallel depreciation books.
- The two documented, accepted concurrency limitations under "Security" above (cross-transaction concurrent-Run race; `DbUpdateConcurrencyException` translation) - tracked as platform-wide concerns for a future hardening pass, not swept under the rug.
- **Reversing a non-final Posted period** leaves the Schedule's own history with a visible gap rather than auto-renumbering later periods - a human decides whether a follow-up Adjustment is needed, per the spec's own documented Edge Case.

**This closes Phase 7's Depreciation feature.** Financial Closing, Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "Implement ONLY Depreciation Management... Stop after Depreciation Management is fully completed" instruction.**

## Phase 7 — Finance: Financial Closing (2026-08-28)

Built per `docs/specifications/usecases/finance/FinancialClosing.md`, Phase 7's twelfth sprint, immediately following Depreciation Management. **Architecture: Financial Closing is a control/orchestration capability, never a second accounting engine** - it never creates a Journal Entry, never touches `LedgerBalance`, never calls `CreateVoucherCommand`/`VoucherPostingService`. It orchestrates transitions that already existed (`FiscalYear.CloseFiscalPeriod`/`LockFiscalPeriod`/`ReopenFiscalPeriod`/`PrepareClosing`, `CashPeriodClosing`, `BankPeriodClosing`), adds the one true Year-End "Closed" terminal state General Ledger's own spec explicitly deferred, and closes two real, already-documented gaps: a structured Closing Checklist/Readiness report with Workflow-backed approval and an explicit audit trail (Close/Lock/Reopen were previously direct, ungated Finance Manager actions with no readiness check at all), and `CashPeriodClosing`/`BankPeriodClosing`'s own documented "a future sprint enforcing it against new Cash Transaction Create is a deliberately deferred enhancement." This is the most cross-cutting Finance sprint to date - it additively touches 12 already-shipped Cash/Bank command handlers and extends the already-shipped `FiscalYear` aggregate, while leaving Chart of Accounts, General Ledger, Journal, Voucher, Accounts Payable, Accounts Receivable, Cash, Bank, Budget, Fixed Asset, and Depreciation's own core logic completely untouched.

### Added

- **`PeriodClosing`** (Company-owned, header + owned `ClosingChecklistItem[]`) - one row per *attempt* to Close or Reopen one `FiscalPeriodId` (not a single mutable record - a rejected or reopened attempt remains in history unmutated, and a Period can be legitimately closed/reopened/re-closed more than once). `ClosingType` (`PeriodClose`/`PeriodReopen`), `Status` (`Draft`(readiness computed)→`PendingApproval`→`Approved`/`Rejected`; `Approved`→`Executed`), `Reason`, computed `HasExceptions`. The owned `ClosingChecklistItem[]` is a frozen snapshot computed once at Draft time, never recomputed after `PendingApproval` - an Approver reviews the Checklist as it was at Submit time, the same "point-in-time decision aid, never the sole enforcement mechanism" reasoning this sprint's own instructions require.
- **`YearEndClosing`** (Company-owned, flat) - the structural mirror for `FiscalYearId`, without its own per-item Checklist (Year-End Closing's own readiness is a single derived check: every Period already reached `Closed` via its own `Executed` `PeriodClose`).
- **Closing Checklist** - a fixed, documented enum table (`NoDraftJournalEntries`, `NoDraftOrPendingVouchers`, `NoPendingSupplierInvoices`, `NoPendingCustomerInvoices`, `CashPeriodClosingComplete`, `BankPeriodClosingComplete`, `NoPendingDepreciationRuns`, `NoPendingFixedAssetTransactions`, `ExchangeDifferencePosted`/`TaxPostingComplete`/`RequiredAdjustmentsPosted` always `NotApplicable` this sprint), each checked by `ClosingReadinessService` against an already-shipped Finance sub-feature's own same-module repository - **never an invented, independently-configurable rule engine**, per this sprint's own explicit "do not invent arbitrary blocking rules" instruction. A `Failed` item blocks Submit unless explicitly overridden with a non-empty justification (`PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS`) - the override itself is "Closing Exceptions," a recorded, auditable, never-silent decision.
- **`FiscalYear` additively extended**: a new terminal `FiscalYearStatus.Closed` value (General Ledger's own spec called `PendingClose` "terminal this sprint... a separately-scoped future Financial Closing feature" - this sprint reaches it), plus `CompleteYearEndClosing` (`PendingClose`→`Closed`) and `ReopenYear` (`PendingClose`/`Closed`→`Open`, **does not touch any of its own Periods' Status** - Business Rule 7, a single Year-level Reopen never silently reopens twelve Periods' worth of posting exposure).
- **Cash/Bank Period Closing enforcement - the documented gap this sprint closes**: `CreateCashPayment`/`CreateCashReceipt`/`CreateCashTransfer`/`CreateCashAdjustment`/`ReverseCashTransaction` and their six Bank equivalents (`CreateBankDeposit`/`Withdrawal`/`Transfer`/`Fee`/`Interest`/`ReconciliationAdjustment`, `ReverseBankTransaction`) each gain one additive guard clause, immediately after their pre-existing `FiscalPeriodResolution.RequireOpenAsync` call: reject with `CASH_PERIOD_ALREADY_CLOSED`/`BANK_PERIOD_ALREADY_CLOSED` if a `CashPeriodClosing`/`BankPeriodClosing` row already exists for that specific (Account, Fiscal Period) pair - Cash Management's own spec had explicitly deferred this as "a future sprint enforcing it against new Cash Transaction Create." Transfer variants correctly check **both** accounts.
- **API**: `PeriodClosingsController` (`POST/GET /api/v1/finance/period-closings`, `GET {id}`, `POST {id}/submit-close`, `POST {id}/submit-reopen`, `GET /api/v1/finance/fiscal-periods/{id}/closing-readiness`); `YearEndClosingsController` (same shape for `year-end-closings`/`fiscal-years/{id}/closing-readiness`). 9 new permissions (`Finance.PeriodClosing.Create/Read/Submit/SubmitReopen`, `Finance.YearEndClosing.Create/Read/Submit/SubmitReopen`, `Finance.ClosingReadiness.Read`) - no Finance-side Approve/Reject permission, Workflow's own generic policies gate that, per every prior Phase 7 sprint's precedent.
- **Frontend**: `frontend/src/modules/finance/closing/` - a Closing Dashboard (Period/Year status overview with Start Close/Start Reopen entry points), a Readiness/Checklist preview screen, Period/Year Closing detail views (frozen Checklist, Submit, embedded generic Workflow Approve/Reject widget, Executed outcome), and a Closing History search - plus small additive entry points on the existing Fiscal Year detail page (its own direct Close/Lock/Reopen buttons remain completely untouched, Lock is explicitly out of this sprint's scope) - mounted under `/finance/closing*`, wired into the existing "Finance" nav section after Depreciation.
- **Migrations**: `AddFinancialClosing` (new `PeriodClosing`/`ClosingChecklistItem`/`YearEndClosing` tables, purely additive to the existing `finance` schema - no `FixedAsset`/`AssetCategory`/existing Cash/Bank table altered), `FixDepreciationSchedulePeriodUniqueIndex` (a corrective migration closing an unrelated gap discovered while preparing this sprint's own migration - see Security below), `AddClosingConcurrencyUniqueIndexes` (the real database-level backstop for Business Rule 2/9, see Security below).

### Security

- **A real, pre-existing migration/model drift was found and fixed while preparing this sprint's own migration**: the Depreciation sprint's own security-review fix (a filtered unique index on `DepreciationSchedulePeriod`) had been applied to the EF configuration in code, but no migration was ever generated to actually apply it to the database - the model snapshot had silently drifted ahead of the real migration history, meaning a fresh `dotnet ef database update` would have left the OLD, non-functional index in place despite the code and snapshot claiming otherwise. Fixed with a new, hand-written corrective migration (`FixDepreciationSchedulePeriodUniqueIndex`, a `DropIndex`+`CreateIndex` pair) and verified via a `dotnet ef migrations add` dry run that zero further drift remains anywhere in the Finance module.
- **A second Critical-adjacent concurrency gap was found by this sprint's own QA pass and fixed before merge**: `PERIOD_CLOSING_ALREADY_PENDING`/`YEAR_END_CLOSING_ALREADY_PENDING` (Business Rule 2/9, the sprint's own explicitly-named "critical concurrency requirement") was enforced only by an application-layer pre-check, with no database-level backstop - two concurrent Submit calls could both reach `PendingApproval` for the same Fiscal Period/Year. Fixed with a real filtered unique index (`UX_PeriodClosing_FiscalPeriod_PendingApproval`/`UX_YearEndClosing_FiscalYear_PendingApproval`, filtered to `Status = PendingApproval`) - the identical pattern Depreciation's own security review already applied to `DepreciationSchedulePeriod`. A dedicated test (`Submit_TOCTOU_Should_BeBackstopped_By_DatabaseLevel_UniqueIndex`) proves the second concurrent commit now fails and never durably persists a second `PendingApproval` row.
- **A dedicated security review then found and fixed one further issue**: Reopen (the more sensitive action, per the same reasoning that already makes `FiscalPeriod.Reopen`'s own direct-action permission stricter than Close/Lock) originally shared the exact same permission and Workflow `documentType` as Close, carrying no distinct authorization strength of its own. Fixed by splitting each Submit endpoint into `.../submit-close` and `.../submit-reopen` with distinct permissions (`Finance.PeriodClosing.SubmitReopen`/`Finance.YearEndClosing.SubmitReopen`), a Handler-level `CLOSING_TYPE_ENDPOINT_MISMATCH` guard preventing the endpoint from being spoofed, and a `ClosingType`-varied Workflow `documentType` so Workflow's own approval chain can be configured stricter for Reopen independently of Close.
- **No Critical findings remain open.** One documented, accepted limitation: the new unique indexes are a single-database guarantee (the sprint's own "no inconsistent final state" requirement is fully satisfied - only one row can ever durably reach `PendingApproval`), but `FinanceUnitOfWork` still does not translate the resulting raw `DbUpdateException` into a clean 409 for the losing caller - a pre-existing, module-wide gap already flagged the same way by Depreciation's own sprint, not introduced here. Independently re-verified: `LedgerBalance`/`CreateJournalEntryCommand`/`PostJournalEntryCommand`/`CreateVoucherCommand`/`VoucherPostingService` are never referenced anywhere under `Closing/`; every controller action is permission-gated with no Approve/Reject endpoint of its own; every mutating command implements `IAuditableCommand`; `FiscalYear.ReopenYear` verified in code (not just documentation) to never touch any owned `FiscalPeriod`'s own Status; the additive Cash/Bank changes run strictly after the pre-existing `FiscalPeriodResolution.RequireOpenAsync` check, never replacing it, and are Account-pair-scoped (both accounts checked for Transfers).

### Tests

- New Finance unit tests (`PeriodClosingTests`, `YearEndClosingTests`, plus `CompleteYearEndClosing`/`ReopenYear` cases added to the existing `FiscalYearTests`) and new Finance integration tests (`ClosingIntegrationTestBase`, `PeriodClosingRepositoryTests`, `YearEndClosingRepositoryTests`, `ClosingPermissionTests` - reflection-based, now covering all 9 permission constants and both Submit-endpoint splits, `ClosingCompanyGuardTests` - the IDOR regression, `ClosingReadinessServiceTests` - one Passed/Failed pair per Checklist item type, `PeriodClosingPipelineEndToEndTests`/`YearEndClosingPipelineEndToEndTests` - real MediatR-container-driven Create→Submit→`ApprovalOutcomeAnnounced`(Approved,final)→Executed pipelines for both Close and Reopen, `CashBankPeriodClosingEnforcementTests`, `ClosedPeriodPostingRegressionTests` - the Acceptance Criterion 4 regression proof that every existing Finance posting command still correctly rejects a Closed Period with zero change to any of those commands).
- Additive fixes to nine pre-existing shared integration-test DI containers (the eight already-established Fixed Asset/Depreciation-era containers, plus `CashPipelineEndToEndTests` specifically for `ICashPeriodClosingRepository`) registering the new Closing repositories so MediatR can construct the two new `INotificationHandler<ApprovalOutcomeAnnounced>` handlers (`PeriodClosingWorkflowOutcomeHandler`/`YearEndClosingWorkflowOutcomeHandler`) when those pre-existing tests publish the shared notification.
- Measured live via a full `dotnet test ERP.slnx` run: solution total 2887 tests across 51 test assemblies, 0 failures, zero regressions anywhere - including every pre-existing Cash/Bank/Fixed Asset/Depreciation test, confirmed unaffected by the 12 additive command-handler changes and the `FiscalYear` extension.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2887 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- Exchange Difference, Tax Posting, Financial Dashboard, Financial Reports (each a separate, already-listed future Phase 7 sprint - this sprint's own Checklist marks their corresponding items `NotApplicable` rather than inventing a check ahead of their existence).
- A fully dynamic/configurable Closing Checklist rule engine - the fixed enum table is deliberately the entire scope, per this sprint's own "do not invent arbitrary blocking rules" instruction.
- Automatic period-end balance roll-forward / a "Retained Earnings" year-end net-income-to-equity posting - Financial Closing controls *whether* further postings are accepted, it does not itself generate any accounting entry.
- The single-database-only concurrency guarantee and `FinanceUnitOfWork`'s own un-translated `DbUpdateException` (see Security above) - both documented, accepted, platform-wide concerns, not swept under the rug.

**This closes Phase 7's Financial Closing feature.** Exchange Difference, Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. **Stopping here per this sprint's "Implement ONLY Financial Closing... Stop after Financial Closing is fully completed" instruction.**

## Phase 7 — Finance: Exchange Difference Management (2026-08-29)

Built per `docs/specifications/usecases/finance/ExchangeDifferenceManagement.md`, Phase 7's thirteenth sprint, immediately following Financial Closing, and the last remaining *transactional* Finance capability before Tax posting, the Financial Dashboard and Financial Reports. **Architecture: identical boundary to every prior Phase 7 sprint** - Exchange Difference owns the revaluation document and its approval; Voucher owns the accounting document; Journal owns the accounting entry; Ledger owns the balance. It never creates a Journal Entry, never mutates `LedgerBalance`, and never defines a second Voucher engine - it posts exclusively through the pre-existing `CreateVoucherCommand`/`VoucherPostingService.PostAsync`, and reverses exclusively through the pre-existing `ReverseVoucherCommand`. It defines no exchange-rate master data of its own, consuming the existing Currency module read-only over HTTP for every rate.

### Added

- **`RevaluationRun`** (Company-owned, header + owned `RevaluationResult[]`) - one execution of Foreign Currency Revaluation (Unrealized) or settlement-driven exchange difference recognition (Realized). `DifferenceType`/`FiscalPeriodId`/`RevaluationDate`/`ScopeType` (`AllForeignCurrencyAccounts`/`Currency`/`ExplicitAccounts`/`ExplicitSettlements`) are immutable after Create. `Status` (`Draft`→`PendingApproval`→`Posted`/`Rejected`; `Posted`→`Reversed`) mirrors `DepreciationRun`'s approvable-document shape exactly, including the identical `ScopeAccountIdsCsv` comma-joined-string deviation `DepreciationRun.ScopeAssetIdsCsv` already established.
- **`RevaluationResult`** (owned entity, append-only, immutable once `Posted`) - one row per Account (Unrealized) or per settlement (Realized) the Run's scope touched, including every deliberately `Skipped` candidate with an explicit reason, so the history is a complete record of what was considered, not only what posted. Carries `PreviousRate`/`RevaluationRate`/`CarryingFunctionalAmount`/`RevaluedFunctionalAmount`/`ExchangeDifferenceAmount` so every posting is permanently self-explanatory without re-querying the Currency module.
- **`ExchangeDifferenceCalculationService`** (hosted in Domain - the identical documented deviation `DepreciationCalculationService` already established, since `ERP.Modules.Finance.Domain` has no `ProjectReference` to `ERP.Modules.Finance.Application`) - a pure, deterministic, zero-infrastructure function set: `ConvertToFunctional` (rate must be strictly positive), `ExchangeDifference` (`Revalued − Carrying`, the single formula behind both Unrealized and Realized), `ClassifyOutcome` (Gain/Loss by `AccountGroup`'s natural side, never by sign alone), and `BuildPostingDirection` (an always-balanced four-amount Debit/Credit pair).
- **`RevaluationPreviewService`** - the single shared eligibility-and-calculation scan behind the read-only Preview, the Draft-persisting Create, and the read-only Foreign Currency Balance/Currency Exposure query, so the three views can never disagree. Resolves the "previously-carried" rate deterministically (the last Posted, not-Reversed revaluation's own rate, else the Fiscal Period's opening rate - this platform has no per-posting historical rate, documented in the spec's own "Known Limitations"), memoizes rates per (Currency, Date) so N accounts sharing one currency cost one HTTP round trip, and never defaults a missing rate to 1.0 (`Skipped` with `EXCHANGE_RATE_NOT_AVAILABLE` instead).
- **Realized settlement recognition** - `ExplicitSettlements` scope reads posted Cash/Bank transactions on a `CurrencyId`-bearing Account (via its own `LinkedGlAccountId`), computing the difference between a caller-supplied booking-rate date and the settlement's own date. AP/AR invoices carry no currency in this platform (a finding from reading `AccountsPayable.md`/`AccountsReceivable.md`, not a shortcut - documented in Known Limitations), so this is an explicit, permissioned, audited command rather than an automatic AP/AR event handler.
- **`RevaluationRunWorkflowOutcomeHandler`** - reacts to `ApprovalOutcomeAnnounced` for `TargetModule == "Finance.RevaluationRun"`. On final approval, re-validates every result's eligibility (Account still Active/posting-allowed, that result's own `FiscalPeriodId` still Open, Exchange Gain/Loss Accounts still valid, idempotency key not already claimed) **before** any Voucher is created - the exact ordering the Depreciation sprint's own Critical double-posting bug taught this platform to enforce - marks a non-surviving result `Failed` without aborting the Run, and (if anything survives) builds **one consolidated Voucher for the whole Run** via `ExchangeDifferencePostingService` (net per Account, plus aggregated Exchange Gain/Loss lines) before marking every surviving result `Posted`. A Run with nothing surviving is `Rejected` with a summarizing reason and creates no Voucher.
- **Idempotency - a real database guarantee**: `RevaluationResult.PostedIdempotencyKey` (NULL unless Posted, cleared only by an explicit Reversal) is backed by a filtered unique index, `UX_RevaluationResult_Company_PostedIdempotencyKey` on `(CompanyId, PostedIdempotencyKey) WHERE PostedIdempotencyKey IS NOT NULL` - at most one Posted, not-Reversed result per (Company, Account, Fiscal Period) for Unrealized, and per (Company, settlement reference) for Realized. The single-column key design is deliberate: it degrades correctly on SQLite (which silently drops `HasFilter` but treats NULLs as distinct) instead of colliding, unlike a composite `(AccountId, FiscalPeriodId)` index would.
- **Reversal** - `Posted`→`Reversed` sends the pre-existing `ReverseVoucherCommand` (a **new** reversing Voucher, never a delete or edit) and clears every result's `PostedIdempotencyKey` so the period legitimately becomes revaluable again, while `Outcome` stays `Posted` and every computed amount is preserved verbatim - the reversal is recorded alongside the original history row, never in place of it.
- **API**: `RevaluationRunsController` (`POST /api/v1/finance/revaluation-runs/preview`, `POST /revaluation-runs`, `GET /revaluation-runs` (paged history, filter by status/period/differenceType), `GET /revaluation-runs/{id}`, `POST /revaluation-runs/{id}/submit`, `POST /revaluation-runs/{id}/reverse`, `GET /revaluation-status`, `GET /foreign-currency-balances`, `GET /exchange-gain-loss`). No update, delete, approve or reject endpoint anywhere - Workflow's own generic endpoints are the only path to Posted/Rejected, per every prior Phase 7 sprint's precedent. 7 new permissions (`Finance.RevaluationRun.Preview/Create/Read/Submit/Reverse`, `Finance.ForeignCurrencyBalance.Read`, `Finance.ExchangeGainLoss.Read`) - Reverse is deliberately a separate, stricter permission from Submit, the same lesson Financial Closing's own security review already applied.
- **`HttpExchangeRateService`** - the Finance-local `IExchangeRateService` port, implemented as an HTTP client over the Currency module's already-public `GET /api/v1/master/currencies/{id}/exchange-rate?asOfDate=`, mirroring the existing `HttpCurrencyValidationService` module-boundary pattern exactly - no shared library, no direct repository reference to Currency.
- **Frontend**: `frontend/src/modules/finance/exchange-difference/` - an Exchange Difference Dashboard (gain/loss summary, exposure by currency, links to every other view), a Foreign Currency Balance view (carrying vs revalued, per-account exposure), a Revaluation Preview (scope selection, live preview table, Create Draft action), a Revaluation Run History (paged, filterable) and Detail view (every result row, Submit action, Voucher link), an Exchange Gain/Loss view (realized vs unrealized totals by currency), and a Revaluation Reversal form (reason + posting date, explicit confirmation) - mounted under `/finance/revaluation-runs*`, `/finance/foreign-currency-balances`, `/finance/exchange-gain-loss`, `/finance/exchange-difference`, wired into the existing Finance nav section. Every action is permission-gated component-side, mirroring the real (not assumed) Depreciation/Financial Closing convention of hardcoded English strings and `hasPermission(...)` checks rather than router-meta guards or i18n keys - verified against the actual shipped code before building rather than the literal spec wording.
- **Migration**: `AddExchangeDifference` (new `RevaluationRun`/`RevaluationResult` tables plus the `RevaluationRunNumberSequence`, purely additive to the existing `finance` schema - no existing table altered), verified to include the filtered unique index correctly.

### Security

- A dedicated security review covered company isolation, authorization, the idempotency/double-posting guard ordering, input validation, error-shape leakage, audit coverage, the Currency-module HTTP boundary, concurrency, and the no-direct-GL-mutation rule (Business Rule 5/Acceptance Criterion 10, independently re-verified by grep across all four layers). **No Critical, High, or Medium findings.** One Low informational note - the read-only Preview query has no FluentValidation validator of its own (only Create/Submit/Reverse do) - assessed as not exploitable, since `RevaluationPreviewService` and its downstream repository calls remain strictly Company-scoped regardless of a malformed scope; left as a backlog item rather than fixed same-sprint.
- Reconfirmed independently: Reverse uses a distinct permission from Submit; cross-company access collapses to the same "not found"/"not configured" error shape a same-company caller would never see, so a Company-B caller cannot learn a Company-A Run or Exchange Gain/Loss Account exists; every mutating command implements the shared audit-pipeline marker interface; the Serializable-transaction Run-Number-generation shape mirrors `DepreciationRunNumberGenerator` exactly; `HttpExchangeRateService` never defaults a missing or non-positive rate to 1.0.
- One documented, accepted limitation, identical in kind to every prior Phase 7 posting-through-Voucher sprint: a fully concurrent pair of Runs approved in separate database transactions could each pass their pre-check and each create a Voucher before the unique index rejects the second `SaveChangesAsync` - the final persisted state is never inconsistent, but the losing transaction's Voucher may require manual reversal. Not introduced here, not fixable within one feature's scope (see the spec's own "Known Limitations" #4/#5).

### Tests

- New Finance unit tests (`ExchangeDifferenceCalculationServiceTests` - 41 tests covering conversion, away-from-zero rounding, all 5 `AccountGroup` gain/loss classifications, zero-difference, negative foreign-currency balances, and an always-balanced posting direction; `RevaluationRunTests` - 20 tests covering the full lifecycle including invalid-transition rejection and Reverse clearing idempotency keys) and new Finance integration tests (`RevaluationRunPipelineEndToEndTests` - Preview persists nothing, a full Create→Submit→Approve pipeline posts exactly one Voucher and marks every surviving result Posted, Rejection posts nothing and leaves the period revaluable, Reverse creates a new reversing Voucher and clears idempotency keys; `RevaluationRunGuardTests` - double-posting protection, closed-period rejection, company isolation).
- Additive DI-registration fixes to nine pre-existing shared integration-test containers (Depreciation, Budget, Closing, Cash, Bank, Fixed Assets, Vouchers, Supplier Invoice, Customer Invoice pipelines) so MediatR can construct the new `INotificationHandler<ApprovalOutcomeAnnounced>` handler when those pre-existing tests publish the shared notification - a real regression these pre-existing tests would otherwise have hit, found and fixed before merge.
- Measured live via a full `dotnet test ERP.slnx` run: solution total 2887 → 2955 tests across 51 test assemblies, 0 failures, zero regressions anywhere - including every pre-existing Finance test.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx`: 0 failures across the entire solution (2955 tests, 51 assemblies), all modules green.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- Tax Posting, Financial Dashboard, Financial Reports (each a separate, already-listed future Phase 7 sprint).
- A dual-amount ledger (transaction-currency + functional-amount columns on `JournalEntryLine`/`VoucherLine`/`LedgerBalance`) - the "previously-carried" rate remains a resolved baseline convention rather than a true per-transaction historical rate; a platform-wide restructuring out of proportion for this sprint (Known Limitations #1).
- A Company-level functional currency field, `CurrencyId`/booking rate on AP/AR invoices (automatic realized-FX recognition), a scheduled/automatic period-end revaluation job, and `IReportDataProvider` registration for the Reporting/Dashboard/Import-Export engines - all documented Future Considerations, none built here.
- The single-database-only concurrency guarantee and `FinanceUnitOfWork`'s own un-translated raw exception on the losing caller (see Security above) - both documented, accepted, platform-wide concerns already flagged by Depreciation and Financial Closing, not introduced here.

**This closes Phase 7's Exchange Difference feature.** Tax posting, Financial Dashboard, and Financial Reports all remain for future Phase 7 sprints. Stopping here per this sprint's "do not continue to Tax Posting, Financial Dashboard, or Financial Reports" instruction.

## Phase 7 — Finance: Tax Posting (2026-09-02)

Built per `docs/specifications/usecases/finance/TaxPosting.md`, Phase 7's fourteenth sprint, immediately following Exchange Difference Management. **Architecture: identical boundary to every prior Phase 7 sprint** - Tax Posting owns the tax accounting document; Voucher owns the accounting document; Journal owns the accounting entry; Ledger owns the balance. It never creates a Journal Entry, never mutates `LedgerBalance`, and never defines a second Voucher engine - it posts exclusively through the pre-existing `CreateVoucherCommand`/`VoucherPostingService.PostAsync`, and reverses exclusively through the pre-existing `ReverseVoucherCommand`. It defines no Tax master data of its own, consuming the existing Tax module's `TaxProfile`/`TaxRate`/`GetRateAsOf` read-only over HTTP.

### Added

- **`TaxAccountMapping`** (Company-owned config aggregate) - maps an existing Tax Profile + `TaxDirection` (`Input`/`Output`) to an existing Chart-of-Accounts Account, the GL routing decision Tax master data deliberately does not carry. Unique per (Company, TaxProfile, Direction). Never stores a Code/Name/Rate - not a duplicate of Tax master data.
- **`TaxPosting`** (Company-owned) - one accounting posting per source transaction (a Supplier/Customer Invoice Line, or a Tax Adjustment). `Direction`/`SourceReferenceType`/`SourceReferenceId`/`TaxProfileId`/`TaxRate`/`TaxableAmount`/`TaxAmount`/`TaxAccountId` are all snapshotted at Create time so a historical posting stays reproducible even if the Tax Profile's rate later changes. `Status` (`Draft`→`Posted`/`Skipped`; `Posted`→`Reversed`) mirrors `RevaluationRun`'s own shape. `AdjustmentOfTaxPostingId`/`AdjustmentReason` link an adjustment back to what it adjusts, never mutating the original. `TaxSettlementId` (nullable, set only while Posted) is the eligibility guard against double-settling.
- **`TaxSettlement`** (Company-owned) - the periodic net settlement of accumulated Input Tax against Output Tax for one Tax Profile in one Fiscal Period (e.g. a VAT/GST return), aggregating every still-unclaimed Posted `TaxPosting`. `NetAmount` (Output − Input) posts one consolidated Voucher clearing both accumulated Tax Accounts to zero, netting the difference to a caller-supplied clearing Account. `IncludedTaxPostingIdsCsv` mirrors `RevaluationRun.ScopeAccountIdsCsv`'s own documented comma-joined-string deviation.
- **`TaxPostingCalculationService`** (hosted in Domain - the identical documented deviation `ExchangeDifferenceCalculationService`/`DepreciationCalculationService` already established) - a pure, deterministic, zero-infrastructure function set: `ComputeTaxAmount` (taxable amount × rate%, rounded), `IsExempt` (no Tax Profile, non-positive taxable amount, or a zero resolved rate - never fabricates a zero-amount posting line), and `BuildPostingDirection` (an always-balanced four-amount Debit/Credit pair - Input Tax debits the tax-receivable Account against the source Line's own Account; Output Tax credits the tax-payable Account against it).
- **AP/AR integration - closes a real pre-existing gap, invents no new transaction type**: `SupplierInvoiceLine`/`CustomerInvoiceLine` gained an additive, optional `TaxProfileId` (mirrors `SalesOrderLine`'s own pattern; a Line with none behaves exactly as before this feature). Two new `INotificationHandler<DomainEventNotification<SupplierInvoiceApproved/CustomerInvoiceApproved>>` handlers (`SupplierInvoiceApprovedTaxPostingHandler`/`CustomerInvoiceApprovedTaxPostingHandler`) automatically Post an Input/Output Tax Posting for every taxed Line the moment an Invoice is Approved - `SourceReferenceId` is the Line's own Id (not the Invoice's), so multiple taxed Lines on one Invoice each get an independent, idempotent posting. The contra side is deliberately the Line's own Expense/Revenue Account (reclassifying the tax portion out of that already-posted, tax-inclusive Amount) - never the Invoice's own Payable/Receivable Account.
- **`PostTaxPostingCommand`** - the single entry point turning one source transaction into a Tax Posting: resolves the rate via `ITaxProfileService` (a new Finance-local HTTP port over the Tax module's public API, mirroring Sales' own copy), computes the Tax Amount, and either Posts through `TaxPostingPostingService` or Skips (Exemption) - idempotent, short-circuiting to the already-Posted row for a retried request. `AdjustTaxPostingCommand`/`ReverseTaxPostingCommand` mirror `RevaluationRun`'s own Adjust/Reverse shape. `CreateTaxSettlementCommand`/`SettleTaxSettlementCommand`/`ReverseTaxSettlementCommand` complete the settlement lifecycle.
- **Idempotency - a real database guarantee**: `TaxPosting.PostedIdempotencyKey` (`"{SourceReferenceType}|{SourceReferenceId}"`, NULL unless Posted, cleared only by an explicit Reversal) is backed by a filtered unique index, `UX_TaxPosting_Company_PostedIdempotencyKey` on `(CompanyId, PostedIdempotencyKey) WHERE PostedIdempotencyKey IS NOT NULL` - the identical single-column design `UX_RevaluationResult_Company_PostedIdempotencyKey` already established, so the same source transaction can never generate duplicate Tax Postings even under a concurrent race.
- **"Tax Period" is not a new concept** - every Fiscal Period reference here IS the existing Financial Closing `FiscalPeriod`; `GetTaxPeriodStatusQuery` is a thin read over it. Closed periods are rejected via the pre-existing `FiscalPeriodResolution.RequireOpenAsync`, re-checked at both create/adjust and settle time.
- **API**: `TaxAccountMappingsController` (CRUD + activate/deactivate), `TaxPostingsController` (`POST tax-postings/preview`, `POST tax-postings`, `GET tax-postings` (paged history, filter by status/direction/period/source), `GET tax-postings/{id}`, `POST tax-postings/{id}/adjust`, `POST tax-postings/{id}/reverse`, `GET tax-period-status`), `TaxSettlementsController` (`POST tax-settlements/preview`, `POST tax-settlements`, `GET tax-settlements/{id}`, `POST tax-settlements/{id}/settle`, `POST tax-settlements/{id}/reverse`, `GET tax-settlement-status`). 14 new permissions (`Finance.TaxAccountMapping.Create/Read/Update`, `Finance.TaxPosting.Preview/Post/Read/Adjust/Reverse`, `Finance.TaxPeriodStatus.Read`, `Finance.TaxSettlement.Create/Read/Settle/Reverse`) with company-ownership guards surfacing a cross-Company mismatch as 404 (no IDOR), mirroring `RevaluationRunCompanyGuard` exactly.
- **`HttpTaxProfileService`** - the Finance-local `ITaxProfileService` port, an HTTP client over the Tax module's already-public `GET /api/v1/master/tax-profiles/{id}/rate?asOfDate=`, mirroring Sales' own identically-named port and the existing `HttpCurrencyValidationService` module-boundary pattern exactly.
- **Frontend**: `frontend/src/modules/finance/tax-posting/` - a Tax Posting Dashboard (period/settlement status summary, links to every other view), a Tax Posting Preview (calculation form, Post action), a Tax Posting History (paged, filterable, Reverse action), a Tax Adjustment form, a Tax Posting Reversal form, a Tax Period Status view, a Tax Settlement Status view (preview → create → settle), and a Tax Account Mapping management view - mounted under `/finance/tax-posting*`, `/finance/tax-postings*`, `/finance/tax-period-status`, `/finance/tax-settlement-status`, `/finance/tax-account-mappings`. Every action is permission-gated component-side, mirroring the existing Exchange Difference/Depreciation convention exactly.
- **Migration**: `AddTaxPosting` (new `TaxAccountMapping`/`TaxPosting`/`TaxSettlement` tables plus `TaxPostingNumberSequence`/`TaxSettlementNumberSequence`, and the additive nullable `TaxProfileId` column on `SupplierInvoiceLine`/`CustomerInvoiceLine` - no existing table's existing columns altered), verified to include the filtered unique index correctly.

### Security

- Every mutating command implements the shared audit-pipeline marker interface; every by-id load path re-validates company ownership via a guard extension method surfacing a mismatch as `EntityNotFoundException`, never a 403 (no IDOR); every endpoint carries a distinct, granular permission policy; closed-period protection is re-checked at both create/adjust and settle time, never only at Create.
- Idempotency is a real database-level guarantee (filtered unique index), not only an application-layer pre-check - re-verified with a dedicated concurrency test (`TaxPostingGuardTests.ConcurrentPost_ForSameSourceTransaction_Should_NeverDoublePost`).
- One documented, accepted limitation, identical in kind to every prior Phase 7 posting-through-Voucher sprint: `PostTaxPostingCommandHandler` has no Application-layer translated retry on the rare concurrent-duplicate-Post race (the losing `SaveChangesAsync` call surfaces a raw database exception) - the same accepted approach `CreateRevaluationRunCommandHandler` already established; the final persisted state is never inconsistent (the unique index is the real backstop), only the losing caller's error message is unrefined.
- Tax Settlement's clearing-account design (one caller-supplied Account nets the Input-vs-Output difference, rather than two separately configured payable/refundable clearing Accounts) is a reasonable default that has not been reviewed against real-world VAT/GST return presentation requirements - flagged for product sign-off, not a security issue.

### Tests

- New Finance unit tests (`TaxPostingCalculationServiceTests` - 9 tests covering percentage computation, exemption detection, and an always-balanced posting direction for both directions; `TaxPostingTests` - 20 tests covering the full Create/Post/Skip/Reverse/AssignToSettlement lifecycle including invalid-transition rejection; `TaxAccountMappingTests` - 6 tests; `TaxSettlementTests` - 8 tests) and new Finance integration tests (`TaxPostingPipelineEndToEndTests` - Post/Adjust/Reverse/Settle all exercised through the real Voucher/Journal/General Ledger pipeline verifying total Debit == total Credit and correct account routing; `TaxPostingGuardTests` - closed-period rejection, company isolation, missing-Tax-Account-Mapping rejection, and a concurrent-duplicate-Post race; `TaxPostingInvoiceIntegrationTests` - Supplier/Customer Invoice Approval automatically Posts the correct Tax Posting entirely through the domain-event handler wiring, no direct call from AP/AR into Tax Posting).
- Finance module test suite (the only test assemblies this sprint's changes could affect): 618 unit tests (577 pre-existing + 41 new) and 533 integration tests (520 pre-existing + 13 new), all passing, zero regressions - including every pre-existing AP/AR test, confirming the additive `TaxProfileId` Line field is fully backward compatible.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test` (Finance unit + integration test assemblies): 0 failures (1151 tests total).
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- Financial Dashboard, Financial Reports (each a separate, already-listed future Phase 7 sprint).
- A full solution-wide `dotnet test ERP.slnx` run was not executed this sprint (Finance-only changes; only the Finance unit/integration assemblies were re-verified) - unlike the Exchange Difference sprint's own full-solution run, this is a narrower verification scope, documented rather than silently assumed.
- Tax Exemption Certificate management, multi-jurisdiction tax rate stacking, and a Tax Settlement clearing-account split by direction (separate payable vs refundable clearing Accounts) - none requested by this sprint's scope, none built here.

**This closes Phase 7's Tax posting feature.** Financial Dashboard and Financial Reports remain for future Phase 7 sprints. Stopping here per this sprint's "do not continue to Financial Dashboard or Financial Reports" instruction.

## Phase 7 — Finance: Financial Dashboard (2026-09-03)

Built per the Phase 7 sprint scope, immediately following Tax Posting. **Architecture: a read/analytics feature only, built entirely on two pre-existing Phase 3.2 Core platform capabilities** - the generic Dashboard Framework (`src/Modules/Core/Dashboard`: `DashboardDefinition`/`DashboardWidget`, `GetDashboardDataQuery` runtime evaluation) and the generic Reporting Engine (`src/Modules/Core/Reporting`: `IReportDataProvider`/`IReportDataProviderRegistry` plugin seam) - neither was modified. Finance registers eleven new `IReportDataProvider` implementations from its own module; the framework resolves, evaluates, and renders them exactly as it already does for Reporting's own `AuditLogReportDataProvider`. No second dashboard framework, no second reporting engine, and no second accounting engine were created.

### Added

- **Eleven `IReportDataProvider` implementations** (`src/Modules/Finance/ERP.Modules.Finance.Application/Dashboard/Providers/`), ProviderKeys `Finance.CashBalance`, `Finance.BankBalance`, `Finance.AccountsReceivableAging`, `Finance.AccountsPayableAging`, `Finance.IncomeStatementSummary`, `Finance.BudgetVsActual`, `Finance.FixedAssetSummary`, `Finance.ExchangeGainLoss`, `Finance.TaxPosition`, `Finance.ClosingStatus`, `Finance.RecentActivity`. Five (AR/AP Aging, Budget vs Actual, Exchange Gain/Loss, Recent Activity) call an already-authoritative existing Finance query verbatim (`GetAccountsReceivableAgingQuery`/`GetAccountsPayableAgingQuery`/`GetBudgetVsActualQuery`/`GetExchangeGainLossQuery`/`SearchVouchersQuery`) with zero new calculation logic. The remaining six needed a new thin query each, all pure aggregation over already-posted/already-computed data via existing repositories - never re-deriving posting, balance, depreciation, or tax math.
- **`GetIncomeStatementSummaryQuery`** (`LedgerBalances/Queries/GetIncomeStatementSummary/`) - the one genuinely new authoritative Finance capability this sprint adds: a Revenue/Expense (P&L) summary, modeled directly on the pre-existing `GetTrialBalanceQuery` (same `ILedgerBalanceRepository`/`IAccountRepository` join, same Company-scoped `GetByFiscalPeriodAsync` call), grouping already-posted `LedgerBalance.ClosingBalance` rows by `Account.AccountGroup` (`Revenue`/`Expense`) rather than reimplementing any GL logic. Exposed via a new GET endpoint on the existing `LedgerBalancesController`, same route/DTO/`[Authorize]` conventions as Trial Balance.
- **Six company-wide rollup queries** (`Dashboard/Queries/`): `GetCashBalanceSummaryQuery`/`GetBankBalanceSummaryQuery` (sum the existing per-account `GetCashBalanceQuery`/`GetBankBalanceQuery` across every active account), `GetFixedAssetSummaryQuery` (sums Acquisition Cost across active assets, calls the existing `IAccumulatedDepreciationQuery.GetAsOfAsync` per asset for Accumulated Depreciation, computes Net Book Value), `GetBudgetRollupQuery` (sums the existing `GetBudgetVsActualQuery` across active Budget Definitions for a period), `GetTaxPositionSummaryQuery` (sums the existing `GetTaxSettlementStatusQuery` across the company's Tax Profiles, enumerated from the existing `TaxAccountMapping` repository), `GetCurrentFiscalPeriodStatusQuery` (finds the company's currently Open Fiscal Period; deliberately does not also invoke `ClosingReadinessService.RunPeriodChecklistAsync`, whose eleven-repository constructor is disproportionate to a status widget - documented in code as a scoped-down decision, not an oversight).
- **Company isolation**: every provider and every new query resolves Company scope exclusively from `ICurrentUserContext.RequireCompanyId()`, never from the Dashboard/Reporting framework's own `GetDataAsync(Guid tenantId, ...)` parameter (confirmed distinct from Finance's Company concept) and never from a client-suppliable widget parameter - independently verified by a dedicated security review (see Security below).
- **Defense-in-depth permission enforcement**: Finance query handlers have always enforced permissions only at the API controller `[Authorize]` layer, never inside the handler itself. Since these new providers call query handlers directly via MediatR, bypassing controllers, each provider independently re-checks its own correct underlying Finance read permission (`Finance.CashAccount.Read`, `Finance.BankAccount.Read`, `Finance.AccountsReceivable.Read`, `Finance.AccountsPayable.Read`, `Finance.LedgerBalance.Read`, `Finance.Budget.Read`, `Finance.FixedAsset.Read`, `Finance.ExchangeGainLoss.Read`, `Finance.TaxSettlement.Read`, `Finance.FiscalYear.Read`, `Finance.Voucher.Read`) via `ICurrentUserContext.HasPermission`, throwing `UnauthorizedAccessException` before ever dispatching. A new `Finance.Dashboard.Read` permission separately gates the dashboard shell itself (`DashboardDefinition.RequiredPermission`, enforced upstream by the framework's own `GetDashboardDataQueryHandler`) - a user holding only that permission and none of the eleven underlying ones sees every widget fail its own permission check, confirmed by both unit tests and a dedicated security review.
- **Frontend**: `frontend/src/modules/finance/dashboard/` (`api.ts`/`types.ts`/`FinancialDashboardView.vue`), a thin consumer of the unmodified `DashboardRenderer.vue`. On first load, searches for a `"Finance.Overview"` `DashboardDefinition`; if none exists and the user holds the framework's own `Dashboard.Definition.Create`/`Dashboard.Widget.Manage`/`Dashboard.Definition.Activate` permissions, a "Set Up Finance Dashboard" action drives the existing Create/AddWidget/Activate admin commands with eleven pre-defined widget templates (no new backend seeding infrastructure was introduced - this repo has no seeder pattern anywhere, by design, and Dashboard Definitions are Tenant-owned, admin-created data, consistent with everything else in the platform). A "Reconfigure Period" action updates the four period-scoped widgets' `fiscalPeriodId` parameter via the existing `UpdateDashboardWidgetCommand`, since `GetDashboardDataQuery` takes no per-request parameters (period changes are widget-authoring-time, not request-time). Per-widget "View Details" links use a static ProviderKey-to-Finance-route map rather than the framework's own `DrillDownTargetType` (which only supports Report/Dashboard targets, not arbitrary screens) - a presentation-only, documented scope boundary.

### Security

- A dedicated security review found **no Critical or High findings**. Company isolation confirmed clean across all 11 providers and 7 new queries (none resolve scope from a client-suppliable parameter). Defense-in-depth permission checks confirmed present, correct, and load-bearing on every provider (a user with only `Finance.Dashboard.Read` is denied by every widget). The Application-layer literal permission-string duplication this sprint required (`FinancePermissionCodes.cs`, since Application cannot reference the Api project's `FinancePermissions.cs` without violating inward-only dependency flow) was verified character-for-character against the Api layer's constants - no drift found.
- Two Low/Informational notes, neither fixed (not exploitable today, tracked as backlog items): the tax/budget/exchange-difference/income-statement rollup queries pass a client-suppliable `FiscalPeriodId` into downstream repository calls without an explicit up-front Company-ownership guard of their own, relying on every downstream repository's own Company filter (verified to hold in every case checked); and a malformed/missing required widget parameter surfaces as a generic HTTP 500 rather than 400 (the platform's `ExceptionHandlingMiddleware` has no explicit `ArgumentException` mapping) - no stack trace or sensitive data is exposed either way.
- Confirmed strictly read-only: no provider or new query reaches any Command/mutation path.

### Tests

- New Finance unit tests covering `GetIncomeStatementSummaryQuery`, all six rollup queries, and all eleven providers (permission-denied/permission-granted paths, correct `ProviderKey`/`DisplayName`, and an explicit cross-company isolation test per provider category).
- New Finance integration test (`FinanceDashboardProvidersIntegrationTests`) exercising all eleven providers against a real EF Core/MediatR pipeline, including cross-company isolation for Cash/Bank/Recent Activity. (The full `DashboardDefinition`-creation → `AddDashboardWidget` → `GetDashboardDataQuery` pipeline was proven separately by unit-level provider coverage rather than a new cross-module integration test, since pulling the Core Dashboard module's own EF Core/DbContext into Finance's integration test project had no precedent anywhere in this repo and was judged disproportionate to this vertical slice - documented as a scoping decision.)
- Finance module test suite: 688 unit tests (up from Tax Posting's 618) and 538 integration tests (up from 533), all passing, zero regressions.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx` (full solution, all test assemblies): 0 failures - the first full solution-wide regression run since the Exchange Difference sprint, closing the verification-scope gap the Tax Posting sprint had explicitly deferred.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- Financial Reports remains the only not-started Phase 7 Finance feature.
- Multi-currency KPI aggregation: no formal reporting/base-currency concept exists anywhere in this platform yet (Budget vs Actual is itself already documented as "single-currency this sprint"); the new rollup queries sum native amounts and do not invent a currency-conversion mechanism to work around this pre-existing, accepted platform limitation.
- True per-widget drill-down navigation into Finance detail screens (the framework's `DrillDownTargetType` only supports Report/Dashboard targets); implemented as frontend-only presentational navigation instead.
- No frontend automated test coverage was added for `FinancialDashboardView.vue` - this repo has no frontend unit/component test infrastructure anywhere (no vitest config, no `*.spec.ts`/`*.test.ts` files, no test script), a pre-existing repo-wide gap this sprint did not introduce and was not in scope to solve.

**This closes Phase 7's Financial Dashboard feature.** Financial Reports remains for a future Phase 7 sprint. Stopping here per this sprint's "do not implement Financial Reports, Phase 8 CRM, or any other future feature" instruction.

## Phase 7 — Finance: Financial Reports (2026-09-03)

Fourteenth and **final** Phase 7 Finance sprint, closing the one remaining not-started feature Financial Dashboard's own write-up named. **A read/export capability only** - it never creates a Journal Entry, mutates `LedgerBalance`, or invents a second reporting mechanism alongside the pre-existing Core Reporting Engine. See `docs/specifications/usecases/finance/FinancialReports.md` for the full Business Analysis.

### Added

- **Six reports, three genuinely new queries.** Trial Balance, Income Statement Summary, and Journal Register wrap already-authoritative, unmodified queries (`GetTrialBalanceQuery`, `GetIncomeStatementSummaryQuery`, `GetJournalRegisterQuery`). Three new computed reads join the same pattern: `GetBalanceSheetQuery` (Asset/Liability/Equity as-of-Period snapshot, resolving each Account's most recent existing `LedgerBalance.ClosingBalance` at or before the target Period via a new shared `FiscalPeriodAsOfResolver`, so a carried-forward balance with no current-Period activity still appears — `TotalAssets == TotalLiabilities + TotalEquity` asserted as a footer, mirroring Trial Balance's own Debit==Credit assertion); `GetCashFlowStatementQuery` (Indirect Method only — starts from Net Income, reused unchanged from `GetIncomeStatementSummaryQuery`, and classifies every Account's own period-over-period `ClosingBalance` movement into Operating/Investing/Financing by a **fixed mapping from the existing, immutable `AccountCategory`** — never an invented rule engine, the same "fixed enum table" precedent Financial Closing's own Closing Checklist established — reconciling the computed net change against every Cash/Bank Account's own actual movement, surfacing a mismatch via an `IsReconciled` flag rather than silently trusting an unreconciled statement); `GetGeneralLedgerDetailQuery` (one Account's own posted-Journal-Entry-Line detail across one Fiscal Period, with a running balance computed in the same normal-balance direction `LedgerBalance.ApplyPosting` uses — the Account Statement report neither Trial Balance nor Journal Register provides today).
- **Architecture refinement caught before implementation**: `ReportDefinition` (Reporting Engine) references a bare `ProviderKey` and is entirely independent of `DashboardWidget` — the same registered `IReportDataProvider` can back both a Dashboard widget and a standalone Report. Income Statement therefore needed **zero new provider code** — it reuses Financial Dashboard's own `IncomeStatementSummaryReportDataProvider` (`Finance.IncomeStatementSummary`) verbatim. Only five new `IReportDataProvider` classes were added (`src/Modules/Finance/ERP.Modules.Finance.Application/Reports/Providers/`): `TrialBalanceReportDataProvider`, `BalanceSheetReportDataProvider`, `CashFlowStatementReportDataProvider`, `GeneralLedgerDetailReportDataProvider`, `JournalRegisterReportDataProvider` — registered into the same shared `IReportDataProviderRegistry` Financial Dashboard's own eleven providers already use.
- **Architecture correction caught during implementation, before frontend code was written**: the generic Reporting Engine admin UI (`ReportDefinitionDetailView.vue`) has no parameter-input capability (`reportExecutionsApi.run(id, {}, 'Csv')` — a hardcoded empty parameter object), so it cannot actually run any of these six reports, every one of which requires at least `fiscalPeriodId`. Financial Reports instead follows the real, already-verified precedent Trial Balance's own frontend already established: dedicated Finance API endpoints plus dedicated Vue views. Three new `GET` endpoints (`/api/v1/finance/balance-sheet`, `/api/v1/finance/cash-flow-statement` on the existing `LedgerBalancesController`; `/api/v1/finance/journal-entries/general-ledger-detail` on the existing `JournalEntriesController` — Journal Register already had a REST endpoint from the Journal sprint, reused unchanged). Frontend: `BalanceSheetView.vue`/`CashFlowStatementView.vue` (`frontend/src/modules/finance/ledger-balances/views/`) and `GeneralLedgerDetailView.vue` (`frontend/src/modules/finance/journal-entries/views/`), each mirroring `TrialBalanceView.vue`'s own exact shape (Fiscal Period `Select` populated from `fiscalYearsApi`, Account `Select` from `accountsApi` where applicable, a `DataTable` render, hardcoded English strings) — this codebase's actual, verified Finance frontend convention. The five new/reused `IReportDataProvider` registrations remain additive for the Reporting Engine's own separate export/scheduling capability (a Finance Manager can still create a `ReportDefinition` for a scheduled monthly PDF Balance Sheet through the existing generic admin UI) — a second, complementary access path, not a replacement.
- One new Domain repository method, `IJournalEntryRepository.GetByFiscalPeriodAsync` (Company+Period-scoped, mirroring `ILedgerBalanceRepository.GetByFiscalPeriodAsync`'s own shape), backing General Ledger Detail's own line lookup without loading a Company's entire Journal Entry history.

### Security Review Correction Applied This Sprint (2026-09-03)

- **An orphaned `Finance.Report.Read` permission was found and removed before merge.** It was initially added to mirror Financial Dashboard's own `Finance.Dashboard.Read` gate, which correctly hangs off `DashboardDefinition.RequiredPermission` (a real field the Dashboard Framework has). Reporting Engine's `ReportDefinition` has **no equivalent permission field at all** — only the generic `Reporting.Execution.Run`/`Reporting.Definition.Read` policies gate that admin surface. The new permission constant was therefore entirely unwired to anything, a dead/misleading permission surface (CLAUDE.md's own "no dead code" Definition-of-Done requirement) rather than a functioning gate. Removed from both `FinancePermissionCodes.cs` (Application) and `FinancePermissions.cs` (Api); no permission surface was lost, since every provider's own defense-in-depth check (`Finance.LedgerBalance.Read`/`Finance.JournalEntry.Read`) plus Reporting Engine's own generic policies were already the complete, correct gate.
- IDOR verified: `GetGeneralLedgerDetailQuery`'s `AccountId` parameter is checked via `EnsureBelongsToCompany` before any data is read (a cross-Company `AccountId` is rejected with `EntityNotFoundException`, never silently returning zero rows); every new query's `FiscalPeriodId` is resolved only among the caller's own Company's Fiscal Periods (`FiscalPeriodAsOfResolver`/`GetByFiscalPeriodAsync`, both Company-scoped at the database level), so a cross-Company Period id fails closed the same way.
- One Low/Informational note, not fixed (the identical, already-accepted gap Financial Dashboard's own security review found): a malformed/missing required parameter surfaces as a generic HTTP 500 via `ArgumentException` rather than 400, since the shared `ExceptionHandlingMiddleware` has no explicit `ArgumentException` mapping — no stack trace or sensitive data is exposed either way; a platform-wide middleware fix is out of proportion to this sprint alone.
- Confirmed strictly read-only: no provider or new query reaches any Command/mutation path; zero references to `CreateJournalEntryCommand`/`PostJournalEntryCommand`/any `LedgerBalance` mutation anywhere under the new `Reports/` folder or the three new queries.

### Tests

- New Finance unit tests: `GetBalanceSheetQueryHandlerTests`, `GetCashFlowStatementQueryHandlerTests` (carry-forward balance, Debit-Asset==Liability+Equity footer, Retained-Earnings/Revenue/Expense exclusion, reconciliation, cross-Company scoping), `GetGeneralLedgerDetailQueryHandlerTests` (synthetic opening row, running-balance-matches-`LedgerBalance.ClosingBalance`, Draft-entry exclusion, cross-Company IDOR), and one test class per new provider (`ProviderKey`/`DisplayName` stability, permission-denied, missing-parameter, happy-path row shape).
- New Finance integration test `GetGeneralLedgerDetailQueryIntegrationTests` against a real EF Core/SQLite pipeline: a real Create→Post pipeline across two Journal Entries proving the report's own computed running balance matches the real, independently-maintained `LedgerBalance.ClosingBalance` for the same Account/Period, plus the Company-isolation IDOR guard.
- Finance module test suite: 714 unit tests (up from Financial Dashboard's 688) and 540 integration tests (up from 538), all passing, zero regressions.

### Build/test results

- `dotnet build ERP.slnx`: 0 errors.
- `dotnet test ERP.slnx` (full solution, all test assemblies): 0 failures.
- `npm run type-check` / `npm run build` (frontend): 0 errors.

### Deferred (documented, out of scope this sprint)

- Cash Flow Statement is Indirect Method only — a Direct Method statement would require a per-transaction cash-flow classification tag on every Cash/Bank-affecting posting command across every Finance sub-feature, a materially larger, cross-cutting change out of proportion to this sprint.
- No comparative/multi-period columns (prior Period, prior Year, Budget-vs-Actual overlay on a statement) — every report is single-Period only this sprint.
- No multi-currency/base-currency conversion — the same pre-existing, platform-wide gap Financial Dashboard's own spec already documented.
- No frontend automated test coverage was added — this repo has no frontend unit/component test infrastructure anywhere, a pre-existing repo-wide gap this sprint did not introduce.

**This closes Phase 7 — Finance in full.** No further not-started Phase 7 Finance features remain.

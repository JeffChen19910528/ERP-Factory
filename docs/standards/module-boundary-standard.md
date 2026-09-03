# Enterprise ERP Module Boundary Standard

Version: 1.0

Priority: Critical

Architecture: Clean Architecture + DDD + Event Driven

---

# Purpose

This document defines ownership boundaries between ERP modules.

No module may violate these boundaries.

This document has higher priority than generated code.

---

# Architecture Rule

Every module owns

Business Rules

Database

Events

Repositories

Application Services

No module owns another module's data.

---

# Allowed Communication

Module

↓

Public API

↓

Application Layer

↓

Domain Event

↓

Message Queue

Direct database access is forbidden.

---

# Forbidden Communication

Sales

↓

Inventory DbContext

Purchase

↓

Finance Repository

Inventory

↓

HR Table

CRM

↓

Sales SQL

Finance

↓

Purchase Aggregate

These are architecture violations.

---

# Core Modules

Identity

Permission

Workflow

Notification

Audit

Localization

Configuration

AI

Attachment

Barcode

RF Device

Reporting

These modules may be referenced by all modules.

Attachment (`src/Modules/Core/Attachment`, added 2026-07-14) provides platform-wide file attachment
metadata/storage/versioning consumed through its public API/DTOs only, never its DbContext directly —
consuming modules pass a plain `EntityType` string (e.g. `"Purchase.Rfq"`) plus their own `EntityId`; no
reference from Attachment back to any consuming module is ever created. See
`src/Modules/Core/Attachment/README.md`.

Barcode (`src/Modules/Core/Barcode`, added 2026-07-20) provides platform-wide barcode template/definition
management plus stateless Generate/Parse/Validate services (GS1, Code128, QR Code, EAN13), consumed through
its public API only, never its DbContext directly — consuming modules pass the same plain `EntityType`
string convention Attachment established. Barcode never validates `EntityType`/`EntityId` against any other
module and has zero cross-module ports in either direction. See `src/Modules/Core/Barcode/README.md`.

RF Device (`src/Modules/Core/RfDevice`, added 2026-07-20) provides platform-wide RF handheld device
registration, session/login tracking, and scan-command intake, consumed through its public API only. It has
exactly **one** permitted cross-module dependency — Barcode Foundation's public `Parse`/`Validate` API (HTTP
only, never a project reference) — to interpret a raw scan; it has zero dependency on every business module
(Inventory, Purchase, Sales, WarehouseManagement, Product, MasterData). RF Device never updates Inventory or
any other module's data directly — a successfully parsed scan only raises a `RfScanCommandDispatched`
domain event for a future subscriber to act on. See `src/Modules/Core/RfDevice/README.md`.

Reporting (`src/Modules/Core/Reporting`, added 2026-07-12 per Phase 3.2) is added to this list retroactively
(architecture health-check, 2026-08-22) to match how it has been consumed in practice since it shipped: it
provides platform-wide report/export execution, consumed by other platform modules through its Application
layer's own existing, validated commands/queries (`IReportDataProvider`, `Export` handlers) dispatched via
the shared in-process MediatR `ISender` — the same reuse pattern this document already documents for
Permission and Audit below. Dashboard (`ReportExecutionHistoryReportDataProvider`) and ImportExport
(`ExportBatchRunner`, `GetErrorReportQuery`) take a direct project reference to
`ERP.Modules.Reporting.Application`/`.Domain` on this basis; Reporting's own `AuditLogReportDataProvider`
does the identical thing one level down against Audit's Application layer. No module reaches into
Reporting's DbContext or repositories directly.

---

# Sales Module

Owns

Quotation

SalesOrder

Shipment (pre-existing public API; corrected 2026-07-23 into this list per the Picking sprint's own
Constraints section - it was already exposed under "Public APIs" but missing from Owns)

ShipmentRequest

InvoiceRequest

SalesReturn

CustomerPrice

SalesPromotion

May Read

Customer

Product

Inventory Availability

Currency

Warehouse

Employee

Workflow

Permission

Never Updates

Inventory

Finance

Warehouse

HR

---

# Purchase Module

Owns

RFQ

PurchaseOrder

Receiving

SupplierQuotation

PurchaseReturn

May Read

Supplier

Product

Warehouse

Currency

Inventory

Workflow

Permission

Never Updates

Finance

Inventory

Sales

HR

---

# Inventory Module

Owns

Inventory

Reservation

Transfer

Adjustment

Lot

Batch

Serial Number

Stock Snapshot

May Read

Sales Order

Purchase Order

Warehouse

Product

Never Updates

Sales

Purchase

Finance

---

# Warehouse Management Module

Owns

Bin

Bin Location (Zone / Aisle / Rack / Shelf, as fields on Bin)

Warehouse Task (Put-away / Picking / Movement / Replenishment / CrossDock)

Put-away (confirmation/exception handling on top of Warehouse Task's own PutAway TaskType)

Picking (Pick List / Pick List Line, on top of Warehouse Task's own Picking TaskType)

Wave (Wave / Wave Line - groups Pick Lists only, never modifies Inventory, no new external dependency)

Cross Dock (Receiving to Staging/Shipping moves, on top of Warehouse Task's own CrossDock TaskType - groups
no Pick Lists, never writes to PickList/PickListLine even when its own DemandReferenceType references one)

May Read

Warehouse

Product

Sales (Shipment - read-only at Pick List Create time, via IShipmentReadService)

May Write (single documented transition only)

Sales (Shipment.ConfirmPicking, via IShipmentPickingService - called only from Picking Completion, never
any other Shipment field)

Never Updates

Inventory

Purchase

Finance

Sales' Shipment fields directly - all access is via IShipmentReadService / IShipmentPickingService, never a
shared repository or DbContext reference

Remarks

Added 2026-07-19 (Bin / Location Management, Phase 6). Ships standalone ahead of its consumers, per the
same "Foundation first" precedent Attachment (Phase 3.5) and Inventory Stock Ledger (Phase 4.5) already
set - Inventory/Purchase do not yet reference Bin; see
`docs/specifications/usecases/warehouse/BinLocationManagement.md`'s "Integration Points" for the deferred
wiring plan.

Extended 2026-07-20 (Warehouse Task, Phase 6) - `WarehouseTask` references `Bin` directly, same module, no
HTTP hop; it never calls Inventory's Posting Service (a Bin-to-Bin move within one Warehouse has no
Warehouse-level On-Hand effect to post, since Inventory's Stock Ledger has no Bin-level granularity yet) -
see `docs/specifications/usecases/warehouse/WarehouseTask.md`'s "Integration Points" for the deferred
wiring plan (Goods Receipt/Stock Transfer auto-creating a Task in a future sprint).

Extended again 2026-07-20 (Put-away, Phase 6) - `PutAwayTask` is a thin companion to an existing `WarehouseTask`
(same-module reference, no HTTP hop). It subscribes to RF Device Foundation's `RfScanCommandDispatched` via
a new shared notification hosted in `ERP.BuildingBlocks.Application.RfDevice` (mirroring
`ERP.BuildingBlocks.Application.Workflow.ApprovalOutcomeAnnounced`'s own placement rationale exactly) -
never a project reference to `ERP.Modules.RfDevice.*`. Put-away Completion never calls Inventory's Posting
Service, for the identical reason Warehouse Task's own Completion doesn't. See
`docs/specifications/usecases/warehouse/PutAway.md`.

Extended again 2026-07-23 (Picking, Phase 6) - `PickList`/`PickListLine` (owned collection) is this module's
first header-and-lines aggregate (vs. `Bin`/`WarehouseTask`/`PutAwayTask`'s flat shape), sourced from Sales'
`Shipment`. This is the module's **first outbound write to another module**: `IShipmentReadService` (Create-time
line derivation) and `IShipmentPickingService` (Completion-time `Shipment.ConfirmPicking`) are new,
Warehouse-owned HTTP ports to Sales' own already-existing public REST endpoints - no shared library, no shared
DbContext, no project reference to `ERP.Modules.Sales.*`. Reuses RF Device Foundation's shared
`RfScanCommandDispatched` notification exactly as Put-away does. Picking Completion never calls Inventory's
Posting Service, for the identical reason Warehouse Task's/Put-away's own Completion doesn't. See
`docs/specifications/usecases/warehouse/Picking.md`.

---

# Finance Module

Owns

General Ledger (Fiscal Year / Fiscal Period, Posting Rule, Journal Entry, Ledger Balance - added 2026-07-27,
General Ledger sprint)

Journal

Voucher

Account (Chart of Accounts - added 2026-07-24)

AR (Customer Invoice, Customer Note [Credit/Debit] - added 2026-08-02, Accounts Receivable sprint)

AP (Supplier Invoice, Supplier Note [Credit/Debit] - added 2026-08-02, Accounts Payable sprint)

Payment

Receipt

Cost Center

Asset Posting

May Read

Project

Purchase (read-only, via HTTP - Purchase Order/Goods Receipt, for Three-Way Matching; added 2026-08-02,
Accounts Payable sprint)

Supplier (read-only, via HTTP - added 2026-08-02, Accounts Payable sprint)

Sales (read-only, via HTTP - Invoice Request, for Invoice Request Matching; added 2026-08-02, Accounts
Receivable sprint)

Customer (read-only, via HTTP - added 2026-08-02, Accounts Receivable sprint)

Never Updates

Sales

Purchase

Inventory

Integration note (corrected 2026-07-27, General Ledger sprint): Finance does NOT call Sales/Purchase/
Inventory directly - it subscribes to Inventory's own shared, mirrored BuildingBlocks-hosted notifications
(`InventoryTransactionPosted`/`InventoryValuePosted`/`InventoryCostAdjusted`), triggering automatic Journal
Entries via Posting Rules. Sales'/Purchase's own eventual financial effects are realized only transitively,
because Inventory itself already raises these events for the stock movements each one causes - neither
Sales nor Purchase gains any dependency on Finance, and Finance gains no dependency on either. Zero project
reference from `ERP.Modules.Finance.*` to `ERP.Modules.Inventory.*`/`ERP.Modules.Purchase.*`/
`ERP.Modules.Sales.*` anywhere (confirmed via direct grep in the General Ledger sprint).

Integration note (added 2026-08-02, Voucher sprint): Voucher integrates with Workflow via a Finance-local
`IWorkflowService`/`HttpWorkflowService` HTTP adapter (own copy, no shared library - mirrors Purchase's/
Sales'/Inventory's own identical pattern) plus the pre-existing, shared `ApprovalOutcomeAnnounced`
notification (`ERP.BuildingBlocks.Application.Workflow`); it integrates with Attachment entirely
frontend-only (`AttachmentPanel.vue`, `entity-type="Finance.Voucher"`), the same pattern every other
attachment-bearing document in this platform already uses. Zero project reference from
`ERP.Modules.Finance.*` to `ERP.Modules.Workflow.*` or `ERP.Modules.Attachment.*` anywhere (confirmed via
direct grep in the Voucher sprint).

Integration note (added 2026-08-02, Accounts Payable sprint): AP reuses Voucher's own pre-existing
`IWorkflowService`/`ApprovalOutcomeAnnounced` integration unchanged (no new Workflow-integration code this
sprint) and reads Purchase Order/Goods Receipt for Three-Way Matching via two new Finance-local HTTP read
ports, `IPurchaseDocumentValidationService`/`ISupplierValidationService` (own copies, mirroring
`ICurrencyValidationService`'s own pattern exactly - never a reference to Purchase's own identically-shaped
ports). **AP never updates General Ledger directly** - it creates accounting vouchers exclusively through
Finance's own existing `CreateVoucherCommand`/`VoucherPostingService`, never calling
`CreateJournalEntryCommand`/`PostJournalEntryCommand` or touching `LedgerBalance` itself (confirmed via
direct grep: zero reference to either anywhere under `AccountsPayable/`). Zero project reference from
`ERP.Modules.Finance.*` to `ERP.Modules.Purchase.*`/`ERP.Modules.Supplier.*` anywhere (confirmed via direct
grep in the Accounts Payable sprint).

Integration note (added 2026-08-02, Accounts Receivable sprint): AR mirrors AP's own integration shape
exactly, on the opposite ledger side. It reuses Voucher's own pre-existing `IWorkflowService`/
`ApprovalOutcomeAnnounced` integration unchanged (no new Workflow-integration code this sprint) and reads
Sales' own `InvoiceRequest` for Invoice Request Matching via a new Finance-local HTTP read port,
`ISalesDocumentValidationService` (mirrors `IPurchaseDocumentValidationService`'s own pattern exactly -
never a reference to Sales' own identically-shaped port); `ICustomerValidationService` is a Finance-local
copy of Sales' own identically-shaped port, mirroring `ISupplierValidationService`. **AR never updates
General Ledger directly** - it creates accounting vouchers exclusively through Finance's own existing
`CreateVoucherCommand`/`VoucherPostingService`, never calling `CreateJournalEntryCommand`/
`PostJournalEntryCommand` or touching `LedgerBalance` itself (confirmed via direct grep: zero reference to
either anywhere under `AccountsReceivable/`). Zero project reference from `ERP.Modules.Finance.*` to
`ERP.Modules.Sales.*`/`ERP.Modules.Customer.*` anywhere (confirmed via direct grep in the Accounts
Receivable sprint).

---

# HR Module

Owns

Employee

Payroll

Attendance

Leave

Training

Performance

Recruitment

May Read

Company

Department

Workflow

Never Updates

Finance

Inventory

Sales

Purchase

---

# CRM Module

Owns

Lead

Opportunity

Activity

Campaign

Visit

Customer Contact

May Read

Customer

Sales

Employee

Never Updates

Sales Order

Inventory

Finance

---

# AI Module

Owns

Prediction

Recommendation

Forecast

Knowledge Base

Semantic Search

LLM Conversation

Never Updates

Business Tables

AI only recommends.

Business modules decide.

---

# Event Rules

Cross-module business changes

must use

Events

Example

SalesOrderApproved

↓

InventoryReserveRequested

↓

InventoryReserved

↓

InvoiceRequested

↓

InvoicePosted

Never

Sales

↓

InventoryRepository.Update()

---

# Data Ownership Matrix

SalesOrder

Owner

Sales

Inventory

Owner

Inventory

PurchaseOrder

Owner

Purchase

Voucher

Owner

Finance

Employee

Owner

HR

Workflow

Owner

Workflow

Notification

Owner

Notification

Audit

Owner

Audit

---

# Public APIs

Sales exposes

Quotation

Order

Shipment

Purchase exposes

PurchaseOrder

Receiving

Inventory exposes

Availability

Reservation

Transfer

Finance exposes

Invoice Status

Payment Status

Voucher Status

---

# Shared Data

Shared

Country

Currency

Language

Tax

Configuration

Permission

Workflow Definition

Never duplicate shared data.

---

# CQRS Boundary

Queries

may read

Public API

Read Model

Commands

never modify another module.

---

# Integration Pattern

Preferred

Domain Event

↓

Message Queue

↓

Subscriber

↓

Application Layer

Never

Controller

↓

DbContext

---

# Aggregate Rule

One Aggregate

One Transaction

Cross Aggregate

↓

Event

Never

Distributed Transaction

---

# AI Generation Rules

Claude Code shall reject

Cross-module SQL

Cross-module Repository

Cross-module DbContext

Cross-module Entity Update

Claude Code shall always prefer

Events

Application Service

Public API

Read Model

No implementation may violate module ownership.
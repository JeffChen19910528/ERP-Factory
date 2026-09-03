# ERP Factory

[English](README.md) | [繁體中文](README.zh-TW.md)

A commercial-grade, modular ERP platform built module-by-module following Clean Architecture + DDD + CQRS. See `CLAUDE.md` for the governing engineering rules, `PROGRESS.md` for current phase/module status, and `CHANGELOG.md` for what's been built so far.

## Repository layout

```
.
├── CLAUDE.md          Engineering constitution — architecture, standards, and workflow rules every change must follow
├── CHANGELOG.md        What's been built, phase by phase
├── PROGRESS.md          Current phase, completed features, and open technical debt
├── ERP.slnx            Solution file (dotnet build ERP.slnx)
├── src/                 All source code
│   ├── Shared/           Cross-module building blocks
│   │   ├── ERP.SharedKernel              Domain primitives (AggregateRoot, Entity, IRepository, exceptions) — referenced by every module's Domain layer, nothing else
│   │   ├── ERP.BuildingBlocks.Application  CQRS pipeline (MediatR behaviors, paging, auditing)
│   │   ├── ERP.BuildingBlocks.Api          API middleware/response envelope
│   │   ├── ERP.BuildingBlocks.Security     Current-user/tenant context, JWT, CORS, rate limiting
│   │   ├── ERP.BuildingBlocks.Persistence  Shared `EfRepository<TAggregate,TId>` EF Core base — every module's repository inherits its trivial Add/Update/Remove/GetByIdAsync instead of reimplementing them
│   │   ├── ERP.BuildingBlocks.Caching
│   │   ├── ERP.BuildingBlocks.Messaging
│   │   └── ERP.BuildingBlocks.Observability
│   ├── Modules/
│   │   ├── Core/           Platform modules: Identity, Permission, Organization, Workflow, Notification, Audit, Attachment, Barcode, RfDevice, RuleEngine, Reporting, Dashboard, ImportExport
│   │   ├── MasterData/     Customer, Supplier, Product, Warehouse, Currency, Tax, PriceList
│   │   ├── Sales/          Quotation, SalesOrder, ShipmentRequest, SalesReturn, Promotion, Commission
│   │   ├── Purchase/       RFQ, SupplierQuotation, PurchaseOrder, GoodsReceipt, PurchaseReturn
│   │   ├── Inventory/      Reservation, Transfer, Adjustment, Lot/Batch/Serial, Stock Ledger
│   │   ├── WarehouseManagement/  Bin, Warehouse Task, Put-away, Picking, Wave, Cross Dock
│   │   └── Finance/        General Ledger, AR, AP, Cash, Voucher
│   └── Host/              ERP.WebHost — composes every module into one runnable ASP.NET Core process
├── tests/                One UnitTests + IntegrationTests project pair per module, mirroring src/Modules
├── frontend/             Vue 3 + TypeScript + PrimeVue + Pinia SPA (see frontend/README.md)
└── docs/                 Everything that isn't code — see below
```

Module boundaries (which module may reference which, and how) are governed by `docs/standards/module-boundary-standard.md`.

## `docs/` — non-code content

| Folder | Contents |
|---|---|
| `docs/product/` | `PRODUCT.md`, `MODULES.md`, `FUNCTIONS.md`, `ROADMAP.md` — the product definition, module catalog, functional scope, and phase roadmap |
| `docs/architecture.md` | System architecture reference |
| `docs/standards/` | Mandatory coding/API/database/security/testing/performance standards |
| `docs/specifications/` | Per-entity/use-case/workflow specifications (source of truth for business rules when they exist) |
| `docs/knowledge/` | Domain knowledge docs explaining *why* the business works a certain way |
| `docs/rules/` | Business rule definitions (e.g. discount policy) meant for a runtime rule engine |
| `docs/metadata/` | Document-type configuration metadata |
| `docs/scenarios/` | End-to-end business scenario walkthroughs |
| `docs/templates/` | Code generation templates (e.g. the Aggregate template) |

Each module under `src/Modules/**` has its own `README.md` documenting what it implements, how it deviates from the reference architecture (Customer module for Master Data), and what's explicitly deferred — start there before `docs/` if you're looking at a specific module.

## Getting started

```
dotnet build ERP.slnx
dotnet test ERP.slnx
dotnet run --project src/Host/ERP.WebHost/ERP.WebHost.csproj
```

Swagger UI is available at `/swagger` once the Host is running (Development environment).

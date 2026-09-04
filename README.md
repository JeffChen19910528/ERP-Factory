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

## Getting started (local development)

Prerequisites: [.NET SDK 10](https://dotnet.microsoft.com/download), a reachable SQL Server instance
(local install or `docker compose up -d sqlserver`), and the `dotnet-ef` global tool
(`dotnet tool install -g dotnet-ef`).

```
dotnet build ERP.slnx
dotnet test ERP.slnx

# Apply every module's EF Core migrations to your local database (see scripts/apply-migrations.ps1
# for details/overrides — defaults to the connection string in appsettings.json).
pwsh ./scripts/apply-migrations.ps1 -ConnectionString "Server=localhost;Database=ERP;Trusted_Connection=True;TrustServerCertificate=True;"

dotnet run --project src/Host/ERP.WebHost/ERP.WebHost.csproj
```

Swagger UI is available at `/swagger` once the Host is running (Development environment).

Frontend (separate process, not part of the .NET build):

```
cd frontend
npm install
npm run dev        # http://localhost:5173, proxies API calls per frontend/README.md
```

## Deployment (Docker Compose)

The whole platform (SQL Server, RabbitMQ, Redis, Prometheus, Jaeger, and the ERP.WebHost API) runs
via `docker-compose.yml`. `Dockerfile` is a multi-stage build that publishes `ERP.WebHost` into a
minimal, non-root ASP.NET runtime image.

**Quick deploy** — one command brings up infrastructure, applies every module's migrations, and
starts the API:

```
# Windows / PowerShell
./scripts/deploy.ps1

# Linux / macOS
./scripts/deploy.sh
```

What it does, in order: checks Docker + the .NET SDK are installed; generates `.env` from
`.env.example` with strong random secrets if one doesn't already exist (an existing `.env` is
never touched); starts `sqlserver`, `rabbitmq`, `redis` and waits for their healthchecks; runs
`scripts/apply-migrations.{ps1,sh}` against the SQL Server container; then builds and starts
`webhost` (plus `prometheus`/`jaeger`). It's safe to re-run — everything it does is idempotent.
Flags: `-SkipMigrations` / `--skip-migrations` (DB already up to date) and `-SkipObservability` /
`--skip-observability` (skip Prometheus/Jaeger for faster local iteration).

**Manual steps**, if you'd rather run each stage yourself:

```
cp .env.example .env               # fill in SQL_SA_PASSWORD, JWT_SIGNING_KEY, RABBITMQ_PASSWORD
docker compose up -d sqlserver rabbitmq redis
./scripts/apply-migrations.sh      # or apply-migrations.ps1 on Windows — applies all 25 module migrations
docker compose up -d --build webhost prometheus jaeger
```

**Why migrations are a separate step**: this is a modular monolith — every module owns its own
`DbContext`, migration history table (in its own SQL schema), and
[`IDesignTimeDbContextFactory`](src/Modules/Core/Identity/ERP.Modules.Identity.Infrastructure/Persistence/IdentityDbContextFactory.cs),
but at runtime they all share one `ERP` database. `ERP.WebHost` does **not** auto-migrate on
startup (auto-migrating on every process start isn't safe once you run more than one instance),
so migrations must be applied explicitly before the Host is started against a new or upgraded
database. `scripts/apply-migrations.{ps1,sh}` loops `scripts/Modules.txt` (one Infrastructure
project per module) and runs `dotnet ef database update --connection <target>` for each.

**Endpoints once deployed:**

| Service | URL | Notes |
|---|---|---|
| API / Swagger | http://localhost:8080/swagger | `Development` env exposes Swagger; behind a reverse proxy in real production |
| RabbitMQ management UI | http://localhost:15672 | credentials from `.env` (`RABBITMQ_USER`/`RABBITMQ_PASSWORD`) |
| Prometheus | http://localhost:9090 | scrapes `webhost` per `prometheus.yml` |
| Jaeger UI | http://localhost:16686 | distributed traces via OTLP |
| SQL Server | `localhost,1433` | `sa` / `SQL_SA_PASSWORD` from `.env` |

**Operating it:**

```
docker compose logs -f webhost      # tail application logs
docker compose ps                   # container/health status
docker compose down                 # stop everything (add -v to also drop the SQL Server volume)
```

`.env` holds every secret the compose stack needs (`SQL_SA_PASSWORD`, `JWT_SIGNING_KEY`,
`RABBITMQ_USER`/`RABBITMQ_PASSWORD`) — see `.env.example`. It's git-ignored; never commit a real
`.env`. The auto-generated secrets from `scripts/deploy.*` are fine for local evaluation but
should be rotated (and sourced from a real secret manager) before any shared or production use —
`docs/standards/security-standard.md` is the governing standard.

The frontend is not containerized yet; deploy it separately (`npm run build` in `frontend/`,
serve the `dist/` output from your web server/CDN of choice, pointed at the API's public URL).

# ERP.WebHost

Composes all Phase 1 (Core Platform) and Phase 2 (Master Data) modules into one deployable ASP.NET Core process. `Program.cs` registers each module's `Add{Module}Module(configuration)` extension, which in turn wires up that module's own MediatR handlers, FluentValidation validators, EF Core `DbContext`, and repositories — the Host itself contains no business logic, only composition (docs/standards/module-boundary-standard.md).

## What's wired up

- Serilog (console sink), Swagger/OpenAPI, JWT bearer authentication + permission-based dynamic authorization (`ERP.BuildingBlocks.Security`), the shared exception-handling middleware, and a `/health` endpoint.
- All 13 modules' controllers via `AddApplicationPart` (each module's Api assembly is a class library, not its own executable — see each module's README for what it owns):
  - **Core (Phase 1)**: Identity, Permission, Organization, Workflow, Notification, Audit
  - **Master Data (Phase 2)**: Customer, Supplier, Product, Warehouse, Currency, Tax, PriceList
- Verified end-to-end: `dotnet run` boots cleanly and serves every endpoint across all 13 modules (confirmed via `/swagger/v1/swagger.json`, ~193KB spec) and `/health` returns 200.

## Configuration

`appsettings.json` ships **local-development-only placeholder values** — `Jwt:SigningKey` is a labeled placeholder string, not a real secret. Per docs/standards/security-standard.md ("Secrets: Environment Variables / Secret Manager... Never hardcode"), production deployments must override this via environment variables, `dotnet user-secrets`, or a real secret manager (Azure Key Vault / AWS Secrets Manager) — never commit a real signing key to this file.

Each module resolves its own connection string by name (`ConnectionStrings:Identity`, `ConnectionStrings:MasterData`, etc.) and falls back to `ConnectionStrings:Default` if the module-specific one is absent — this lets every module share one database during development while still supporting a database-per-module split in production. Schemas today: `identity`, `permission`, `organization`, `workflow`, `notification`, `audit` (Phase 1, one schema each) and `master` (Phase 2, shared by all 7 Master Data modules per docs/standards/database-standard.md's schema list, distinguished by table name).

## Known deviations / deferred items (host-level)

- **No database has actually been created/migrated against a real SQL Server instance in this session** — this machine has no SQL Server available to verify against. Every module's migration was generated and reviewed (`dotnet ef migrations add` succeeded, meaning the model builds without EF Core errors), and the SQLite-backed integration tests exercise the same entity configurations end-to-end, but running `dotnet ef database update` against real SQL Server has not been done. Do this before first real deployment.
- **No global rate limiting, CORS policy, or security headers (HSTS/CSP/etc.) configured yet** — docs/standards/security-standard.md requires these; out of scope for composing modules and should be added before this Host is exposed publicly.
- **No OpenTelemetry/Prometheus wiring** — docs/standards/performance-standard.md/architecture.md call for these; deferred alongside the background-job infrastructure that Workflow's timeout processor and Notification's retry sweep both need.
- **No cross-module existence validation among the 7 Master Data modules** — see PriceList/README.md's "Known deviations" for the full explanation.
- **Frontend does not exist.** Both phases were backend-only (Domain/Application/Infrastructure/API/Tests), per what was explicitly asked for.

## Running locally

```
dotnet run --project src/Host/ERP.WebHost/ERP.WebHost.csproj
```

Swagger UI is available at `/swagger` in the Development environment.

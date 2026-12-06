# Security & Performance Assessment — 2026-12-06

Scope: whole solution (static review, dependency audit, black-box pentest of a running host against SQL Server/Redis/RabbitMQ containers, load test).
Test harness: `tests/LoadTests/load.mjs` (load), pentest cases T0–T19 (forged/tampered/alg=none JWT, missing permission, cross-tenant/company access, SQLi/XSS/oversize payloads, path traversal, dashboard/swagger/health exposure).

## Findings and fixes

| # | Sev | Finding | Fix |
|---|-----|---------|-----|
| 1 | Critical | **Cross-tenant read/write (BOLA/IDOR)** – query filters only handled soft-delete; any authenticated user could GET/PUT another tenant's rows by id (confirmed live). | `TenantScopedDbContext` (BuildingBlocks.Persistence): global tenant query filter on every root entity with `TenantId`, AND-ed with existing filters; all 25 DbContexts derive from it. Regression test: `TenantIsolationTests`. |
| 2 | Critical (functional) | **Every module except Finance silently lost writes** – 25 modules each register `IUnitOfWork`; DI returns the last (Finance). Modules only worked in isolation tests. | `CompositeUnitOfWork` + `AddCompositeUnitOfWork()` in the composition root commits all module contexts of the scope. |
| 3 | Critical (availability) | Host could not start: duplicate typed `HttpClient` names (Sales/Purchase), MassTransit 9 requires a commercial licence, `RabbitMq:Port` ignored. | Unique client names; MassTransit pinned to 8.5.12 (Apache-2.0) + RabbitMQ.Client 7.2.2; port honoured. |
| 4 | High | JWT signing key could be the checked-in placeholder / any length. | Startup validation (>= 32 bytes, not `REPLACE_WITH…`); ephemeral random key only in Development. |
| 5 | High | Dependency CVE: `System.Security.Cryptography.Pkcs` 9.0.4 (GHSA-846f-f764-76mx, transitive via SqlClient). Newtonsoft.Json 11.0.1 (GHSA-5crp-9r3c-p9vr, via Hangfire.Core). | `Directory.Build.props` pins Pkcs 10.0.15; Newtonsoft 13.0.3 on Hangfire consumers. |
| 6 | Medium | Username enumeration by timing (no Argon2 work when user missing). | Equalising hash on the missing-user path. |
| 7 | Medium | Storage `ReadAsync` accepted traversal-capable references; `SaveArtifact`/report `fileName` unsanitised. | Root containment check + `Path.GetFileName`. |
| 8 | Medium | `/health*` returned detailed JSON (exception text, targets) anonymously. | Status-only responses. |
| 9 | Medium | Rate limiter keyed on proxy IP behind a reverse proxy. | Opt-in `ForwardedHeaders:Enabled` (+ `KnownProxies`). |
| 10 | Low | `apply-migrations.sh` failed on CRLF `Modules.txt`. | `tr -d '\r'`. |

### Residual / not changed
- `SixLabors.ImageSharp 1.0.4` (High, via PdfSharpCore). Reporting only emits text PDFs and never decodes untrusted images; upgrade PdfSharpCore alternative when feasible.
- Company-level isolation inside one tenant is not enforced by the DB layer (same-tenant user with the permission can read another company's master data by id). Tenant isolation is the security boundary fixed here; company scoping needs a product decision.
- Cross-module calls go through loopback HTTP (`InternalApi:BaseUrl`) – a design/latency cost and an auth surface; replace with in-process ports (see backlog).
- Composite UoW commits module contexts sequentially (no distributed transaction).
- `/metrics` is unauthenticated – restrict at the network layer / scrape through an internal listener.
- Request-scoped npm `postcss`/`source-map-js` advisories are build-time (Vite) dependencies; run `npm audit fix` in `frontend/`.

## Performance (50 concurrent, ~40k customers in one tenant, local Docker SQL Server, load generator on same host)

| Scenario | Before | After |
|---|---|---|
| GET customers (page) | 358 rps, p95 244 ms | **1175 rps, p95 75 ms** |
| GET customers (search) | 286 rps, p95 299 ms | **1400 rps, p95 57 ms** |
| POST customer | 811 rps, p95 89 ms | 1163 rps, p95 65 ms |

Changes: `(CompanyId, Name)` indexes for Customer/Supplier/Product (default sort was a full sort per page – O(n log n) → O(log n + page)); `AsNoTracking()` on all 101 read stores; trial-balance/income-statement N+1 account lookups replaced by one batched `IN` query (O(n) queries → 1); response compression.
At 300 concurrent connections: 0 errors, no 5xx; reads saturate (~570–600 rps) on the shared test machine.
Still O(n) per request: `COUNT(*)` for paging totals over a company's rows, and `LIKE '%x%'` keyword search (needs full-text search for very large tables).

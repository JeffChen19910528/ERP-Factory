# Shared Foundation

Cross-module building blocks referenced by every module (docs/standards/module-boundary-standard.md: Core-level concerns only, no business logic).

## Projects

- **ERP.SharedKernel** — `AggregateRoot<TId>` / `TenantOwnedAggregateRoot<TId>` / `CompanyOwnedAggregateRoot<TId>`, `Entity<TId>`, `ValueObject`, `IDomainEvent`, `IRepository<TAggregate,TId>`, `IUnitOfWork`, `ICurrentUserContext`, domain exceptions (`DomainException`, `BusinessRuleViolationException`, `EntityNotFoundException`, `ConcurrencyConflictException`).
- **ERP.BuildingBlocks.Application** — CQRS markers (`ICommand`, `IQuery<T>`), paging (`PagedQueryParameters`, `PagedResult<T>`), and the shared MediatR pipeline: `LoggingBehavior` → `ValidationBehavior` → `AuditBehavior`. Register via `cfg.AddSharedApplicationPipeline()` inside each module's `AddMediatR(...)` call.
- **ERP.BuildingBlocks.Api** — `ApiResponse<T>` / `ApiErrorResponse` standard envelopes and `ExceptionHandlingMiddleware`, which maps domain exceptions to the correct HTTP status code without leaking stack traces.
- **ERP.BuildingBlocks.Security** — JWT issuance (`IJwtTokenService`), permission-based dynamic authorization policy (`Module.Resource.Action` via `[Authorize(Policy = "...")]`), and `ICurrentUserContext` resolution from claims. Register via `services.AddErpSecurity(configuration)`.

## Design decisions

- **Transactions are not a generic pipeline behavior.** Each module owns its own `DbContext`-backed `IUnitOfWork` implementation; because multiple modules run in one host process, a single shared `IUnitOfWork` registration would only resolve the last-registered module. Command handlers call `SaveChangesAsync` themselves as the final step (one Aggregate, one transaction).
- **Auditing is event-based, not a direct call.** Commands that implement `IAuditableCommand` cause `AuditBehavior` to publish an `AuditEntryRequested` MediatR notification after the handler succeeds. Only the Audit module subscribes and persists it — no module writes to Audit tables directly (docs/standards/module-boundary-standard.md).
- **Target framework is net10.0**, not net9.0 as literally stated in docs/product/PRODUCT.md — this machine has only the .NET 10 SDK/runtime installed (no .NET 9 runtime). Confirmed with the user as an approved exception; re-evaluate if .NET 9 runtime becomes available.

## Self-review (Definition of Done, foundation scope)

- Architecture: Clean layering enforced by project references only (Domain has zero external deps; Application depends only on Domain + BuildingBlocks.Application; Infrastructure depends on Application + Security; Api depends on Infrastructure + BuildingBlocks.Api). Confirmed via `dotnet build` per project.
- Security: no secrets hardcoded — `JwtOptions.SigningKey` is configuration-bound, expected from environment/secret manager at deploy time.
- Tests: solution-wide `dotnet test` passes (template placeholder tests only; real module tests land with each module).
- No TODO/FIXME/stub left in shared projects.

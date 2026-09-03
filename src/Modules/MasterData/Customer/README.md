# Customer Module — Reference Architecture for Master Data

**This module is the architectural template for every other Phase 2 Master Data module** (Supplier, Product, Warehouse, Currency, Tax, PriceList), per explicit instruction. Any deviation in those modules from the shape described here should be treated as a bug unless the module's own README explains why its domain genuinely requires something different.

## The reference shape

```
{Module}/
  ERP.Modules.{Module}.Domain/
    {Entity}/
      {Entity}.cs                  - Aggregate Root: private ctor + Create() factory, enum Status
                                      with explicit transition methods (never a public setter),
                                      MarkCreated/MarkUpdated/MarkDeleted from AggregateRoot base,
                                      one DomainEvent raised per transition.
      {Entity}Status.cs             - enum, never boolean flags (docs/standards/database-standard.md)
      {ChildEntity}.cs               - owned child entities (internal constructor, only the
                                      aggregate can create/mutate them)
      Events/{Entity}Events.cs
      I{Entity}Repository.cs        - narrow, aggregate-shaped interface (GetById + Add/Update/Remove
                                      + whatever existence checks the aggregate's invariants need)
  ERP.Modules.{Module}.Application/
    {Entity}/
      Dtos/{Entity}Dto.cs
      Mapping/{Entity}Mapping.cs
      Commands/{Verb}{Entity}/{Verb}{Entity}Command.cs  - command record + FluentValidation
                                      validator + handler co-located in one file for simple
                                      lifecycle commands (Create gets its own emphasis - see below)
      Queries/Get{Entity}ById/, Search{Entity}s/         - Search always goes through a read-store
                                      interface implemented in Infrastructure (bypasses the
                                      aggregate for list projections)
    DependencyInjection.cs          - Add{Module}Application(): registers MediatR + FluentValidation
                                      from this assembly
  ERP.Modules.{Module}.Infrastructure/
    Persistence/
      {Module}DbContext.cs          - HasDefaultSchema("master"); ApplyConfigurationsFromAssembly
      Configurations/{Entity}Configuration.cs  - Fluent config only, never Data Annotations
      {Module}UnitOfWork.cs         - collects tracked aggregates with pending DomainEvents, saves,
                                      then dispatches each event via DomainEventNotification<T>
      Repositories/{Entity}Repository.cs
      ReadStores/{Entity}SearchReadStore.cs
      {Module}DbContextFactory.cs   - IDesignTimeDbContextFactory for `dotnet ef migrations add`
      Migrations/
    DependencyInjection.cs          - Add{Module}Infrastructure(configuration): AddDbContext +
                                      registers repository/read-store/unit-of-work
  ERP.Modules.{Module}.Api/
    Contracts/{Entity}Requests.cs
    Controllers/{Entity}sController.cs  - route `/api/v1/master/{resource}`, every action
                                      `[Authorize(Policy = "{Module}.{Action}")]`
    DependencyInjection.cs          - Add{Module}Module(configuration): composes Application + Infrastructure
```

Tests mirror the same split: `tests/{Module}/ERP.Modules.{Module}.UnitTests/Domain/` (business rules, no I/O) and `.../IntegrationTests/` (SQLite-backed repository round-trip through the real EF configuration).

## What Customer specifically implements

- **Customer** aggregate (`CompanyOwnedAggregateRoot<Guid>` — owned by a Company, like everything else in Master Data): Code/Name/ShortName, `CustomerType` (Individual/Organization/Government), `CustomerCategory` (Standard/VIP/Government/Distributor/Internal/Cash/Prepaid — the classification Sales' discount/credit rules key off), `CreditLimit`, `CreditRating`, and a `Blocked` state with a mandatory reason.
- Lifecycle: `Draft → Active ⇄ Blocked`, `Active → Inactive → Archived` (terminal). `CanTransact()` exposes `Status == Active` for calling modules (Sales) to check before creating orders.
- Child entities: `CustomerAddress` (Billing/Shipping/Other, one primary per type) and `CustomerContact` (Email as the shared `Email` value object, one primary).
- Commands: Create, Update, SetPreferences (currency/warehouse/tax profile — stored as opaque Guids, see below), Activate, Block, Unblock, Deactivate, Archive, ChangeCreditLimit, ChangeCreditRating, AddAddress, AddContact.

## Known deviations / deferred items

- **No specification file exists for Customer** (docs/specifications/core/ only has Company.md and User.md from Phase 1). Business rules here are inferred from `docs/knowledge/decision-tree/customer-credit-check.md`, `docs/knowledge/sales/sales-domain-knowledge.md`, and `docs/rules/sales/discount.rule.md` — the same gap-handling approach used throughout Phase 1. If a formal Customer specification is later authored, reconcile it against what's built here.
- **Credit *decision* is explicitly out of scope.** `customer-credit-check.md` is unambiguous: "Sales requests the decision. Finance owns the decision." This module only stores `CreditLimit`/`CreditRating`/`Blocked` — it does not calculate outstanding balance, does not evaluate the decision tree (Government/Cash/Prepaid exceptions, overdue-days approval matrix), and does not talk to Finance. That belongs to Phase 3+ (Sales/Finance).
- **PreferredCurrencyId/PreferredWarehouseId/PreferredTaxProfileId are unvalidated opaque Guids** — Currency, Warehouse and Tax are built later in this same phase (tasks 13/14/15), and Customer was built first per your instruction to establish the architecture before them. Once those modules exist, add existence validation the same way Identity validates Permission (an HTTP call to the owning module's public API), not a direct repository/DbContext reference.
- Not yet implemented: RemoveAddress/RemoveContact, GetCustomerCreditSummary read-model, Frontend, Dashboard, Reports, Excel/CSV import-export.

## A build quirk that recurs in every Master Data module

Every module's root namespace segment matches its own aggregate's class name (`ERP.Modules.Customer` + class `Customer`, and the same will be true for Supplier/Product/Currency/Tax). Referencing the bare type name from any namespace nested under the module root (Application, Infrastructure, Api, Tests) throws `CS0118: 'X' is a namespace but is used like a type`. Fixed throughout via a `using {Entity}Aggregate = global::ERP.Modules.{Module}.Domain.{Entity}s.{Entity};`-style alias (a plain `using X = ...;` without `global::` does **not** resolve it — it must be fully qualified from the global namespace). This was first documented in the Notification module's README (Phase 1); it applies identically here and will apply to every remaining Master Data module.

## Self-review (Definition of Done)

- Architecture: Domain has zero infrastructure references; Application depends only on Domain + shared BuildingBlocks.Application.
- Database: `master` schema (shared across all 7 Master Data modules per docs/standards/database-standard.md's schema list, distinguished by table name), unique index on `(CompanyId, Code)`, soft delete via query filter, RowVersion nullable at the DB level for the same cross-provider reason documented in Phase 1's Identity module.
- Security: every endpoint requires `[Authorize(Policy = "Customer.*")]`.
- Testing: 12 unit tests (full lifecycle + business rules) + 3 integration tests (SQLite-backed round-trip with owned Address/Contact collections, company-scoped uniqueness, soft-delete filter). All pass.
- Migration: `InitialCreate` generated (Customer, CustomerAddress, CustomerContact tables under the `master` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

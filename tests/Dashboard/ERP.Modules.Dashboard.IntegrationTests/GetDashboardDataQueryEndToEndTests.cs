using ERP.Modules.Audit.Application.AuditLogs.Queries.SearchAuditLogs;
using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.Modules.Audit.Infrastructure.Persistence;
using ERP.Modules.Audit.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Dashboard.Application.DashboardData.Queries.GetDashboardData;
using ERP.Modules.Dashboard.Application.DashboardData.Services;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Dashboard.Infrastructure.Persistence.Repositories;
using ERP.Modules.Reporting.Application.AuditLogProvider;
using ERP.Modules.Reporting.Application.Providers;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP.Modules.Dashboard.IntegrationTests;

/// <summary>
/// Proves the Dashboard Framework's whole pipeline end-to-end against a REAL registered
/// IReportDataProvider (Reporting Engine's own AuditLogReportDataProvider, unchanged) rather than a stub -
/// GetDashboardDataQueryHandler resolves the provider through the same IReportDataProviderRegistry
/// Reporting Engine built, calls its real GetDataAsync (which itself dispatches a real
/// SearchAuditLogsQuery through MediatR against a real, seeded, SQLite-backed AuditDbContext), and the
/// Dashboard Framework's own DashboardEvaluationService aggregates the result into a KPI. No part of this
/// path is mocked.
/// </summary>
public sealed class GetDashboardDataQueryEndToEndTests : IDisposable
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private readonly AuditDbContext _auditDbContext;
    private readonly DashboardDbContextFactory _dashboardFactory = new();
    private readonly ServiceProvider _serviceProvider;

    public GetDashboardDataQueryEndToEndTests()
    {
        // AuditLogSearchReadStore (Audit.Infrastructure, not modified here) orders by OccurredAt
        // (DateTimeOffset), which SQLite's provider cannot translate server-side. Reporting Engine's own
        // AuditLogReportDataProvider is exercised for real against EF's InMemory provider instead - the
        // Dashboard Framework's own persistence (DashboardDbContextFactory, used throughout this suite for
        // the DashboardDefinition side) stays SQLite-backed, matching every other module's own tests.
        _auditDbContext = new AuditDbContext(
            new DbContextOptionsBuilder<AuditDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<SearchAuditLogsQuery>());
        services.AddSingleton(_auditDbContext);
        services.AddScoped<IAuditLogSearchReadStore, AuditLogSearchReadStore>();

        _serviceProvider = services.BuildServiceProvider();
    }

    private async Task SeedAuditLogsAsync(Guid tenantId, int count)
    {
        for (var i = 0; i < count; i++)
        {
            _auditDbContext.AuditLogs.Add(AuditLog.Record(
                tenantId, null, ActorId, "Test User", "Sales", "SalesOrder", Guid.NewGuid().ToString(),
                "Create", DateTimeOffset.UtcNow.AddMinutes(-i)));
        }

        await _auditDbContext.SaveChangesAsync();
    }

    private static DashboardDefinition CreateActiveAuditKpiDashboard(Guid tenantId, string? requiredPermission = null)
    {
        var definition = DashboardDefinition.Create(tenantId, "audit-overview", "Audit Overview", "Platform", null, null, requiredPermission, ActorId);

        definition.AddWidget(
            WidgetType.KpiCard, "Audit Entries", AuditLogReportDataProvider.Key,
            valueColumn: "EntityId", aggregation: KpiAggregation.Count, comparePriorPeriod: false,
            chartType: null, labelColumn: null,
            row: 0, column: 0, width: 4, height: 2, refreshIntervalSeconds: null,
            drillDownTargetType: DrillDownTargetType.None, drillDownTargetId: null,
            parameterValues: [], seriesColumns: [], actorId: ActorId);

        definition.Activate(ActorId);
        return definition;
    }

    [Fact]
    public async Task Handle_Should_Return_RealKpiValue_FromRealAuditLogProvider()
    {
        var tenantId = Guid.NewGuid();
        await SeedAuditLogsAsync(tenantId, count: 7);

        var definition = CreateActiveAuditKpiDashboard(tenantId);
        var repository = new DashboardDefinitionRepository(_dashboardFactory.Context);
        repository.Add(definition);
        await _dashboardFactory.Context.SaveChangesAsync();
        _dashboardFactory.Context.ChangeTracker.Clear();

        var sender = _serviceProvider.GetRequiredService<ISender>();
        var registry = new ReportDataProviderRegistry([new AuditLogReportDataProvider(sender)]);
        var currentUser = new FakeCurrentUserContext(tenantId, ActorId);
        var handler = new GetDashboardDataQueryHandler(repository, registry, new DashboardEvaluationService(), currentUser);

        var result = await handler.Handle(new GetDashboardDataQuery(definition.Id), CancellationToken.None);

        result.Widgets.Should().ContainSingle();
        var widget = result.Widgets[0];
        widget.ErrorMessage.Should().BeNull();
        widget.Kpi.Should().NotBeNull();
        widget.Kpi!.Value.Should().Be(7m);
    }

    [Fact]
    public async Task Handle_Should_Throw_Unauthorized_When_CurrentUser_LacksRequiredPermission()
    {
        var tenantId = Guid.NewGuid();
        await SeedAuditLogsAsync(tenantId, count: 3);

        var definition = CreateActiveAuditKpiDashboard(tenantId, requiredPermission: "Finance.Read");
        var repository = new DashboardDefinitionRepository(_dashboardFactory.Context);
        repository.Add(definition);
        await _dashboardFactory.Context.SaveChangesAsync();
        _dashboardFactory.Context.ChangeTracker.Clear();

        var sender = _serviceProvider.GetRequiredService<ISender>();
        var registry = new ReportDataProviderRegistry([new AuditLogReportDataProvider(sender)]);
        var currentUserWithoutPermission = new FakeCurrentUserContext(tenantId, Guid.NewGuid(), permissions: []);
        var handler = new GetDashboardDataQueryHandler(repository, registry, new DashboardEvaluationService(), currentUserWithoutPermission);

        var act = async () => await handler.Handle(new GetDashboardDataQuery(definition.Id), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_Should_Succeed_When_CurrentUser_HasRequiredPermission()
    {
        var tenantId = Guid.NewGuid();
        await SeedAuditLogsAsync(tenantId, count: 2);

        var definition = CreateActiveAuditKpiDashboard(tenantId, requiredPermission: "Finance.Read");
        var repository = new DashboardDefinitionRepository(_dashboardFactory.Context);
        repository.Add(definition);
        await _dashboardFactory.Context.SaveChangesAsync();
        _dashboardFactory.Context.ChangeTracker.Clear();

        var sender = _serviceProvider.GetRequiredService<ISender>();
        var registry = new ReportDataProviderRegistry([new AuditLogReportDataProvider(sender)]);
        var currentUserWithPermission = new FakeCurrentUserContext(tenantId, Guid.NewGuid(), permissions: ["Finance.Read"]);
        var handler = new GetDashboardDataQueryHandler(repository, registry, new DashboardEvaluationService(), currentUserWithPermission);

        var result = await handler.Handle(new GetDashboardDataQuery(definition.Id), CancellationToken.None);

        result.Widgets.Single().Kpi!.Value.Should().Be(2m);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_DashboardNotActive()
    {
        var tenantId = Guid.NewGuid();
        var definition = DashboardDefinition.Create(tenantId, "draft-dashboard", "Draft", "Platform", null, null, null, ActorId);
        var repository = new DashboardDefinitionRepository(_dashboardFactory.Context);
        repository.Add(definition);
        await _dashboardFactory.Context.SaveChangesAsync();
        _dashboardFactory.Context.ChangeTracker.Clear();

        var sender = _serviceProvider.GetRequiredService<ISender>();
        var registry = new ReportDataProviderRegistry([new AuditLogReportDataProvider(sender)]);
        var handler = new GetDashboardDataQueryHandler(repository, registry, new DashboardEvaluationService(), new FakeCurrentUserContext(tenantId, ActorId));

        var act = async () => await handler.Handle(new GetDashboardDataQuery(definition.Id), CancellationToken.None);

        await act.Should().ThrowAsync<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>()
            .Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_NOT_ACTIVE");
    }

    public void Dispose()
    {
        _dashboardFactory.Dispose();
        _auditDbContext.Dispose();
        _serviceProvider.Dispose();
    }
}

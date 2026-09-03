using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Dashboard.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Modules.Dashboard.IntegrationTests;

public class DashboardDefinitionRepositoryTests : IDisposable
{
    private readonly DashboardDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static DashboardDefinition BuildDefinitionWithWidget(Guid tenantId, string code)
    {
        var definition = DashboardDefinition.Create(tenantId, code, "Audit Overview", "Platform", "desc", null, "Core.Dashboard.View", ActorId);

        definition.AddWidget(
            WidgetType.KpiCard, "Audit Entries", "Core.AuditLog",
            valueColumn: "EntityId", aggregation: KpiAggregation.Count, comparePriorPeriod: false,
            chartType: null, labelColumn: null,
            row: 0, column: 0, width: 4, height: 2, refreshIntervalSeconds: 60,
            drillDownTargetType: DrillDownTargetType.ReportDefinition, drillDownTargetId: Guid.NewGuid(),
            parameterValues: [("moduleName", "Sales")], seriesColumns: [], actorId: ActorId);

        return definition;
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithWidgetsAndParameterValues()
    {
        var repository = new DashboardDefinitionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var definition = BuildDefinitionWithWidget(tenantId, "audit-overview");

        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(definition.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("AUDIT-OVERVIEW");
        reloaded.RequiredPermission.Should().Be("Core.Dashboard.View");
        reloaded.Widgets.Should().ContainSingle();

        var widget = reloaded.Widgets.Single();
        widget.ProviderKey.Should().Be("Core.AuditLog");
        widget.DrillDownTargetType.Should().Be(DrillDownTargetType.ReportDefinition);
        widget.ParameterValues.Should().ContainSingle(p => p.Name == "moduleName" && p.Value == "Sales");
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToTenant()
    {
        var repository = new DashboardDefinitionRepository(_factory.Context);
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var definition = BuildDefinitionWithWidget(tenant1, "audit-overview");
        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(tenant1, "AUDIT-OVERVIEW")).Should().BeTrue();
        (await repository.CodeExistsAsync(tenant2, "AUDIT-OVERVIEW")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedDefinition_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new DashboardDefinitionRepository(_factory.Context);
        var definition = BuildDefinitionWithWidget(Guid.NewGuid(), "audit-overview");
        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();

        definition.Activate(ActorId);
        definition.Deactivate(ActorId);
        definition.Archive(ActorId);
        repository.Update(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(definition.Id)).Should().BeNull();
    }

    /// <summary>
    /// Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion, mapped IsRowVersion() on
    /// DashboardDefinitionConfiguration) works: EF Core includes the concurrency token's *original* value
    /// in the UPDATE's WHERE clause and throws DbUpdateConcurrencyException when zero rows match. SQL
    /// Server's `rowversion` column auto-regenerates on every change; SQLite (used here) has no such
    /// auto-generation, so the tracked entry's original value is overwritten directly - the same
    /// deterministic technique Inventory's StockItemRepositoryTests/Sales' repository tests use - to
    /// simulate what a concurrent transaction's auto-generated RowVersion would have produced.
    /// </summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_Throw_DbUpdateConcurrencyException_When_RowVersionStale()
    {
        var definition = BuildDefinitionWithWidget(Guid.NewGuid(), "audit-overview");
        new DashboardDefinitionRepository(_factory.Context).Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new DashboardDefinitionRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(definition.Id);
        tracked.Should().NotBeNull();

        tracked!.Activate(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(DashboardDefinition.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

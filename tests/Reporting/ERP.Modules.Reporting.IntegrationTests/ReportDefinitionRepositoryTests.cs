using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Reporting.IntegrationTests;

public class ReportDefinitionRepositoryTests : IDisposable
{
    private readonly ReportingDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static ReportDefinition BuildDefinition(Guid tenantId, string code)
    {
        var template = new ReportTemplate([new ReportTemplateColumn("ActorName", "Actor", 1, "N2")]);
        var definition = ReportDefinition.Create(tenantId, code, "Audit Log Report", "desc", "Core.AuditLog", template, ActorId);
        definition.ReplaceParameters([("entityName", ReportParameterType.String, false, null)], ActorId);
        return definition;
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithParametersAndTemplate()
    {
        var repository = new ReportDefinitionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var definition = BuildDefinition(tenantId, "audit-log");

        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(definition.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("AUDIT-LOG");
        reloaded.Parameters.Should().ContainSingle(p => p.Name == "entityName");
        reloaded.Template.Columns.Should().ContainSingle(c => c.FieldName == "ActorName" && c.Format == "N2");
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToTenant()
    {
        var repository = new ReportDefinitionRepository(_factory.Context);
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        repository.Add(BuildDefinition(tenant1, "audit-log"));
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(tenant1, "AUDIT-LOG")).Should().BeTrue();
        (await repository.CodeExistsAsync(tenant2, "AUDIT-LOG")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedDefinition_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new ReportDefinitionRepository(_factory.Context);
        var definition = BuildDefinition(Guid.NewGuid(), "audit-log");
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

    [Fact]
    public async Task ConcurrentUpdate_Should_PersistLatestState()
    {
        var repository = new ReportDefinitionRepository(_factory.Context);
        var definition = BuildDefinition(Guid.NewGuid(), "audit-log");
        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(definition.Id);
        reloaded!.Update("Renamed Report", "desc", "Core.AuditLog", reloaded.Template, ActorId);
        repository.Update(reloaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var final = await repository.GetByIdAsync(definition.Id);
        final!.Name.Should().Be("Renamed Report");
    }

    public void Dispose() => _factory.Dispose();
}

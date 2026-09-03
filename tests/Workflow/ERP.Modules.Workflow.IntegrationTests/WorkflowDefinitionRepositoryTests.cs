using ERP.Modules.Workflow.Domain.Definitions;
using ERP.Modules.Workflow.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Workflow.IntegrationTests;

public class WorkflowDefinitionRepositoryTests : IDisposable
{
    private readonly WorkflowDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithSteps()
    {
        var repository = new WorkflowDefinitionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var definition = WorkflowDefinition.Create(tenantId, "SALES_APPROVAL", "Sales Approval", WorkflowType.Sequential, "Sales", ActorId);
        definition.AddStep(1, Guid.NewGuid(), null, 24, ActorId);
        definition.AddStep(2, Guid.NewGuid(), null, 48, ActorId);

        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(definition.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Steps.Should().HaveCount(2);
        reloaded.MaxLevel().Should().Be(2);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_ReturnTrue_When_CodeTaken()
    {
        var repository = new WorkflowDefinitionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var definition = WorkflowDefinition.Create(tenantId, "SALES_APPROVAL", "Sales Approval", WorkflowType.Sequential, "Sales", ActorId);
        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(tenantId, "SALES_APPROVAL")).Should().BeTrue();
        (await repository.CodeExistsAsync(tenantId, "OTHER")).Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}

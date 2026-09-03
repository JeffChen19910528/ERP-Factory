using ERP.Modules.Workflow.Domain.Instances;
using ERP.Modules.Workflow.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Workflow.IntegrationTests;

public class WorkflowInstanceRepositoryTests : IDisposable
{
    private readonly WorkflowDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithHistory()
    {
        var repository = new WorkflowInstanceRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var instance = WorkflowInstance.Create(tenantId, Guid.NewGuid(), "Sales", "SO-2026-000001", 1, ActorId);
        instance.Submit(ActorId);
        instance.Approve(ActorId, "ok");

        repository.Add(instance);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(instance.Id);

        reloaded.Should().NotBeNull();
        reloaded!.State.Should().Be(WorkflowState.Approved);
        reloaded.History.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetPendingApprovalAsync_Should_ReturnOnlyPendingInstances()
    {
        var repository = new WorkflowInstanceRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var pending = WorkflowInstance.Create(tenantId, Guid.NewGuid(), "Sales", "SO-1", 1, ActorId);
        pending.Submit(ActorId);

        var completed = WorkflowInstance.Create(tenantId, Guid.NewGuid(), "Sales", "SO-2", 1, ActorId);
        completed.Submit(ActorId);
        completed.Approve(ActorId);
        completed.Complete(ActorId);

        repository.Add(pending);
        repository.Add(completed);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await repository.GetPendingApprovalAsync(tenantId);

        result.Should().ContainSingle(i => i.TargetEntityId == "SO-1");
    }

    public void Dispose() => _factory.Dispose();
}

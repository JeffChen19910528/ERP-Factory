using ERP.Modules.Inventory.Domain.CycleCounts;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using CycleCountPlanAggregate = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;

namespace ERP.Modules.Inventory.IntegrationTests;

public class CycleCountPlanRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CycleCountPlanAggregate NewPlan(Guid companyId, string code) =>
        CycleCountPlanAggregate.Create(
            Guid.NewGuid(), companyId, code, Guid.NewGuid(), new DateOnly(2026, 7, 20), ActorId, "Alice", "remark",
            [new CycleCountTaskInput(Guid.NewGuid(), "LOT-1", "BATCH-1", 10m, null)], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithTasks()
    {
        var repository = new CycleCountPlanRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var plan = NewPlan(companyId, "cc-1");

        repository.Add(plan);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(plan.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("CC-1");
        reloaded.Tasks.Should().ContainSingle();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnMatchingPlan()
    {
        var repository = new CycleCountPlanRepository(_factory.Context);
        var plan = NewPlan(Guid.NewGuid(), "cc-2");
        plan.RecordTaskCount(plan.Tasks.Single().Id, 10m, null);
        plan.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        plan.AttachWorkflowInstance(workflowInstanceId, ActorId);

        repository.Add(plan);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(plan.Id);
    }

    [Fact]
    public async Task RecordTaskCount_Should_Persist_When_ReloadedAndUpdated()
    {
        var repository = new CycleCountPlanRepository(_factory.Context);
        var plan = NewPlan(Guid.NewGuid(), "cc-3");
        repository.Add(plan);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloadRepository = new CycleCountPlanRepository(_factory.Context);
        var reloaded = await reloadRepository.GetByIdAsync(plan.Id);
        reloaded!.RecordTaskCount(reloaded.Tasks.Single().Id, 15m, "surplus found");
        reloadRepository.Update(reloaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var final = await new CycleCountPlanRepository(_factory.Context).GetByIdAsync(plan.Id);
        var task = final!.Tasks.Single();
        task.CountedQuantity.Should().Be(15m);
        task.Variance.Should().Be(5m);
    }

    public void Dispose() => _factory.Dispose();
}

using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using PutAwayTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTask;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.PutAway;

public class PutAwayTaskRepositoryTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _factory = new();
    private readonly PutAwayTaskRepository _repository;

    public PutAwayTaskRepositoryTests()
    {
        _repository = new PutAwayTaskRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var warehouseTaskId = Guid.NewGuid();
        var suggestedBinId = Guid.NewGuid();
        var task = PutAwayTaskAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), warehouseTaskId, PutAwayStrategy.NearestEmptyBin, suggestedBinId, true, Guid.NewGuid());

        _repository.Add(task);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(task.Id);

        loaded.Should().NotBeNull();
        loaded!.WarehouseTaskId.Should().Be(warehouseTaskId);
        loaded.SuggestedBinId.Should().Be(suggestedBinId);
        loaded.Status.Should().Be(PutAwayTaskStatus.Suggested);
    }

    [Fact]
    public async Task GetByWarehouseTaskIdAsync_Should_FindLinkedTask()
    {
        var warehouseTaskId = Guid.NewGuid();
        var task = PutAwayTaskAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), warehouseTaskId, PutAwayStrategy.FixedBin, Guid.NewGuid(), true, Guid.NewGuid());

        _repository.Add(task);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetByWarehouseTaskIdAsync(warehouseTaskId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(task.Id);
    }

    public void Dispose() => _factory.Dispose();
}

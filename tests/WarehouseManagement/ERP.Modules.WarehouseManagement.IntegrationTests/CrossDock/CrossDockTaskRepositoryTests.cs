using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using CrossDockTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTask;
using CrossDockTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTaskStatus;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.CrossDock;

public class CrossDockTaskRepositoryTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _factory = new();
    private readonly CrossDockTaskRepository _repository;

    public CrossDockTaskRepositoryTests()
    {
        _repository = new CrossDockTaskRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var warehouseTaskId = Guid.NewGuid();
        var sourceBinId = Guid.NewGuid();
        var destinationBinId = Guid.NewGuid();
        var task = CrossDockTaskAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), warehouseTaskId, sourceBinId, destinationBinId, "Purchase.GoodsReceipt", Guid.NewGuid(),
            "WarehouseManagement.PickListLine", Guid.NewGuid(), "Remark", Guid.NewGuid());

        _repository.Add(task);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(task.Id);

        loaded.Should().NotBeNull();
        loaded!.WarehouseTaskId.Should().Be(warehouseTaskId);
        loaded.SourceBinId.Should().Be(sourceBinId);
        loaded.DestinationBinId.Should().Be(destinationBinId);
        loaded.Status.Should().Be(CrossDockTaskStatus.Identified);
        loaded.SourceReferenceType.Should().Be("Purchase.GoodsReceipt");
        loaded.DemandReferenceType.Should().Be("WarehouseManagement.PickListLine");
    }

    [Fact]
    public async Task GetByWarehouseTaskIdAsync_Should_FindLinkedTask()
    {
        var warehouseTaskId = Guid.NewGuid();
        var task = CrossDockTaskAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), warehouseTaskId, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, Guid.NewGuid());

        _repository.Add(task);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetByWarehouseTaskIdAsync(warehouseTaskId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(task.Id);
    }

    public void Dispose() => _factory.Dispose();
}

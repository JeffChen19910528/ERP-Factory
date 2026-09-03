using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.WarehouseTasks;

public class WarehouseTaskRepositoryTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _factory = new();
    private readonly WarehouseTaskRepository _repository;

    public WarehouseTaskRepositoryTests()
    {
        _repository = new WarehouseTaskRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var destinationBinId = Guid.NewGuid();

        var task = WarehouseTask.Create(
            tenantId, companyId, WarehouseTaskType.PutAway, warehouseId, productId, 12m, "LOT-1", null, null,
            null, destinationBinId, WarehouseTaskPriority.High, "Purchase.GoodsReceipt", Guid.NewGuid(), "note", actorId);
        _repository.Add(task);
        await _factory.Context.SaveChangesAsync();

        var loaded = await _repository.GetByIdAsync(task.Id);

        loaded.Should().NotBeNull();
        loaded!.TaskType.Should().Be(WarehouseTaskType.PutAway);
        loaded.Quantity.Should().Be(12m);
        loaded.DestinationBinId.Should().Be(destinationBinId);
        loaded.Priority.Should().Be(WarehouseTaskPriority.High);
    }

    public void Dispose() => _factory.Dispose();
}

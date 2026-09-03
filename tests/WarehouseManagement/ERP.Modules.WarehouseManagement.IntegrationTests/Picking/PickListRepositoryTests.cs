using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Picking;

public class PickListRepositoryTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _factory = new();
    private readonly PickListRepository _repository;

    public PickListRepositoryTests()
    {
        _repository = new PickListRepository(_factory.Context);
    }

    private static PickListAggregate CreatePickList(out Guid lineId, out Guid warehouseTaskId, Guid? shipmentId = null)
    {
        warehouseTaskId = Guid.NewGuid();
        var line = new PickListLineInput(Guid.NewGuid(), Guid.NewGuid(), 10m, Guid.NewGuid(), true, warehouseTaskId);

        var pickList = PickListAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), shipmentId ?? Guid.NewGuid(), Guid.NewGuid(), PickingStrategy.Directed, "Remark", [line],
            Guid.NewGuid());

        lineId = pickList.Lines.First().Id;
        return pickList;
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_IncludingLines()
    {
        var pickList = CreatePickList(out var lineId, out var warehouseTaskId);

        _repository.Add(pickList);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(pickList.Id);

        loaded.Should().NotBeNull();
        loaded!.Lines.Should().ContainSingle();
        loaded.Lines.First().Id.Should().Be(lineId);
        loaded.Lines.First().WarehouseTaskId.Should().Be(warehouseTaskId);
        loaded.Status.Should().Be(PickListStatus.Pending);
    }

    [Fact]
    public async Task GetByShipmentIdAsync_Should_FindPickList()
    {
        var shipmentId = Guid.NewGuid();
        var pickList = CreatePickList(out _, out _, shipmentId);

        _repository.Add(pickList);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetByShipmentIdAsync(shipmentId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(pickList.Id);
    }

    [Fact]
    public async Task GetByLineIdAsync_Should_FindOwningPickList()
    {
        var pickList = CreatePickList(out var lineId, out _);

        _repository.Add(pickList);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetByLineIdAsync(lineId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(pickList.Id);
        found.Lines.Should().Contain(l => l.Id == lineId);
    }

    [Fact]
    public async Task Update_Should_PersistLineMutations()
    {
        var pickList = CreatePickList(out var lineId, out _);
        _repository.Add(pickList);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(pickList.Id);
        var line = loaded!.Lines.First();
        loaded.ConfirmLine(line.Id, null, false, line.ProductId, 4m, "LOT-1", null, null, Guid.NewGuid());

        _repository.Update(loaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByIdAsync(pickList.Id);
        reloaded!.Lines.First().PickedQuantity.Should().Be(4m);
        reloaded.Lines.First().ConfirmedLotNumber.Should().Be("LOT-1");
        reloaded.Status.Should().Be(PickListStatus.InProgress);
    }

    public void Dispose() => _factory.Dispose();
}

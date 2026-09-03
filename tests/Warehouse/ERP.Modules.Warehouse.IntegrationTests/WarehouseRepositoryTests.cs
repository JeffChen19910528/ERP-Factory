using ERP.Modules.Warehouse.Domain.Warehouses;
using ERP.Modules.Warehouse.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using WarehouseAggregate = global::ERP.Modules.Warehouse.Domain.Warehouses.Warehouse;

namespace ERP.Modules.Warehouse.IntegrationTests;

public class WarehouseRepositoryTests : IDisposable
{
    private readonly WarehouseDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithZones()
    {
        var repository = new WarehouseRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var warehouse = WarehouseAggregate.Create(tenantId, companyId, "wh-1", "Main Warehouse", WarehouseType.Main, ActorId);
        warehouse.AddZone("A1", "Zone A1", ActorId);

        repository.Add(warehouse);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(warehouse.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("WH-1");
        reloaded.Zones.Should().ContainSingle(z => z.Code == "A1");
    }

    [Fact]
    public async Task GetDefaultAsync_Should_ReturnTheDefaultWarehouse()
    {
        var repository = new WarehouseRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var warehouse = WarehouseAggregate.Create(Guid.NewGuid(), companyId, "wh-1", "Main Warehouse", WarehouseType.Main, ActorId);
        warehouse.Activate(ActorId);
        warehouse.MarkAsDefault(ActorId);

        repository.Add(warehouse);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await repository.GetDefaultAsync(companyId);

        result.Should().NotBeNull();
        result!.Code.Should().Be("WH-1");
    }

    [Fact]
    public async Task ArchivedWarehouse_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new WarehouseRepository(_factory.Context);
        var warehouse = WarehouseAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "wh-1", "Main Warehouse", WarehouseType.Main, ActorId);
        repository.Add(warehouse);
        await _factory.Context.SaveChangesAsync();

        warehouse.Activate(ActorId);
        warehouse.Deactivate(ActorId);
        warehouse.Archive(ActorId);
        repository.Update(warehouse);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(warehouse.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}

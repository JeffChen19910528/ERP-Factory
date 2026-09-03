using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Bins;

public class BinRepositoryTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _factory = new();
    private readonly BinRepository _repository;

    public BinRepositoryTests()
    {
        _repository = new BinRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var bin = Bin.Create(tenantId, companyId, warehouseId, "A-01-01-01", "A", "01", "01", "01", BinType.Storage, 100m, "EA", "note", actorId);
        _repository.Add(bin);
        await _factory.Context.SaveChangesAsync();

        var loaded = await _repository.GetByIdAsync(bin.Id);

        loaded.Should().NotBeNull();
        loaded!.Code.Should().Be("A-01-01-01");
        loaded.WarehouseId.Should().Be(warehouseId);
        loaded.CapacityMaxQuantity.Should().Be(100m);
    }

    [Fact]
    public async Task ExistsWithCodeInWarehouseAsync_Should_ScopeUniquenessPerWarehouse()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var warehouseA = Guid.NewGuid();
        var warehouseB = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var bin = Bin.Create(tenantId, companyId, warehouseA, "A-01-01-01", "A", "01", "01", "01", BinType.Storage, null, null, null, actorId);
        _repository.Add(bin);
        await _factory.Context.SaveChangesAsync();

        (await _repository.ExistsWithCodeInWarehouseAsync(warehouseA, "A-01-01-01")).Should().BeTrue();
        (await _repository.ExistsWithCodeInWarehouseAsync(warehouseB, "A-01-01-01")).Should().BeFalse();
    }

    [Fact]
    public async Task SoftDeletedBin_Should_Not_BeReturned_ByDefaultQuery()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var bin = Bin.Create(tenantId, companyId, warehouseId, "A-01-01-01", "A", "01", "01", "01", BinType.Storage, null, null, null, actorId);
        bin.Deactivate(actorId);
        bin.Delete(actorId);
        _repository.Add(bin);
        await _factory.Context.SaveChangesAsync();

        var loaded = await _repository.GetByIdAsync(bin.Id);

        loaded.Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}

using ERP.Modules.Inventory.Domain.Costing;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using CostingPolicyAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;
using CostLayerAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostLayer;
using CostAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;

namespace ERP.Modules.Inventory.IntegrationTests;

public class CostingRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task CostingPolicyRepository_Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new CostingPolicyRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        var policy = CostingPolicyAggregate.Create(Guid.NewGuid(), companyId, productId, warehouseId, CostingMethod.Fifo, null, ActorId);

        repository.Add(policy);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(policy.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Method.Should().Be(CostingMethod.Fifo);
    }

    [Fact]
    public async Task CostingPolicyRepository_GetByProductWarehouseAsync_Should_ReturnMatchingPolicy()
    {
        var repository = new CostingPolicyRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var policy = CostingPolicyAggregate.Create(Guid.NewGuid(), companyId, productId, warehouseId, CostingMethod.Average, null, ActorId);

        repository.Add(policy);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByProductWarehouseAsync(companyId, productId, warehouseId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(policy.Id);
    }

    [Fact]
    public async Task CostingPolicyRepository_Add_Should_Throw_When_DuplicateForSameProductWarehouseCompany()
    {
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        new CostingPolicyRepository(_factory.Context).Add(
            CostingPolicyAggregate.Create(Guid.NewGuid(), companyId, productId, warehouseId, CostingMethod.Fifo, null, ActorId));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        new CostingPolicyRepository(_factory.Context).Add(
            CostingPolicyAggregate.Create(Guid.NewGuid(), companyId, productId, warehouseId, CostingMethod.Average, null, ActorId));
        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task CostLayerRepository_GetByProductWarehouseAsync_Should_ReturnLayersOrderedByReceivedDate()
    {
        var repository = new CostLayerRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var referenceId = Guid.NewGuid();

        repository.Add(CostLayerAggregate.Create(
            Guid.NewGuid(), companyId, productId, warehouseId, null, 5m, 8m, new DateOnly(2026, 1, 5), "Purchase.GoodsReceipt", referenceId, ActorId));
        repository.Add(CostLayerAggregate.Create(
            Guid.NewGuid(), companyId, productId, warehouseId, null, 5m, 5m, new DateOnly(2026, 1, 1), "Purchase.GoodsReceipt", referenceId, ActorId));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var layers = await repository.GetByProductWarehouseAsync(companyId, productId, warehouseId);

        layers.Should().HaveCount(2);
        layers[0].ReceivedDate.Should().Be(new DateOnly(2026, 1, 1));
        layers[1].ReceivedDate.Should().Be(new DateOnly(2026, 1, 5));
    }

    [Fact]
    public async Task CostLayerRepository_RemoveAllForProductWarehouseAsync_Should_DeleteOnlyThatProductWarehouse()
    {
        var repository = new CostLayerRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var otherProductId = Guid.NewGuid();
        var referenceId = Guid.NewGuid();

        repository.Add(CostLayerAggregate.Create(
            Guid.NewGuid(), companyId, productId, warehouseId, null, 5m, 8m, new DateOnly(2026, 1, 1), "Purchase.GoodsReceipt", referenceId, ActorId));
        repository.Add(CostLayerAggregate.Create(
            Guid.NewGuid(), companyId, otherProductId, warehouseId, null, 5m, 8m, new DateOnly(2026, 1, 1), "Purchase.GoodsReceipt", referenceId, ActorId));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        await repository.RemoveAllForProductWarehouseAsync(companyId, productId, warehouseId);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByProductWarehouseAsync(companyId, productId, warehouseId)).Should().BeEmpty();
        (await repository.GetByProductWarehouseAsync(companyId, otherProductId, warehouseId)).Should().HaveCount(1);
    }

    [Fact]
    public async Task CostAdjustmentRepository_SearchByProductWarehouseAsync_Should_ReturnMatchingAdjustments_NewestFirst()
    {
        var repository = new CostAdjustmentRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        repository.Add(CostAdjustmentAggregate.Create(
            Guid.NewGuid(), companyId, productId, warehouseId, -10m, "Damage", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), ActorId));
        repository.Add(CostAdjustmentAggregate.Create(
            Guid.NewGuid(), companyId, productId, warehouseId, 20m, "Correction", new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero), ActorId));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.SearchByProductWarehouseAsync(companyId, productId, warehouseId);

        results.Should().HaveCount(2);
        results[0].Reason.Should().Be("Correction");
        results[1].Reason.Should().Be("Damage");
    }

    [Fact]
    public async Task CurrencyId_Should_RoundTrip_ThroughEfPersistence_ForAllThreeAggregates()
    {
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var referenceId = Guid.NewGuid();
        var currencyId = Guid.NewGuid();

        var policyRepository = new CostingPolicyRepository(_factory.Context);
        var layerRepository = new CostLayerRepository(_factory.Context);
        var adjustmentRepository = new CostAdjustmentRepository(_factory.Context);

        var policy = CostingPolicyAggregate.Create(Guid.NewGuid(), companyId, productId, warehouseId, CostingMethod.Fifo, null, ActorId, currencyId);
        policyRepository.Add(policy);

        var layer = CostLayerAggregate.Create(
            Guid.NewGuid(), companyId, productId, warehouseId, null, 5m, 8m, new DateOnly(2026, 1, 1), "Purchase.GoodsReceipt", referenceId, ActorId, currencyId);
        layerRepository.Add(layer);

        var adjustment = CostAdjustmentAggregate.Create(
            Guid.NewGuid(), companyId, productId, warehouseId, -10m, "Damage", DateTimeOffset.UtcNow, ActorId, currencyId);
        adjustmentRepository.Add(adjustment);

        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await policyRepository.GetByIdAsync(policy.Id))!.CurrencyId.Should().Be(currencyId);
        (await layerRepository.GetByIdAsync(layer.Id))!.CurrencyId.Should().Be(currencyId);
        (await adjustmentRepository.GetByIdAsync(adjustment.Id))!.CurrencyId.Should().Be(currencyId);
    }
}

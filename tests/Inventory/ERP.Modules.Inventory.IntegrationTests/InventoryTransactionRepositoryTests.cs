using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using InventoryTransactionAggregate = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransaction;

namespace ERP.Modules.Inventory.IntegrationTests;

public class InventoryTransactionRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static InventoryTransactionAggregate CreateReceipt(Guid companyId, Guid productId, Guid warehouseId, string referenceType, Guid referenceId) =>
        InventoryTransactionAggregate.CreateReceipt(
            Guid.NewGuid(), companyId, productId, warehouseId, 10m, "LOT-1", null, null,
            DateOnly.FromDateTime(DateTime.UtcNow), referenceType, referenceId, "remark", ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new InventoryTransactionRepository(_factory.Context);
        var transaction = CreateReceipt(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Purchase.GoodsReceipt", Guid.NewGuid());

        repository.Add(transaction);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(transaction.Id);

        reloaded.Should().NotBeNull();
        reloaded!.ReferenceType.Should().Be("Purchase.GoodsReceipt");
        reloaded.Quantity.Should().Be(10m);
    }

    [Fact]
    public async Task GetByReferenceAsync_Should_FindExactMatch_ButNotCrossProductOrWarehouse()
    {
        var repository = new InventoryTransactionRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var referenceId = Guid.NewGuid();

        var transaction = CreateReceipt(companyId, productId, warehouseId, "Purchase.GoodsReceipt", referenceId);
        repository.Add(transaction);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByReferenceAsync(companyId, "Purchase.GoodsReceipt", referenceId, productId, warehouseId);
        found.Should().NotBeNull();

        var notFoundOtherProduct = await repository.GetByReferenceAsync(companyId, "Purchase.GoodsReceipt", referenceId, Guid.NewGuid(), warehouseId);
        notFoundOtherProduct.Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}

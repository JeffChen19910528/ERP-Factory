using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using BatchAggregate = global::ERP.Modules.Inventory.Domain.Batches.Batch;

namespace ERP.Modules.Inventory.IntegrationTests;

public class BatchRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static BatchAggregate NewBatch(Guid companyId, Guid productId, string batchNumber) =>
        BatchAggregate.Create(Guid.NewGuid(), companyId, productId, batchNumber, null, new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), "SUP-1", "remark", ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new BatchRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var batch = NewBatch(companyId, productId, "BATCH-1");

        repository.Add(batch);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(batch.Id);

        reloaded.Should().NotBeNull();
        reloaded!.BatchNumber.Should().Be("BATCH-1");
        reloaded.SupplierBatchNumber.Should().Be("SUP-1");
    }

    [Fact]
    public async Task GetByBatchNumberAsync_Should_ReturnMatchingBatch()
    {
        var repository = new BatchRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var batch = NewBatch(companyId, productId, "BATCH-2");

        repository.Add(batch);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByBatchNumberAsync(companyId, productId, "BATCH-2");

        found.Should().NotBeNull();
        found!.Id.Should().Be(batch.Id);
    }

    [Fact]
    public async Task Add_Should_Throw_When_DuplicateBatchNumber_ForSameProductAndCompany()
    {
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var repository = new BatchRepository(_factory.Context);

        repository.Add(NewBatch(companyId, productId, "BATCH-3"));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        new BatchRepository(_factory.Context).Add(NewBatch(companyId, productId, "BATCH-3"));
        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var batch = NewBatch(Guid.NewGuid(), Guid.NewGuid(), "BATCH-4");
        new BatchRepository(_factory.Context).Add(batch);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new BatchRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(batch.Id);
        tracked.Should().NotBeNull();

        tracked!.Quarantine(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(BatchAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

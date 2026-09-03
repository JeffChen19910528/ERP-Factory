using ERP.Modules.Inventory.Domain.StockTransfers;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using StockTransferAggregate = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;

namespace ERP.Modules.Inventory.IntegrationTests;

public class StockTransferRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static StockTransferAggregate NewTransfer(Guid companyId, string code) =>
        StockTransferAggregate.Create(
            Guid.NewGuid(), companyId, code, Guid.NewGuid(), Guid.NewGuid(), "Rebalancing stock", new DateOnly(2026, 7, 20),
            ActorId, "Alice", "remark",
            [new StockTransferLineInput(Guid.NewGuid(), "LOT-1", "BATCH-1", "ZONE-A", "ZONE-B", 5m, null)], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new StockTransferRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var transfer = NewTransfer(companyId, "trf-1");

        repository.Add(transfer);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(transfer.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("TRF-1");
        reloaded.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnMatchingTransfer()
    {
        var repository = new StockTransferRepository(_factory.Context);
        var transfer = NewTransfer(Guid.NewGuid(), "trf-2");
        transfer.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        transfer.AttachWorkflowInstance(workflowInstanceId, ActorId);

        repository.Add(transfer);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(transfer.Id);
    }

    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var transfer = NewTransfer(Guid.NewGuid(), "trf-3");
        new StockTransferRepository(_factory.Context).Add(transfer);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new StockTransferRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(transfer.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(StockTransferAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

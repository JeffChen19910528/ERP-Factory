using ERP.Modules.Inventory.Domain.StockAdjustments;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using StockAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;

namespace ERP.Modules.Inventory.IntegrationTests;

public class StockAdjustmentRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static StockAdjustmentAggregate NewAdjustment(Guid companyId, string code) =>
        StockAdjustmentAggregate.Create(
            Guid.NewGuid(), companyId, code, "Damaged in warehouse", null, null, ActorId, "Alice", "remark",
            [new StockAdjustmentLineInput(Guid.NewGuid(), Guid.NewGuid(), "LOT-1", "BATCH-1", StockAdjustmentDirection.Positive, 5m, null)],
            ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new StockAdjustmentRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var adjustment = NewAdjustment(companyId, "adj-1");

        repository.Add(adjustment);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(adjustment.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("ADJ-1");
        reloaded.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnMatchingAdjustment()
    {
        var repository = new StockAdjustmentRepository(_factory.Context);
        var adjustment = NewAdjustment(Guid.NewGuid(), "adj-2");
        adjustment.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        adjustment.AttachWorkflowInstance(workflowInstanceId, ActorId);

        repository.Add(adjustment);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(adjustment.Id);
    }

    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var adjustment = NewAdjustment(Guid.NewGuid(), "adj-3");
        new StockAdjustmentRepository(_factory.Context).Add(adjustment);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new StockAdjustmentRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(adjustment.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(StockAdjustmentAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

using ERP.Modules.Purchase.Domain.PurchaseReturns;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using PurchaseReturnAggregate = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;

namespace ERP.Modules.Purchase.IntegrationTests;

public class PurchaseReturnRepositoryTests : IDisposable
{
    private readonly PurchaseDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static PurchaseReturnAggregate NewReturn(Guid companyId, string code) =>
        PurchaseReturnAggregate.Create(
            Guid.NewGuid(), companyId, code, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Damaged in transit",
            new DateOnly(2026, 8, 1), "remark",
            [new PurchaseReturnLineInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4m, "LOT-1", "BATCH-1", null)],
            ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new PurchaseReturnRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var purchaseReturn = NewReturn(companyId, "ret-1");

        repository.Add(purchaseReturn);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(purchaseReturn.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("RET-1");
        reloaded.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnMatchingReturn()
    {
        var repository = new PurchaseReturnRepository(_factory.Context);
        var purchaseReturn = NewReturn(Guid.NewGuid(), "ret-2");
        purchaseReturn.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        purchaseReturn.AttachWorkflowInstance(workflowInstanceId, ActorId);

        repository.Add(purchaseReturn);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(purchaseReturn.Id);
    }

    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var purchaseReturn = NewReturn(Guid.NewGuid(), "ret-3");
        new PurchaseReturnRepository(_factory.Context).Add(purchaseReturn);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new PurchaseReturnRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(purchaseReturn.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(PurchaseReturnAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

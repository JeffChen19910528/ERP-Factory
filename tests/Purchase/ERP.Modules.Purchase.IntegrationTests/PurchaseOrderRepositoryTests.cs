using ERP.Modules.Purchase.Domain.PurchaseOrders;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using PurchaseOrderAggregate = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;

namespace ERP.Modules.Purchase.IntegrationTests;

public class PurchaseOrderRepositoryTests : IDisposable
{
    private readonly PurchaseDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static PurchaseOrderAggregate NewOrder(Guid companyId, string code, Guid? workflowInstanceId = null) =>
        PurchaseOrderAggregate.Create(
            Guid.NewGuid(), companyId, code, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Jane Buyer",
            Guid.NewGuid(), 1.0m, new DateOnly(2026, 2, 1), "FOB", "Net 30", "remark",
            [new PurchaseOrderLineInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5m, 10m, 0m, null)], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new PurchaseOrderRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var order = NewOrder(companyId, "po-1");

        repository.Add(order);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(order.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("PO-1");
        reloaded.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnMatchingOrder()
    {
        var repository = new PurchaseOrderRepository(_factory.Context);
        var order = NewOrder(Guid.NewGuid(), "po-2");
        order.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        order.AttachWorkflowInstance(workflowInstanceId, ActorId);

        repository.Add(order);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(order.Id);
    }

    /// <summary>Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion) works for
    /// PurchaseOrder, mirroring SupplierQuotationRepositoryTests' own equivalent test.</summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var order = NewOrder(Guid.NewGuid(), "po-3");
        new PurchaseOrderRepository(_factory.Context).Add(order);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new PurchaseOrderRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(order.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(PurchaseOrderAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

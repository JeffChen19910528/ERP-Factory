using ERP.Modules.Purchase.Domain.GoodsReceipts;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using GoodsReceiptAggregate = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;

namespace ERP.Modules.Purchase.IntegrationTests;

public class GoodsReceiptRepositoryTests : IDisposable
{
    private readonly PurchaseDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static GoodsReceiptAggregate NewReceipt(Guid companyId, string code) =>
        GoodsReceiptAggregate.Create(
            Guid.NewGuid(), companyId, code, Guid.NewGuid(), Guid.NewGuid(), "Rita Receiver",
            new DateOnly(2026, 7, 20), "remark",
            [new GoodsReceiptLineInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5m, "LOT-1", null, ["SN-1", "SN-2"], null)],
            ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLinesAndSerialNumbers()
    {
        var repository = new GoodsReceiptRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var receipt = NewReceipt(companyId, "gr-1");

        repository.Add(receipt);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(receipt.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("GR-1");
        reloaded.Lines.Should().ContainSingle();
        reloaded.Lines.Single().SerialNumbers.Should().Equal("SN-1", "SN-2");
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnMatchingReceipt()
    {
        var repository = new GoodsReceiptRepository(_factory.Context);
        var receipt = NewReceipt(Guid.NewGuid(), "gr-2");
        receipt.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        receipt.AttachWorkflowInstance(workflowInstanceId, ActorId);

        repository.Add(receipt);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(receipt.Id);
    }

    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var receipt = NewReceipt(Guid.NewGuid(), "gr-3");
        new GoodsReceiptRepository(_factory.Context).Add(receipt);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new GoodsReceiptRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(receipt.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(GoodsReceiptAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

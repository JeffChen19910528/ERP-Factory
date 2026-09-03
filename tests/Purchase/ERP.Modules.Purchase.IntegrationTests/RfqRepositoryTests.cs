using ERP.Modules.Purchase.Domain.Rfqs;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using RfqAggregate = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;

namespace ERP.Modules.Purchase.IntegrationTests;

public class RfqRepositoryTests : IDisposable
{
    private readonly PurchaseDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static RfqAggregate NewRfq(Guid companyId, string code) =>
        RfqAggregate.Create(
            Guid.NewGuid(), companyId, code, new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), "remark",
            [Guid.NewGuid()], [new RfqLineInput(Guid.NewGuid(), "Widgets", 5m, Guid.NewGuid())], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLinesSourceRequestsAndSuppliers()
    {
        var repository = new RfqRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var rfq = NewRfq(companyId, "rfq-1");
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);

        repository.Add(rfq);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(rfq.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("RFQ-1");
        reloaded.Lines.Should().ContainSingle();
        reloaded.SourceRequests.Should().ContainSingle();
        reloaded.Suppliers.Should().ContainSingle();
    }

    [Fact]
    public async Task Update_Should_PersistNewlyInvitedSupplier_OnAlreadyTrackedAggregate()
    {
        var repository = new RfqRepository(_factory.Context);
        var rfq = NewRfq(Guid.NewGuid(), "rfq-2");
        repository.Add(rfq);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(rfq.Id);
        var newSupplierId = Guid.NewGuid();
        tracked!.InviteSupplier(newSupplierId, DateTimeOffset.UtcNow, ActorId);
        repository.Update(tracked);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(rfq.Id);
        reloaded!.Suppliers.Should().ContainSingle(s => s.SupplierId == newSupplierId);
    }

    [Fact]
    public async Task Update_Should_PersistSupplierRemoval()
    {
        var repository = new RfqRepository(_factory.Context);
        var rfq = NewRfq(Guid.NewGuid(), "rfq-3");
        var supplierId = Guid.NewGuid();
        rfq.InviteSupplier(supplierId, DateTimeOffset.UtcNow, ActorId);
        repository.Add(rfq);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(rfq.Id);
        tracked!.RemoveSupplier(supplierId, ActorId);
        repository.Update(tracked);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(rfq.Id);
        reloaded!.Suppliers.Should().BeEmpty();
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new RfqRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        repository.Add(NewRfq(companyId1, "rfq-4"));
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "RFQ-4")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "RFQ-4")).Should().BeFalse();
    }

    /// <summary>Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion) works for Rfq, mirroring PurchaseRequestRepositoryTests' own equivalent test.</summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var rfq = NewRfq(Guid.NewGuid(), "rfq-5");
        new RfqRepository(_factory.Context).Add(rfq);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new RfqRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(rfq.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(RfqAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

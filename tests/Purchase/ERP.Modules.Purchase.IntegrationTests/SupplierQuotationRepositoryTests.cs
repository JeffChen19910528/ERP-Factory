using ERP.Modules.Purchase.Domain.SupplierQuotations;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using SupplierQuotationAggregate = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;

namespace ERP.Modules.Purchase.IntegrationTests;

public class SupplierQuotationRepositoryTests : IDisposable
{
    private readonly PurchaseDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static SupplierQuotationAggregate NewQuotation(Guid companyId, string code, Guid? rfqId = null) =>
        SupplierQuotationAggregate.Create(
            Guid.NewGuid(), companyId, code, rfqId ?? Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1.0m,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), 7, "FOB", "Net 30", "remark",
            [new SupplierQuotationLineInput(Guid.NewGuid(), 5m, 10m, 0m, null)], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new SupplierQuotationRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var quotation = NewQuotation(companyId, "sq-1");

        repository.Add(quotation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(quotation.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("SQ-1");
        reloaded.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new SupplierQuotationRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        repository.Add(NewQuotation(companyId1, "sq-2"));
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "SQ-2")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "SQ-2")).Should().BeFalse();
    }

    [Fact]
    public async Task GetByRfqIdAsync_Should_ReturnAllQuotationsForThatRfq()
    {
        var repository = new SupplierQuotationRepository(_factory.Context);
        var rfqId = Guid.NewGuid();

        repository.Add(NewQuotation(Guid.NewGuid(), "sq-3", rfqId));
        repository.Add(NewQuotation(Guid.NewGuid(), "sq-4", rfqId));
        repository.Add(NewQuotation(Guid.NewGuid(), "sq-5", Guid.NewGuid()));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByRfqIdAsync(rfqId);

        found.Should().HaveCount(2);
    }

    /// <summary>Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion) works for
    /// SupplierQuotation, mirroring RfqRepositoryTests' own equivalent test.</summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var quotation = NewQuotation(Guid.NewGuid(), "sq-6");
        new SupplierQuotationRepository(_factory.Context).Add(quotation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new SupplierQuotationRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(quotation.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(SupplierQuotationAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

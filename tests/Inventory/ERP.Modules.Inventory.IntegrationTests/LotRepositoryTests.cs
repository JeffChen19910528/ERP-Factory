using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using LotAggregate = global::ERP.Modules.Inventory.Domain.Lots.Lot;

namespace ERP.Modules.Inventory.IntegrationTests;

public class LotRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static LotAggregate NewLot(Guid companyId, Guid productId, string lotNumber) =>
        LotAggregate.Create(Guid.NewGuid(), companyId, productId, lotNumber, new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), "SUP-1", "remark", ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new LotRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var lot = NewLot(companyId, productId, "LOT-1");

        repository.Add(lot);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(lot.Id);

        reloaded.Should().NotBeNull();
        reloaded!.LotNumber.Should().Be("LOT-1");
        reloaded.SupplierLotNumber.Should().Be("SUP-1");
    }

    [Fact]
    public async Task GetByLotNumberAsync_Should_ReturnMatchingLot()
    {
        var repository = new LotRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var lot = NewLot(companyId, productId, "LOT-2");

        repository.Add(lot);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByLotNumberAsync(companyId, productId, "LOT-2");

        found.Should().NotBeNull();
        found!.Id.Should().Be(lot.Id);
    }

    [Fact]
    public async Task Add_Should_Throw_When_DuplicateLotNumber_ForSameProductAndCompany()
    {
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var repository = new LotRepository(_factory.Context);

        repository.Add(NewLot(companyId, productId, "LOT-3"));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        new LotRepository(_factory.Context).Add(NewLot(companyId, productId, "LOT-3"));
        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var lot = NewLot(Guid.NewGuid(), Guid.NewGuid(), "LOT-4");
        new LotRepository(_factory.Context).Add(lot);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new LotRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(lot.Id);
        tracked.Should().NotBeNull();

        tracked!.Quarantine(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(LotAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}

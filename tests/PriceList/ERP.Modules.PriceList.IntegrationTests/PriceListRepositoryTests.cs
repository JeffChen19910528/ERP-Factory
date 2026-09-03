using ERP.Modules.PriceList.Domain.PriceLists;
using ERP.Modules.PriceList.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using PriceListAggregate = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;

namespace ERP.Modules.PriceList.IntegrationTests;

public class PriceListRepositoryTests : IDisposable
{
    private readonly PriceListDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithItems()
    {
        var repository = new PriceListRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var priceList = PriceListAggregate.Create(
            tenantId, companyId, "std-2026", "Standard 2026", PriceListType.Sales, Guid.NewGuid(), new DateOnly(2026, 1, 1), null, ActorId);
        priceList.AddItem(productId, 100m, 0, ActorId);

        repository.Add(priceList);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(priceList.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("STD-2026");
        reloaded.Items.Should().ContainSingle(i => i.ProductId == productId && i.UnitPrice == 100m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new PriceListRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var priceList = PriceListAggregate.Create(
            Guid.NewGuid(), companyId1, "std-2026", "Standard 2026", PriceListType.Sales, Guid.NewGuid(), new DateOnly(2026, 1, 1), null, ActorId);
        repository.Add(priceList);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "STD-2026")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "STD-2026")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedPriceList_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new PriceListRepository(_factory.Context);
        var priceList = PriceListAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "std-2026", "Standard 2026", PriceListType.Sales, Guid.NewGuid(), new DateOnly(2026, 1, 1), null, ActorId);
        repository.Add(priceList);
        await _factory.Context.SaveChangesAsync();

        priceList.Activate(ActorId);
        priceList.Deactivate(ActorId);
        priceList.Archive(ActorId);
        repository.Update(priceList);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(priceList.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}

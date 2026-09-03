using ERP.Modules.PriceList.Domain.PriceLists;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using PriceListAggregate = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;

namespace ERP.Modules.PriceList.UnitTests.Domain;

public class PriceListTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static PriceListAggregate CreatePriceList() =>
        PriceListAggregate.Create(
            TenantId, CompanyId, "std-2026", "Standard 2026", PriceListType.Sales, CurrencyId,
            new DateOnly(2026, 1, 1), null, ActorId);

    [Fact]
    public void Create_Should_CreateDraftPriceList()
    {
        var priceList = CreatePriceList();

        priceList.Code.Should().Be("STD-2026");
        priceList.Status.Should().Be(PriceListStatus.Draft);
        priceList.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "PriceListCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_EffectiveToBeforeEffectiveFrom()
    {
        var act = () => PriceListAggregate.Create(
            TenantId, CompanyId, "std-2026", "Standard 2026", PriceListType.Sales, CurrencyId,
            new DateOnly(2026, 6, 1), new DateOnly(2026, 1, 1), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PRICE_LIST_EFFECTIVE_RANGE_INVALID");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var priceList = CreatePriceList();

        priceList.Activate(ActorId);
        priceList.Status.Should().Be(PriceListStatus.Active);
        priceList.IsUsable(new DateOnly(2026, 3, 1)).Should().BeTrue();

        priceList.Deactivate(ActorId);
        priceList.Status.Should().Be(PriceListStatus.Inactive);

        priceList.Archive(ActorId);
        priceList.Status.Should().Be(PriceListStatus.Archived);
        priceList.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void AddItem_Should_Throw_When_Duplicate()
    {
        var priceList = CreatePriceList();
        var productId = Guid.NewGuid();
        priceList.AddItem(productId, 100m, 0, ActorId);

        var act = () => priceList.AddItem(productId, 90m, 0, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PRICE_LIST_ITEM_DUPLICATE");
    }

    [Fact]
    public void GetPrice_Should_ReturnBestQuantityBreak()
    {
        var priceList = CreatePriceList();
        var productId = Guid.NewGuid();
        priceList.AddItem(productId, 100m, 0, ActorId);
        priceList.AddItem(productId, 90m, 10, ActorId);
        priceList.AddItem(productId, 80m, 100, ActorId);

        priceList.GetPrice(productId, 5)!.UnitPrice.Should().Be(100m);
        priceList.GetPrice(productId, 50)!.UnitPrice.Should().Be(90m);
        priceList.GetPrice(productId, 500)!.UnitPrice.Should().Be(80m);
    }

    [Fact]
    public void GetPrice_Should_ReturnNull_When_NoItemForProduct()
    {
        var priceList = CreatePriceList();

        priceList.GetPrice(Guid.NewGuid(), 5).Should().BeNull();
    }

    [Fact]
    public void ChangeItemPrice_Should_UpdatePrice()
    {
        var priceList = CreatePriceList();
        var productId = Guid.NewGuid();
        priceList.AddItem(productId, 100m, 0, ActorId);

        priceList.ChangeItemPrice(productId, 0, 95m, ActorId);

        priceList.GetPrice(productId, 1)!.UnitPrice.Should().Be(95m);
    }

    [Fact]
    public void ChangeItemPrice_Should_Throw_When_ItemNotFound()
    {
        var priceList = CreatePriceList();

        var act = () => priceList.ChangeItemPrice(Guid.NewGuid(), 0, 95m, ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }
}

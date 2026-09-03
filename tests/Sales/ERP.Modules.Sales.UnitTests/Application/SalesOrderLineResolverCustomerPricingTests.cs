using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.CustomerPrices.Services;
using ERP.Modules.Sales.Application.Promotions.Services;
using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using ERP.Modules.Sales.Application.SalesOrders.Services;
using FluentAssertions;
using Moq;
using Xunit;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// The true end-to-end-style test the feature's test plan asked for: proves a Customer Pricing rule
/// changes the *computed line price actually stored on the Sales Order line* during order creation - not
/// merely that ICustomerPricingResolver.ResolveAsync was called. Exercises the real
/// SalesOrderLineResolver.AddResolvedLineAsync (the additive integration point in SalesOrderLineResolver.cs),
/// with every cross-module port mocked except the resolver's own PriceList-override-versus-Customer-
/// Pricing-override arithmetic, which is real production code.
/// </summary>
public class SalesOrderLineResolverCustomerPricingTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid PriceListId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private static SalesOrderAggregate CreateDraftOrder() =>
        SalesOrderAggregate.Create(
            TenantId, CompanyId, "SO-2026-000099", CustomerId, WarehouseId, CurrencyId, PriceListId, 1.0m,
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 10), null, null, null, null, null, ActorId);

    private static Mock<IProductValidationService> ActiveSaleableProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(p => p.GetAsync(ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductValidationResult(true, true, true));
        return mock;
    }

    [Fact]
    public async Task AddResolvedLineAsync_Should_UsePriceListPrice_When_NoCustomerPricingOverrideMatches()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var customerPricing = new Mock<ICustomerPricingResolver>();
        customerPricing.Setup(c => c.ResolveAsync(CustomerId, ProductId, 10m, "Standard", null, CurrencyId, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerPricingResolution?)null);

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(
                CompanyId, It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PromotionResolution?)null);

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, customerPricing.Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, null, null, null), "Standard", ActorId, CancellationToken.None);

        order.Lines.Single().UnitPrice.Should().Be(100m);
    }

    [Fact]
    public async Task AddResolvedLineAsync_Should_OverrideWithCustomerPricingFixedPrice_When_RuleEngineMatches()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var customerPricing = new Mock<ICustomerPricingResolver>();
        customerPricing.Setup(c => c.ResolveAsync(CustomerId, ProductId, 10m, "VIP", null, CurrencyId, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerPricingResolution(72m, null));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(
                CompanyId, It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PromotionResolution?)null);

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, customerPricing.Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, null, null, null), "VIP", ActorId, CancellationToken.None);

        order.Lines.Single().UnitPrice.Should().Be(72m, "the Customer Pricing rule's UnitPrice action must win over the PriceList-resolved price");
    }

    [Fact]
    public async Task AddResolvedLineAsync_Should_ApplyCustomerPricingDiscount_OnTopOfPriceListPrice_When_RuleEngineMatches()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(200m);

        var customerPricing = new Mock<ICustomerPricingResolver>();
        customerPricing.Setup(c => c.ResolveAsync(CustomerId, ProductId, 10m, "Distributor", null, CurrencyId, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerPricingResolution(null, 25m));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(
                CompanyId, It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PromotionResolution?)null);

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, customerPricing.Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, null, null, null), "Distributor", ActorId, CancellationToken.None);

        order.Lines.Single().UnitPrice.Should().Be(150m, "200 list price with a 25% Customer Pricing discount applied on top must resolve to 150");
    }

    /// <summary>
    /// Tax Integration verification (this iteration's point 3): proves TaxAmount is still computed
    /// correctly on a line whose UnitPrice was overridden by a Customer Pricing rule. Reading
    /// SalesOrderLineResolver.AddResolvedLineAsync top-to-bottom shows Tax is a *separate, later* step:
    /// order.AddLine(...) is called with whatever unitPrice Customer Pricing already overrode (line 76),
    /// which computes LineTotal = Quantity * UnitPrice * (1 - Discount/100) inside SalesOrderLine itself;
    /// only afterward does ITaxProfileService.GetRateAsOfAsync run and order.ApplyLineTax(addedLine.Id,
    /// addedLine.LineTotal * rate, actorId) get called against that already-added line's own LineTotal
    /// (lines 78-96). Tax calculation never re-reads or re-derives UnitPrice/discount logic itself - it
    /// operates purely on the persisted LineTotal - so a Customer Pricing override "just works" for Tax
    /// with no code change required. This test exercises that real path end-to-end (only the cross-module
    /// ports are mocked) rather than merely asserting the design on paper.
    /// </summary>
    [Fact]
    public async Task AddResolvedLineAsync_Should_ComputeTaxAmount_OnTopOfCustomerPricingOverriddenUnitPrice()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();
        var taxProfileId = Guid.NewGuid();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var customerPricing = new Mock<ICustomerPricingResolver>();
        customerPricing.Setup(c => c.ResolveAsync(CustomerId, ProductId, 10m, "VIP", null, CurrencyId, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerPricingResolution(72m, null));

        var taxProfile = new Mock<ITaxProfileService>();
        taxProfile.Setup(t => t.GetAsync(taxProfileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxProfileValidationResult(Exists: true, IsActive: true));
        taxProfile.Setup(t => t.GetRateAsOfAsync(taxProfileId, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0.1m);

        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(
                CompanyId, It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PromotionResolution?)null);

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, customerPricing.Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, taxProfileId, null, null), "VIP", ActorId, CancellationToken.None);

        var line = order.Lines.Single();
        line.UnitPrice.Should().Be(72m, "the Customer Pricing rule's UnitPrice action must still win over the PriceList-resolved price");
        line.LineTotal.Should().Be(720m, "LineTotal = Quantity(10) * the Customer-Pricing-overridden UnitPrice(72) with no line discount");
        line.TaxAmount.Should().Be(72m, "TaxAmount = LineTotal(720) * the Tax Profile's 10% rate-as-of, computed on the already-overridden LineTotal");
    }
}

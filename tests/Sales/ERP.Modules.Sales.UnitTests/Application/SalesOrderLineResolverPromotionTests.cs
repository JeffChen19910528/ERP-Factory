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
/// The true end-to-end-style test this feature's test plan asked for: proves a Promotion actually changes
/// the *computed line UnitPrice/DiscountPercentage stored on the Sales Order line* during order creation -
/// not merely that IPromotionResolver.ResolveAsync was called. Exercises the real
/// SalesOrderLineResolver.AddResolvedLineAsync (the additive integration point added by this feature),
/// with every cross-module port mocked except the resolver's own Promotion-application arithmetic and the
/// discount-ceiling-check-now-includes-Promotion fix, both of which are real production code. Mirrors
/// SalesOrderLineResolverCustomerPricingTests' own style.
/// </summary>
public class SalesOrderLineResolverPromotionTests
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
            TenantId, CompanyId, "SO-2026-000199", CustomerId, WarehouseId, CurrencyId, PriceListId, 1.0m,
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 10), null, null, null, null, null, ActorId);

    private static Mock<IProductValidationService> ActiveSaleableProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(p => p.GetAsync(ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductValidationResult(true, true, true));
        return mock;
    }

    private static Mock<ICustomerPricingResolver> NoCustomerPricing()
    {
        var mock = new Mock<ICustomerPricingResolver>();
        mock.Setup(c => c.ResolveAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<Guid>(),
                It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerPricingResolution?)null);
        return mock;
    }

    [Fact]
    public async Task AddResolvedLineAsync_Should_ApplyPercentagePromotionDiscount_OnTopOfPriceListPrice()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(200m);

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(CompanyId, CustomerId, ProductId, 10m, "Standard", null, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionResolution(20m, null, null, null));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, NoCustomerPricing().Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, null, null, null), "Standard", ActorId, CancellationToken.None);

        var line = order.Lines.Single();
        line.UnitPrice.Should().Be(160m, "200 list price with a 20% Promotion discount applied must resolve to 160");
        line.DiscountPercentage.Value.Should().Be(
            0m,
            "Percentage/FixedAmount Promotion discounts are baked directly into UnitPrice, not folded into " +
            "DiscountPercentage too - DiscountPercentage still applies on top of UnitPrice at LineTotal time, " +
            "so folding it in here as well would double-discount the line");
        line.LineTotal.Should().Be(1600m, "10 * 160 with no further DiscountPercentage applied - the 20% is only ever applied once, to UnitPrice");
    }

    [Fact]
    public async Task AddResolvedLineAsync_Should_ApplyFixedAmountPromotionDiscount_OnUnitPrice()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(CompanyId, CustomerId, ProductId, 10m, "Standard", null, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionResolution(null, 15m, null, null));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, NoCustomerPricing().Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, null, null, null), "Standard", ActorId, CancellationToken.None);

        var line = order.Lines.Single();
        line.UnitPrice.Should().Be(85m, "100 list price with a 15 FixedAmount Promotion discount applied must resolve to 85");
        line.DiscountPercentage.Value.Should().Be(0m, "the FixedAmount discount is baked into UnitPrice only, never folded into DiscountPercentage too");
        line.LineTotal.Should().Be(850m, "10 * 85 with no further DiscountPercentage applied");
    }

    /// <summary>
    /// Buy 3 Get 1 Free bought in quantity 8 (two full bundles of 4) means 2 of the 8 units are free -
    /// represented as a blended 25% line-level discount rather than a second order line, because
    /// SalesOrder.AddLine forbids two lines for the same Product (see Promotion.cs's own doc comment).
    /// </summary>
    [Fact]
    public async Task AddResolvedLineAsync_Should_ApplyBuyXGetYAsBlendedLineDiscount_When_QuantityCoversFullBundles()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 8m, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(CompanyId, CustomerId, ProductId, 8m, "Standard", null, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionResolution(null, null, 3, 1));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, NoCustomerPricing().Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 8m, null, 0m, null, null, null), "Standard", ActorId, CancellationToken.None);

        var line = order.Lines.Single();
        line.UnitPrice.Should().Be(100m, "Buy-X-Get-Y never changes UnitPrice itself, only the effective discount");
        line.DiscountPercentage.Value.Should().Be(25m, "2 free units out of 8 ordered (two Buy-3-Get-1 bundles) is a 25% blended discount");
        line.LineTotal.Should().Be(600m, "8 * 100 * (1 - 25%) = 600, i.e. the customer effectively pays for 6 units");
    }

    [Fact]
    public async Task AddResolvedLineAsync_Should_NotApplyBuyXGetY_When_QuantityBelowBundleSize()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 2m, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(CompanyId, CustomerId, ProductId, 2m, "Standard", null, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionResolution(null, null, 3, 1));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, NoCustomerPricing().Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 2m, null, 0m, null, null, null), "Standard", ActorId, CancellationToken.None);

        var line = order.Lines.Single();
        line.DiscountPercentage.Value.Should().Be(0m, "2 units never reaches a full Buy-3-Get-1 (bundle size 4) bundle, so no free goods apply");
    }

    /// <summary>Proves the discount-ceiling bypass this feature's design review found in Customer Pricing
    /// (see SalesOrderLineResolver.cs's own doc comment) is fixed for Promotion too: a Promotion discount
    /// large enough to blow the combined ceiling must still be rejected, not silently applied.</summary>
    [Fact]
    public async Task AddResolvedLineAsync_Should_PassPromotionDiscount_IntoCeilingCheck()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(200m);

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(CompanyId, CustomerId, ProductId, 10m, "Standard", null, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionResolution(40m, null, null, null));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();
        discountPolicy.Setup(d => d.Evaluate("Standard", 40m, order.DocumentDiscountPercentage.Value)).Verifiable();

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, NoCustomerPricing().Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, null, null, null), "Standard", ActorId, CancellationToken.None);

        discountPolicy.Verify();
    }

    /// <summary>
    /// Cross-aggregate interaction test this review's checklist explicitly asked for: Customer Pricing and
    /// Promotion both resolving for the *same* line simultaneously. Proves (1) both discounts compound onto
    /// UnitPrice correctly (200 list -> 180 after a 10% Customer Pricing discount -> 153 after a further 15%
    /// Promotion discount), (2) the line's own DiscountPercentage field stays 0 (both discounts are baked
    /// into UnitPrice, matching the no-double-discount fix verified above), and (3) the ceiling check
    /// receives the *combined* 25% (10% Customer Pricing + 15% Promotion) - not just one of the two sources
    /// - closing the gap where only single-source tests existed for the ceiling check.
    /// </summary>
    [Fact]
    public async Task AddResolvedLineAsync_Should_CombineCustomerPricingAndPromotionDiscounts_IntoCeilingCheck_AndFinalPrice()
    {
        var order = CreateDraftOrder();
        var product = ActiveSaleableProductMock();

        var priceList = new Mock<IPriceListService>();
        priceList.Setup(p => p.GetPriceAsync(PriceListId, ProductId, 10m, It.IsAny<CancellationToken>())).ReturnsAsync(200m);

        var customerPricing = new Mock<ICustomerPricingResolver>();
        customerPricing.Setup(c => c.ResolveAsync(CustomerId, ProductId, 10m, "Distributor", null, CurrencyId, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerPricingResolution(null, 10m));

        var promotion = new Mock<IPromotionResolver>();
        promotion.Setup(p => p.ResolveAsync(CompanyId, CustomerId, ProductId, 10m, "Distributor", null, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionResolution(15m, null, null, null));

        var taxProfile = new Mock<ITaxProfileService>();
        var discountPolicy = new Mock<IDiscountPolicyEvaluator>();
        discountPolicy.Setup(d => d.Evaluate("Distributor", 25m, order.DocumentDiscountPercentage.Value)).Verifiable();

        var resolver = new SalesOrderLineResolver(
            product.Object, priceList.Object, customerPricing.Object, promotion.Object, taxProfile.Object, discountPolicy.Object);

        await resolver.AddResolvedLineAsync(
            order, new SalesOrderLineInput(ProductId, 10m, null, 0m, null, null, null), "Distributor", ActorId, CancellationToken.None);

        var line = order.Lines.Single();
        line.UnitPrice.Should().Be(153m, "200 * (1 - 10%) Customer Pricing * (1 - 15%) Promotion = 153");
        line.DiscountPercentage.Value.Should().Be(0m, "both discounts are baked into UnitPrice, not folded into DiscountPercentage");
        line.LineTotal.Should().Be(1530m, "10 * 153 with no further DiscountPercentage applied");
        discountPolicy.Verify(d => d.Evaluate("Distributor", 25m, order.DocumentDiscountPercentage.Value), Times.Once,
            "the ceiling check must see the combined 10% Customer Pricing + 15% Promotion = 25%, not just one source");
    }
}

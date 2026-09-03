using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.Promotions.Services;
using FluentAssertions;
using Moq;
using Xunit;
using PromotionAggregate = global::ERP.Modules.Sales.Domain.Promotions.Promotion;
using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;
using IPromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises DefaultPromotionResolver in isolation, mirroring DefaultCustomerPricingResolverTests' own
/// style: (1) it must short-circuit without calling Rule Engine when no Active, Rule-Engine-linked
/// Promotion exists for the Company at all, (2) build the exact evaluation context Category
/// "Sales.Promotion" expects, and (3) translate each of the three action shapes (DiscountPercentage,
/// DiscountAmount, BuyXGetY/FreeGoods) back into a PromotionResolution. IPromotionRuleEngineService is
/// mocked (Moq), no real HTTP call is made.
/// </summary>
public class DefaultPromotionResolverTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly OrderDate = new(2026, 3, 1);

    private static PromotionAggregate ActiveLinkedPromotion()
    {
        var promotion = PromotionAggregate.Create(
            TenantId, CompanyId, "ACTIVE1", "Active Promotion", PromotionType.Percentage, 10m, null, null,
            new DateOnly(2026, 1, 1), null, 1, null, null, null, null, ActorId);
        promotion.Activate(ActorId);
        promotion.AttachRuleDefinition(Guid.NewGuid(), ActorId);
        return promotion;
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnNull_WithoutCallingRuleEngine_When_NoActiveCandidateExists()
    {
        var repository = new Mock<IPromotionRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PromotionAggregate>());
        var ruleEngine = new Mock<IPromotionRuleEngineService>();

        var resolver = new DefaultPromotionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, CustomerId, ProductId, 5m, "Standard", null, OrderDate);

        result.Should().BeNull();
        ruleEngine.Verify(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_Should_BuildExpectedContext_And_ReturnPercentageDiscount_When_RuleMatches()
    {
        var repository = new Mock<IPromotionRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([ActiveLinkedPromotion()]);

        var ruleEngine = new Mock<IPromotionRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(
                "Sales.Promotion",
                It.Is<IReadOnlyDictionary<string, string>>(c =>
                    c["CustomerId"] == CustomerId.ToString() &&
                    c["ProductId"] == ProductId.ToString() &&
                    c["CustomerCategory"] == "VIP" &&
                    c["Quantity"] == "5" &&
                    c["OrderDate"] == "2026-03-01"),
                OrderDate,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionEvaluationResult([new PromotionRuleActionResult("SetValue", "DiscountPercentage", "10")]));

        var resolver = new DefaultPromotionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, CustomerId, ProductId, 5m, "VIP", null, OrderDate);

        result.Should().NotBeNull();
        result!.DiscountPercentage.Should().Be(10m);
        result.DiscountAmount.Should().BeNull();
        result.BuyQuantity.Should().BeNull();
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnFixedAmountDiscount_When_RuleActionTargetsDiscountAmount()
    {
        var repository = new Mock<IPromotionRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([ActiveLinkedPromotion()]);

        var ruleEngine = new Mock<IPromotionRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionEvaluationResult([new PromotionRuleActionResult("SetValue", "DiscountAmount", "5.50")]));

        var resolver = new DefaultPromotionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, CustomerId, ProductId, 5m, "Standard", null, OrderDate);

        result!.DiscountAmount.Should().Be(5.50m);
        result.DiscountPercentage.Should().BeNull();
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnBuyXGetY_When_RuleActionIsBuyXGetY()
    {
        var repository = new Mock<IPromotionRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([ActiveLinkedPromotion()]);

        var ruleEngine = new Mock<IPromotionRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionEvaluationResult([new PromotionRuleActionResult("BuyXGetY", "FreeGoods", "3:1")]));

        var resolver = new DefaultPromotionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, CustomerId, ProductId, 8m, "Standard", null, OrderDate);

        result!.BuyQuantity.Should().Be(3);
        result.GetQuantity.Should().Be(1);
        result.DiscountPercentage.Should().BeNull();
        result.DiscountAmount.Should().BeNull();
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnNull_When_RuleEngineReturnsNoMatchingActions()
    {
        var repository = new Mock<IPromotionRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([ActiveLinkedPromotion()]);

        var ruleEngine = new Mock<IPromotionRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionEvaluationResult([]));

        var resolver = new DefaultPromotionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, CustomerId, ProductId, 5m, "Standard", null, OrderDate);

        result.Should().BeNull();
    }
}

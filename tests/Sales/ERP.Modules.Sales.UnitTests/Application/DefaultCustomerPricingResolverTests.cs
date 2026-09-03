using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.CustomerPrices.Services;
using FluentAssertions;
using Moq;
using Xunit;
using CustomerPriceAggregate = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;
using CustomerPricingType = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPricingType;
using ICustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises DefaultCustomerPricingResolver in isolation: it must (1) short-circuit without calling Rule
/// Engine at all when there is no Active, Rule-Engine-linked CustomerPrice candidate for the Customer/
/// Product pair, (2) build the exact evaluation context Category "Sales.CustomerPricing" expects, and
/// (3) translate the winning action back into a UnitPrice or DiscountPercentage resolution. This is the
/// "assert the resolver correctly builds context and applies the winning action" test the feature's own
/// test plan calls for - ICustomerPricingRuleEngineService is mocked (Moq), no real HTTP call is made.
/// </summary>
public class DefaultCustomerPricingResolverTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly DateOnly OrderDate = new(2026, 3, 1);

    private static CustomerPriceAggregate ActiveLinkedCustomerPrice(Guid? currencyId = null)
    {
        var customerPrice = CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, currencyId ?? CurrencyId, CustomerPricingType.FixedPrice, 42m, null,
            0, new DateOnly(2026, 1, 1), null, priority: 1, ActorId);
        customerPrice.Activate(ActorId);
        customerPrice.AttachRuleDefinition(Guid.NewGuid(), ActorId);
        return customerPrice;
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnNull_WithoutCallingRuleEngine_When_NoEvaluableCandidateExists()
    {
        var repository = new Mock<ICustomerPriceRepository>();
        repository.Setup(r => r.GetByCustomerAndProductAsync(CustomerId, ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CustomerPriceAggregate>());
        var ruleEngine = new Mock<ICustomerPricingRuleEngineService>();

        var resolver = new DefaultCustomerPricingResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CustomerId, ProductId, 5m, "Standard", null, CurrencyId, OrderDate);

        result.Should().BeNull();
        ruleEngine.Verify(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnNull_WithoutCallingRuleEngine_When_OnlyCandidateIsInADifferentCurrency()
    {
        var repository = new Mock<ICustomerPriceRepository>();
        repository.Setup(r => r.GetByCustomerAndProductAsync(CustomerId, ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ActiveLinkedCustomerPrice(Guid.NewGuid())]);
        var ruleEngine = new Mock<ICustomerPricingRuleEngineService>();

        var resolver = new DefaultCustomerPricingResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CustomerId, ProductId, 5m, "Standard", null, CurrencyId, OrderDate);

        result.Should().BeNull();
        ruleEngine.Verify(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_Should_BuildExpectedContext_And_ReturnUnitPriceOverride_When_RuleMatches()
    {
        var repository = new Mock<ICustomerPriceRepository>();
        repository.Setup(r => r.GetByCustomerAndProductAsync(CustomerId, ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ActiveLinkedCustomerPrice()]);

        var ruleEngine = new Mock<ICustomerPricingRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(
                "Sales.CustomerPricing",
                It.Is<IReadOnlyDictionary<string, string>>(c =>
                    c["CustomerId"] == CustomerId.ToString() &&
                    c["ProductId"] == ProductId.ToString() &&
                    c["CustomerCategory"] == "VIP" &&
                    c["Quantity"] == "5" &&
                    c["CurrencyId"] == CurrencyId.ToString() &&
                    c["OrderDate"] == "2026-03-01"),
                OrderDate,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerPricingEvaluationResult([new CustomerPricingRuleActionResult("SetValue", "UnitPrice", "42")]));

        var resolver = new DefaultCustomerPricingResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CustomerId, ProductId, 5m, "VIP", null, CurrencyId, OrderDate);

        result.Should().NotBeNull();
        result!.UnitPrice.Should().Be(42m);
        result.DiscountPercentage.Should().BeNull();
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnDiscountOverride_When_RuleActionTargetsDiscountPercentage()
    {
        var repository = new Mock<ICustomerPriceRepository>();
        repository.Setup(r => r.GetByCustomerAndProductAsync(CustomerId, ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ActiveLinkedCustomerPrice()]);

        var ruleEngine = new Mock<ICustomerPricingRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerPricingEvaluationResult([new CustomerPricingRuleActionResult("SetValue", "DiscountPercentage", "12.5")]));

        var resolver = new DefaultCustomerPricingResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CustomerId, ProductId, 5m, "Standard", null, CurrencyId, OrderDate);

        result.Should().NotBeNull();
        result!.DiscountPercentage.Should().Be(12.5m);
        result.UnitPrice.Should().BeNull();
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnNull_When_RuleEngineReturnsNoMatchingActions()
    {
        var repository = new Mock<ICustomerPriceRepository>();
        repository.Setup(r => r.GetByCustomerAndProductAsync(CustomerId, ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ActiveLinkedCustomerPrice()]);

        var ruleEngine = new Mock<ICustomerPricingRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerPricingEvaluationResult([]));

        var resolver = new DefaultCustomerPricingResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CustomerId, ProductId, 5m, "Standard", null, CurrencyId, OrderDate);

        result.Should().BeNull();
    }
}

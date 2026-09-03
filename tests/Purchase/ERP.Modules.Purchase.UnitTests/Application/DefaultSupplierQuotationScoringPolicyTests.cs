using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using FluentAssertions;

namespace ERP.Modules.Purchase.UnitTests.Application;

public class DefaultSupplierQuotationScoringPolicyTests
{
    private readonly DefaultSupplierQuotationScoringPolicy _policy = new();

    [Fact]
    public void Score_Should_ReturnEmpty_When_NoFacts()
    {
        var result = _policy.Score([], SupplierQuotationScoringWeights.Default);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Score_Should_GiveCheapestAndFastest_HighestScore()
    {
        var cheapFast = Guid.NewGuid();
        var expensiveSlow = Guid.NewGuid();

        var facts = new[]
        {
            new SupplierQuotationComparisonFact(cheapFast, 100m, 5),
            new SupplierQuotationComparisonFact(expensiveSlow, 200m, 10)
        };

        var scores = _policy.Score(facts, SupplierQuotationScoringWeights.Default);

        scores[cheapFast].Should().Be(100m);
        scores[expensiveSlow].Should().Be(0m);
    }

    [Fact]
    public void Score_Should_GiveAllCandidates_100_When_NoSpreadOnEitherFactor()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        var facts = new[]
        {
            new SupplierQuotationComparisonFact(a, 150m, 7),
            new SupplierQuotationComparisonFact(b, 150m, 7)
        };

        var scores = _policy.Score(facts, SupplierQuotationScoringWeights.Default);

        scores[a].Should().Be(100m);
        scores[b].Should().Be(100m);
    }

    [Fact]
    public void Score_Should_RespectCallerWeights_PriceOnly()
    {
        var cheapButSlow = Guid.NewGuid();
        var expensiveButFast = Guid.NewGuid();

        var facts = new[]
        {
            new SupplierQuotationComparisonFact(cheapButSlow, 100m, 20),
            new SupplierQuotationComparisonFact(expensiveButFast, 200m, 1)
        };

        var scores = _policy.Score(facts, new SupplierQuotationScoringWeights(PriceWeight: 1m, DeliveryLeadTimeWeight: 0m));

        scores[cheapButSlow].Should().Be(100m);
        scores[expensiveButFast].Should().Be(0m);
    }

    [Fact]
    public void Score_Should_ComputeProportionalMidpoint()
    {
        var cheapest = Guid.NewGuid();
        var midpoint = Guid.NewGuid();
        var priciest = Guid.NewGuid();

        var facts = new[]
        {
            new SupplierQuotationComparisonFact(cheapest, 100m, 5),
            new SupplierQuotationComparisonFact(midpoint, 150m, 5),
            new SupplierQuotationComparisonFact(priciest, 200m, 5)
        };

        var scores = _policy.Score(facts, new SupplierQuotationScoringWeights(PriceWeight: 1m, DeliveryLeadTimeWeight: 0m));

        scores[midpoint].Should().Be(50m);
    }
}

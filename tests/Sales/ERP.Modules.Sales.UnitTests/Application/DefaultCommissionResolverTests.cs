using ERP.Modules.Sales.Application.CommissionPlans.Services;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Domain.CommissionPlans;
using FluentAssertions;
using Moq;
using Xunit;
using CommissionPlanAggregate = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;
using ICommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises DefaultCommissionResolver's own logic: the local short-circuit, regrouping a winning Plan's
/// tier actions out of Rule Engine's merged evaluation result, and the marginal/bracket amount
/// computation itself (breakpoints/rates always come from the mocked Rule Engine response, never
/// hardcoded here) - mirrors DefaultPromotionResolverTests' own style.
/// </summary>
public class DefaultCommissionResolverTests
{
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SalespersonId = Guid.NewGuid();
    private static readonly DateOnly AsOfDate = new(2026, 1, 1);

    private static CommissionPlanAggregate CreateActivePlan(string code, Guid ruleDefinitionId)
    {
        var plan = CommissionPlanAggregate.Create(
            Guid.NewGuid(), CompanyId, code, "Plan " + code, null, null, AsOfDate, null, 5,
            [new CommissionRateTier(0m, 10000m, 2m), new CommissionRateTier(10000m, null, 3m)], ActorId);
        plan.Activate(ActorId);
        plan.AttachRuleDefinition(ruleDefinitionId, ActorId);
        return plan;
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnNull_When_NoActiveCandidates()
    {
        var repository = new Mock<ICommissionPlanRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var ruleEngine = new Mock<ICommissionRuleEngineService>();

        var resolver = new DefaultCommissionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, SalespersonId, null, 15000m, AsOfDate);

        result.Should().BeNull();
        ruleEngine.Verify(r => r.EvaluateAsync(
            It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_Should_ReturnNull_When_NoActionsMatched()
    {
        var plan = CreateActivePlan("STANDARD", Guid.NewGuid());
        var repository = new Mock<ICommissionPlanRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([plan]);

        var ruleEngine = new Mock<ICommissionRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(
                DefaultCommissionResolver.Category, It.IsAny<IReadOnlyDictionary<string, string>>(), AsOfDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommissionEvaluationResult([]));

        var resolver = new DefaultCommissionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, SalespersonId, null, 15000m, AsOfDate);

        result.Should().BeNull();
    }

    [Fact]
    public async Task ResolveAsync_Should_ComputeMarginalBracketAmount_FromWinningPlansTiers()
    {
        var plan = CreateActivePlan("STANDARD", Guid.NewGuid());
        var repository = new Mock<ICommissionPlanRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([plan]);

        var actions = new[]
        {
            new CommissionRuleActionResult("CommissionTier", $"Commission:{plan.Code}:Tier0", "0:10000:2"),
            new CommissionRuleActionResult("CommissionTier", $"Commission:{plan.Code}:Tier1", "10000:OPEN:3")
        };

        var ruleEngine = new Mock<ICommissionRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(
                DefaultCommissionResolver.Category, It.IsAny<IReadOnlyDictionary<string, string>>(), AsOfDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommissionEvaluationResult(actions));

        var resolver = new DefaultCommissionResolver(repository.Object, ruleEngine.Object);

        // 15000 order total: 10000 * 2% = 200, plus 5000 * 3% = 150 -> 350 total.
        var result = await resolver.ResolveAsync(CompanyId, SalespersonId, null, 15000m, AsOfDate);

        result.Should().NotBeNull();
        result!.CommissionPlanId.Should().Be(plan.Id);
        result.ComputedAmount.Should().Be(350m);
    }

    [Fact]
    public async Task ResolveAsync_Should_OnlyUseWinningPlansOwnTiers_When_MultiplePlansMatched()
    {
        var winningPlan = CreateActivePlan("WINNER", Guid.NewGuid());
        var loserPlan = CreateActivePlan("LOSER", Guid.NewGuid());
        var repository = new Mock<ICommissionPlanRepository>();
        repository.Setup(r => r.GetActiveByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([winningPlan, loserPlan]);

        // Winner's actions come first (higher priority merged first) per Rule Engine's own contract.
        var actions = new[]
        {
            new CommissionRuleActionResult("CommissionTier", $"Commission:{winningPlan.Code}:Tier0", "0:OPEN:10"),
            new CommissionRuleActionResult("CommissionTier", $"Commission:{loserPlan.Code}:Tier0", "0:OPEN:99")
        };

        var ruleEngine = new Mock<ICommissionRuleEngineService>();
        ruleEngine.Setup(r => r.EvaluateAsync(
                DefaultCommissionResolver.Category, It.IsAny<IReadOnlyDictionary<string, string>>(), AsOfDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommissionEvaluationResult(actions));

        var resolver = new DefaultCommissionResolver(repository.Object, ruleEngine.Object);

        var result = await resolver.ResolveAsync(CompanyId, SalespersonId, null, 1000m, AsOfDate);

        result.Should().NotBeNull();
        result!.CommissionPlanId.Should().Be(winningPlan.Id);
        result.ComputedAmount.Should().Be(100m); // 1000 * 10%, never the loser's 99%.
    }
}

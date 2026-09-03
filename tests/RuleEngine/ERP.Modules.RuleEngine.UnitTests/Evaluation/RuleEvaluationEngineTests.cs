using ERP.Modules.RuleEngine.Application.Evaluation;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.RuleEngine.UnitTests.Evaluation;

public class RuleEvaluationEngineTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 7, 12);
    private readonly RuleEvaluationEngine _engine = new();

    private static RuleDefinition BuildActiveRule(
        string code,
        int priority,
        (string Field, RuleOperator Operator, string Value)[] conditions,
        DateOnly? effectiveFrom = null,
        DateOnly? effectiveTo = null)
    {
        var rule = RuleDefinition.Create(TenantId, code, code, "Sales.Discount", null, priority, effectiveFrom, effectiveTo, ActorId);
        foreach (var (field, op, value) in conditions)
        {
            rule.AddCondition(field, op, value, ActorId);
        }

        rule.AddAction("Cap", "LineDiscountPercentage", "20", ActorId);
        rule.Activate(ActorId);
        return rule;
    }

    [Fact]
    public void Evaluate_Should_ReturnNoMatch_When_NoRulesProvided()
    {
        var result = _engine.Evaluate([], new Dictionary<string, string>(), Today);

        result.Should().Be(RuleEvaluationResult.None);
    }

    [Fact]
    public void Evaluate_Should_ReturnNoMatch_When_ConditionFieldMissingFromContext()
    {
        var rule = BuildActiveRule("R1", 10, [("CustomerCategory", RuleOperator.Equals, "VIP")]);

        var result = _engine.Evaluate([rule], new Dictionary<string, string>(), Today);

        result.HasMatch.Should().BeFalse();
    }

    [Theory]
    [InlineData(RuleOperator.Equals, "VIP", "VIP", true)]
    [InlineData(RuleOperator.Equals, "VIP", "Standard", false)]
    [InlineData(RuleOperator.NotEquals, "VIP", "Standard", true)]
    [InlineData(RuleOperator.NotEquals, "VIP", "VIP", false)]
    [InlineData(RuleOperator.Contains, "VIP", "A-VIP-CUSTOMER", true)]
    [InlineData(RuleOperator.Contains, "VIP", "Standard", false)]
    [InlineData(RuleOperator.In, "VIP,Gold,Platinum", "Gold", true)]
    [InlineData(RuleOperator.In, "VIP,Gold,Platinum", "Standard", false)]
    public void Evaluate_Should_ApplyStringOperator_Correctly(RuleOperator op, string ruleValue, string contextValue, bool expectedMatch)
    {
        var rule = BuildActiveRule("R1", 10, [("CustomerCategory", op, ruleValue)]);

        var result = _engine.Evaluate([rule], new Dictionary<string, string> { ["CustomerCategory"] = contextValue }, Today);

        result.HasMatch.Should().Be(expectedMatch);
    }

    [Theory]
    [InlineData(RuleOperator.GreaterThan, "100", "150", true)]
    [InlineData(RuleOperator.GreaterThan, "100", "100", false)]
    [InlineData(RuleOperator.GreaterThanOrEqual, "100", "100", true)]
    [InlineData(RuleOperator.LessThan, "100", "50", true)]
    [InlineData(RuleOperator.LessThan, "100", "100", false)]
    [InlineData(RuleOperator.LessThanOrEqual, "100", "100", true)]
    public void Evaluate_Should_ApplyNumericOperator_Correctly(RuleOperator op, string ruleValue, string contextValue, bool expectedMatch)
    {
        var rule = BuildActiveRule("R1", 10, [("OrderAmount", op, ruleValue)]);

        var result = _engine.Evaluate([rule], new Dictionary<string, string> { ["OrderAmount"] = contextValue }, Today);

        result.HasMatch.Should().Be(expectedMatch);
    }

    [Fact]
    public void Evaluate_Should_ReturnNoMatch_When_NumericOperator_ContextValueIsNonNumeric()
    {
        var rule = BuildActiveRule("R1", 10, [("OrderAmount", RuleOperator.GreaterThan, "100")]);

        var result = _engine.Evaluate([rule], new Dictionary<string, string> { ["OrderAmount"] = "not-a-number" }, Today);

        result.HasMatch.Should().BeFalse();
    }

    [Fact]
    public void Evaluate_Should_RequireAllConditions_ToMatch_AndCombined()
    {
        var rule = BuildActiveRule("R1", 10,
        [
            ("CustomerCategory", RuleOperator.Equals, "VIP"),
            ("OrderAmount", RuleOperator.GreaterThan, "100")
        ]);

        var context = new Dictionary<string, string> { ["CustomerCategory"] = "VIP", ["OrderAmount"] = "50" };

        _engine.Evaluate([rule], context, Today).HasMatch.Should().BeFalse();

        context["OrderAmount"] = "150";
        _engine.Evaluate([rule], context, Today).HasMatch.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_Should_OrderMatchedRules_ByPriorityAscending()
    {
        var lowPriorityFirst = BuildActiveRule("HIGH-PRIORITY", 1, [("CustomerCategory", RuleOperator.Equals, "VIP")]);
        var highPriorityValue = BuildActiveRule("LOW-PRIORITY", 5, [("CustomerCategory", RuleOperator.Equals, "VIP")]);

        var result = _engine.Evaluate(
            [highPriorityValue, lowPriorityFirst],
            new Dictionary<string, string> { ["CustomerCategory"] = "VIP" },
            Today);

        result.MatchedRules.Select(m => m.Code).Should().ContainInOrder("HIGH-PRIORITY", "LOW-PRIORITY");
    }

    [Fact]
    public void Evaluate_Should_ExcludeInactiveRules()
    {
        var rule = RuleDefinition.Create(TenantId, "R1", "R1", "Sales.Discount", null, 1, null, null, ActorId);
        rule.AddCondition("CustomerCategory", RuleOperator.Equals, "VIP", ActorId);
        rule.AddAction("Cap", "LineDiscountPercentage", "20", ActorId);
        // left in Draft - never activated

        var result = _engine.Evaluate([rule], new Dictionary<string, string> { ["CustomerCategory"] = "VIP" }, Today);

        result.HasMatch.Should().BeFalse();
    }

    [Fact]
    public void Evaluate_Should_ExcludeRules_OutsideEffectiveDateRange()
    {
        var rule = BuildActiveRule(
            "R1", 1, [("CustomerCategory", RuleOperator.Equals, "VIP")],
            effectiveFrom: new DateOnly(2026, 1, 1), effectiveTo: new DateOnly(2026, 6, 30));

        var result = _engine.Evaluate([rule], new Dictionary<string, string> { ["CustomerCategory"] = "VIP" }, new DateOnly(2026, 7, 12));

        result.HasMatch.Should().BeFalse();
    }

    [Fact]
    public void Evaluate_Should_MergeActions_FromAllMatchedRules_InPriorityOrder()
    {
        var first = RuleDefinition.Create(TenantId, "R1", "R1", "Sales.Discount", null, 1, null, null, ActorId);
        first.AddCondition("CustomerCategory", RuleOperator.Equals, "VIP", ActorId);
        first.AddAction("Cap", "LineDiscountPercentage", "20", ActorId);
        first.Activate(ActorId);

        var second = RuleDefinition.Create(TenantId, "R2", "R2", "Sales.Discount", null, 2, null, null, ActorId);
        second.AddCondition("CustomerCategory", RuleOperator.Equals, "VIP", ActorId);
        second.AddAction("SetValue", "RequiresApproval", "true", ActorId);
        second.Activate(ActorId);

        var result = _engine.Evaluate([second, first], new Dictionary<string, string> { ["CustomerCategory"] = "VIP" }, Today);

        result.Actions.Should().HaveCount(2);
        result.Actions.Select(a => a.ActionType).Should().ContainInOrder("Cap", "SetValue");
    }
}

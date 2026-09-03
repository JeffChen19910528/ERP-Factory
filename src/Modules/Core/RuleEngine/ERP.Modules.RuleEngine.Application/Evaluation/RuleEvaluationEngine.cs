using System.Globalization;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;

namespace ERP.Modules.RuleEngine.Application.Evaluation;

/// <summary>
/// Default implementation of IRuleEvaluationEngine. Stateless, deterministic, no I/O - the same
/// shape as Sales' DefaultDiscountPolicyEvaluator, but generalized: it evaluates whatever
/// RuleDefinitions the caller supplies rather than a single hardcoded policy.
/// </summary>
public sealed class RuleEvaluationEngine : IRuleEvaluationEngine
{
    public RuleEvaluationResult Evaluate(
        IReadOnlyCollection<RuleDefinition> ruleDefinitions,
        IReadOnlyDictionary<string, string> context,
        DateOnly asOfDate)
    {
        var matches = new List<RuleMatchResult>();

        foreach (var rule in ruleDefinitions
            .Where(r => r.Status == RuleDefinitionStatus.Active && r.IsEffectiveAsOf(asOfDate))
            .OrderBy(r => r.Priority))
        {
            if (rule.Conditions.Count == 0)
            {
                continue;
            }

            if (rule.Conditions.All(condition => Matches(condition, context)))
            {
                var actions = rule.Actions
                    .Select(a => new RuleActionResult(a.ActionType, a.TargetField, a.Value))
                    .ToArray();

                matches.Add(new RuleMatchResult(rule.Id, rule.Code, rule.Version, rule.Priority, actions));
            }
        }

        if (matches.Count == 0)
        {
            return RuleEvaluationResult.None;
        }

        var mergedActions = matches.SelectMany(m => m.Actions).ToArray();
        return new RuleEvaluationResult(matches, mergedActions);
    }

    private static bool Matches(RuleCondition condition, IReadOnlyDictionary<string, string> context)
    {
        if (!context.TryGetValue(condition.Field, out var actual))
        {
            return false;
        }

        return condition.Operator switch
        {
            RuleOperator.Equals => string.Equals(actual, condition.Value, StringComparison.Ordinal),
            RuleOperator.NotEquals => !string.Equals(actual, condition.Value, StringComparison.Ordinal),
            RuleOperator.GreaterThan => CompareNumeric(actual, condition.Value) is { } c1 && c1 > 0,
            RuleOperator.GreaterThanOrEqual => CompareNumeric(actual, condition.Value) is { } c2 && c2 >= 0,
            RuleOperator.LessThan => CompareNumeric(actual, condition.Value) is { } c3 && c3 < 0,
            RuleOperator.LessThanOrEqual => CompareNumeric(actual, condition.Value) is { } c4 && c4 <= 0,
            RuleOperator.Contains => actual.Contains(condition.Value, StringComparison.OrdinalIgnoreCase),
            RuleOperator.In => condition.Value
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Any(candidate => string.Equals(candidate, actual, StringComparison.Ordinal)),
            _ => false
        };
    }

    /// <summary>Numeric operators require both sides to parse as decimals; a non-numeric actual value never matches (fails closed, not open).</summary>
    private static int? CompareNumeric(string actual, string expected)
    {
        if (!decimal.TryParse(actual, NumberStyles.Number, CultureInfo.InvariantCulture, out var actualValue) ||
            !decimal.TryParse(expected, NumberStyles.Number, CultureInfo.InvariantCulture, out var expectedValue))
        {
            return null;
        }

        return actualValue.CompareTo(expectedValue);
    }
}

namespace ERP.Modules.RuleEngine.Application.Evaluation;

public sealed record RuleActionResult(string ActionType, string TargetField, string Value);

/// <summary>One matched RuleDefinition (all of its conditions evaluated true against the context) and the actions it contributes.</summary>
public sealed record RuleMatchResult(Guid RuleDefinitionId, string Code, int Version, int Priority, IReadOnlyCollection<RuleActionResult> Actions);

/// <summary>Result of evaluating an ordered set of Active RuleDefinitions for a Category against a context.
/// MatchedRules is ordered by Priority ascending (lower evaluates first). Actions is the merged,
/// priority-ordered list of actions contributed by every matched rule.</summary>
public sealed record RuleEvaluationResult(IReadOnlyCollection<RuleMatchResult> MatchedRules, IReadOnlyCollection<RuleActionResult> Actions)
{
    public bool HasMatch => MatchedRules.Count > 0;

    public static readonly RuleEvaluationResult None = new([], []);
}

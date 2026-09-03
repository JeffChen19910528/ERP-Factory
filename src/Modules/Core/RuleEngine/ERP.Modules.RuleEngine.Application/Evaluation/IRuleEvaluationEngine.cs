using ERP.Modules.RuleEngine.Domain.RuleDefinitions;

namespace ERP.Modules.RuleEngine.Application.Evaluation;

/// <summary>
/// Pure, deterministic, no-I/O evaluator: given an ordered list of currently-Active, effective-dated
/// RuleDefinitions for a Category and a runtime context, evaluates each RuleDefinition's conditions
/// (AND-combined) and returns which rules matched (in Priority order) plus the merged actions.
/// Does not perform any dynamic expression evaluation - operators are a closed enum evaluated via a
/// plain switch statement (security-standard.md, OWASP).
/// </summary>
public interface IRuleEvaluationEngine
{
    RuleEvaluationResult Evaluate(IReadOnlyCollection<RuleDefinition> ruleDefinitions, IReadOnlyDictionary<string, string> context, DateOnly asOfDate);
}

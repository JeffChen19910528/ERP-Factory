using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RuleEngine.Application.Evaluation;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.EvaluateRules;

/// <summary>
/// Public cross-module read: given a Category and a runtime context, returns which currently-Active,
/// effective-dated RuleDefinitions matched (in Priority order) and the merged actions to apply.
/// This is the "Runtime Evaluation" capability other modules (e.g. Sales' future Promotion feature)
/// will call, mirroring how Tax's GetRateAsOf / PriceList's GetPrice are exposed as public cross-module reads.
/// </summary>
public sealed record EvaluateRulesQuery(string Category, IReadOnlyDictionary<string, string> Context, DateOnly? AsOfDate = null)
    : IQuery<RuleEvaluationResult>;

public sealed class EvaluateRulesQueryHandler(
    IRuleDefinitionRepository ruleDefinitionRepository,
    IRuleEvaluationEngine ruleEvaluationEngine,
    ICurrentUserContext currentUser) : IRequestHandler<EvaluateRulesQuery, RuleEvaluationResult>
{
    public async Task<RuleEvaluationResult> Handle(EvaluateRulesQuery request, CancellationToken cancellationToken)
    {
        var asOfDate = request.AsOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var candidates = await ruleDefinitionRepository.GetActiveByCategoryAsync(currentUser.TenantId, request.Category, cancellationToken);

        return ruleEvaluationEngine.Evaluate(candidates, request.Context, asOfDate);
    }
}

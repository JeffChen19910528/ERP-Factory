using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.RuleEngine.Api.Contracts;
using ERP.Modules.RuleEngine.Application.Evaluation;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.EvaluateRules;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.RuleEngine.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.RuleEngine.Api.Controllers;

/// <summary>
/// Runtime Evaluation endpoint - the cross-module read other modules (e.g. a future Sales Promotion
/// feature) call to resolve which RuleDefinitions match a given business context, mirroring Tax's
/// GetRateAsOf / PriceList's GetPrice public read endpoints.
/// </summary>
[Route("api/v1/core/rule-engine")]
public sealed class RuleEvaluationController(ISender sender) : ApiControllerBase
{
    [HttpPost("evaluate")]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineEvaluate)]
    [ProducesResponseType(typeof(ApiResponse<RuleEvaluationResult>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Evaluate(EvaluateRulesRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new EvaluateRulesQuery(request.Category, request.Context, request.AsOfDate), cancellationToken);
        return Success(result);
    }
}

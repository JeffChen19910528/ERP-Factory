using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.PostingRules.Commands.CreatePostingRule;
using ERP.Modules.Finance.Application.PostingRules.Commands.DeactivatePostingRule;
using ERP.Modules.Finance.Application.PostingRules.Commands.UpdatePostingRule;
using ERP.Modules.Finance.Application.PostingRules.Dtos;
using ERP.Modules.Finance.Application.PostingRules.Queries.GetPostingRuleById;
using ERP.Modules.Finance.Application.PostingRules.Queries.SearchPostingRules;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// The configurable mapping deciding which two Accounts a business event debits/credits (Business Rule 4,
/// docs/specifications/usecases/finance/GeneralLedger.md) - "never hardcode posting logic".
/// </summary>
[Route("api/v1/finance/posting-rules")]
public sealed class PostingRulesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinancePostingRuleRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PostingRuleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] bool? isActive, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPostingRulesQuery(currentUser.RequireCompanyId(), parameters, isActive), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinancePostingRuleRead)]
    [ProducesResponseType(typeof(ApiResponse<PostingRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPostingRuleByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinancePostingRuleCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePostingRuleRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreatePostingRuleCommand(request.EventType, request.Direction, request.DebitAccountId, request.CreditAccountId), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinancePostingRuleUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdatePostingRuleRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdatePostingRuleCommand(id, request.DebitAccountId, request.CreditAccountId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = FinancePermissions.FinancePostingRuleDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivatePostingRuleCommand(id), cancellationToken);
        return NoContent();
    }
}

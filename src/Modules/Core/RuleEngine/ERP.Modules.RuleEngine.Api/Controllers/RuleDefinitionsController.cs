using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RuleEngine.Api.Contracts;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.ActivateRuleDefinition;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.ArchiveRuleDefinition;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.CreateNewRuleVersion;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.CreateRuleDefinition;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.DeactivateRuleDefinition;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.UpdateRuleDefinition;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Dtos;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.GetRuleDefinitionById;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.SearchRuleDefinitions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.RuleEngine.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.RuleEngine.Api.Controllers;

[Route("api/v1/core/rule-definitions")]
public sealed class RuleDefinitionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RuleDefinitionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] string? category,
        [FromQuery] string? status,
        [FromQuery] string? code,
        [FromQuery] PagedQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchRuleDefinitionsQuery(currentUser.TenantId, category, status, code, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineRead)]
    [ProducesResponseType(typeof(ApiResponse<RuleDefinitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRuleDefinitionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRuleDefinitionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateRuleDefinitionCommand(
                request.Code, request.Name, request.Category, request.Description, request.Priority,
                request.EffectiveFrom, request.EffectiveTo, request.Conditions, request.Actions),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateRuleDefinitionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateRuleDefinitionCommand(
                id, request.Name, request.Category, request.Description, request.Priority,
                request.EffectiveFrom, request.EffectiveTo, request.Conditions, request.Actions),
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateRuleDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateRuleDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineArchive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveRuleDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/new-version")]
    [Authorize(Policy = RuleEnginePermissions.RuleEngineCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateNewVersion(Guid id, CancellationToken cancellationToken)
    {
        var newVersionId = await sender.Send(new CreateNewRuleVersionCommand(id), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = newVersionId }, ApiResponse<Guid>.Ok(newVersionId));
    }
}

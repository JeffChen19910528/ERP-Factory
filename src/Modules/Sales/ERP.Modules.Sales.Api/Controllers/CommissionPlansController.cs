using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.ActivateCommissionPlan;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.ArchiveCommissionPlan;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.CreateCommissionPlan;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.CreateNewCommissionPlanVersion;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.DeactivateCommissionPlan;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.ExpireCommissionPlan;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.UpdateCommissionPlan;
using ERP.Modules.Sales.Application.CommissionPlans.Dtos;
using ERP.Modules.Sales.Application.CommissionPlans.Queries.GetCommissionPlanById;
using ERP.Modules.Sales.Application.CommissionPlans.Queries.SearchCommissionPlans;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// CRUD + lifecycle for the Commission feature's `CommissionPlan` aggregate - the administratively-
/// configured, tiered-rate template. Activate is the Rule Engine integration point (see
/// ActivateCommissionPlanCommandHandler's own doc comment); Deactivate/Expire/Archive mirror the same
/// transition onto the linked RuleDefinition, and CreateNewVersion produces a Draft copy an
/// administrator can edit before re-activating. There is no direct "apply this plan" endpoint: a
/// CommissionCalculation is only ever created automatically by SalesOrderClosedCommissionHandler - see
/// CommissionCalculationsController for that aggregate's own endpoints.
/// </summary>
[Route("api/v1/sales/commission-plans")]
public sealed class CommissionPlansController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CommissionPlanDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] string? code,
        [FromQuery] Guid? salespersonId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCommissionPlansQuery(currentUser.RequireCompanyId(), parameters, status, code, salespersonId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanRead)]
    [ProducesResponseType(typeof(ApiResponse<CommissionPlanDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCommissionPlanByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCommissionPlanRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCommissionPlanCommand(
                request.Code, request.Name, request.SalespersonId, request.SalespersonCategory, request.EffectiveFrom,
                request.EffectiveTo, request.Priority, request.Tiers),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateCommissionPlanRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateCommissionPlanCommand(
                id, request.Name, request.SalespersonId, request.SalespersonCategory, request.EffectiveFrom,
                request.EffectiveTo, request.Priority, request.Tiers),
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateCommissionPlanCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateCommissionPlanCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/expire")]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Expire(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ExpireCommissionPlanCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanArchive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveCommissionPlanCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/new-version")]
    [Authorize(Policy = SalesPermissions.SalesCommissionPlanCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateNewVersion(Guid id, CancellationToken cancellationToken)
    {
        var newVersionId = await sender.Send(new CreateNewCommissionPlanVersionCommand(id), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = newVersionId }, ApiResponse<Guid>.Ok(newVersionId));
    }
}

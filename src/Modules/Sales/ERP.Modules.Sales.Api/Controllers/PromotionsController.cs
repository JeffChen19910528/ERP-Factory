using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.Promotions.Commands.ActivatePromotion;
using ERP.Modules.Sales.Application.Promotions.Commands.ArchivePromotion;
using ERP.Modules.Sales.Application.Promotions.Commands.CreateNewPromotionVersion;
using ERP.Modules.Sales.Application.Promotions.Commands.CreatePromotion;
using ERP.Modules.Sales.Application.Promotions.Commands.DeactivatePromotion;
using ERP.Modules.Sales.Application.Promotions.Commands.ExpirePromotion;
using ERP.Modules.Sales.Application.Promotions.Commands.UpdatePromotion;
using ERP.Modules.Sales.Application.Promotions.Dtos;
using ERP.Modules.Sales.Application.Promotions.Queries.GetPromotionById;
using ERP.Modules.Sales.Application.Promotions.Queries.SearchPromotions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// CRUD + lifecycle for the Promotion feature's `Promotion` aggregate. Activate is the integration point
/// with the Rule Engine module (see ActivatePromotionCommandHandler's own doc comment) -
/// Deactivate/Expire/Archive mirror the same transition onto the linked RuleDefinition, and
/// CreateNewVersion produces a Draft copy an administrator can edit before re-activating. There is no
/// direct "apply this promotion" endpoint anywhere else: Sales Order line pricing consults Rule Engine's
/// own evaluate endpoint through IPromotionResolver, never this controller.
/// </summary>
[Route("api/v1/sales/promotions")]
public sealed class PromotionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesPromotionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PromotionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] string? code,
        [FromQuery] string? promotionType, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPromotionsQuery(currentUser.RequireCompanyId(), parameters, status, code, promotionType), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesPromotionRead)]
    [ProducesResponseType(typeof(ApiResponse<PromotionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPromotionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesPromotionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePromotionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreatePromotionCommand(
                request.Code, request.Name, request.PromotionType, request.DiscountValue, request.BuyQuantity, request.GetQuantity,
                request.EffectiveFrom, request.EffectiveTo, request.Priority, request.CustomerIds, request.CustomerCategory,
                request.ProductIds, request.ProductCategory),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesPromotionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdatePromotionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdatePromotionCommand(
                id, request.Name, request.PromotionType, request.DiscountValue, request.BuyQuantity, request.GetQuantity,
                request.EffectiveFrom, request.EffectiveTo, request.Priority, request.CustomerIds, request.CustomerCategory,
                request.ProductIds, request.ProductCategory),
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = SalesPermissions.SalesPromotionActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivatePromotionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = SalesPermissions.SalesPromotionDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivatePromotionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/expire")]
    [Authorize(Policy = SalesPermissions.SalesPromotionDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Expire(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ExpirePromotionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = SalesPermissions.SalesPromotionArchive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchivePromotionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/new-version")]
    [Authorize(Policy = SalesPermissions.SalesPromotionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateNewVersion(Guid id, CancellationToken cancellationToken)
    {
        var newVersionId = await sender.Send(new CreateNewPromotionVersionCommand(id), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = newVersionId }, ApiResponse<Guid>.Ok(newVersionId));
    }
}

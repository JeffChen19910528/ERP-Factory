using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.PriceList.Api.Contracts;
using ERP.Modules.PriceList.Application.PriceLists.Commands.ActivatePriceList;
using ERP.Modules.PriceList.Application.PriceLists.Commands.AddPriceListItem;
using ERP.Modules.PriceList.Application.PriceLists.Commands.ArchivePriceList;
using ERP.Modules.PriceList.Application.PriceLists.Commands.ChangePriceListItemPrice;
using ERP.Modules.PriceList.Application.PriceLists.Commands.CreatePriceList;
using ERP.Modules.PriceList.Application.PriceLists.Commands.DeactivatePriceList;
using ERP.Modules.PriceList.Application.PriceLists.Commands.UpdatePriceList;
using ERP.Modules.PriceList.Application.PriceLists.Dtos;
using ERP.Modules.PriceList.Application.PriceLists.Queries.GetPrice;
using ERP.Modules.PriceList.Application.PriceLists.Queries.GetPriceListById;
using ERP.Modules.PriceList.Application.PriceLists.Queries.SearchPriceLists;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.PriceList.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.PriceList.Api.Controllers;

[Route("api/v1/master/price-lists")]
public sealed class PriceListsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PriceListPermissions.PriceListRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PriceListDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPriceListsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PriceListPermissions.PriceListRead)]
    [ProducesResponseType(typeof(ApiResponse<PriceListDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPriceListByIdQuery(id), cancellationToken);
        return Success(result);
    }

    /// <summary>Public read other modules (Sales/Purchase) will call once they exist to resolve a Product's price for a given quantity.</summary>
    [HttpGet("{id:guid}/price")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<decimal>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPrice(Guid id, [FromQuery] Guid productId, [FromQuery] decimal quantity, CancellationToken cancellationToken)
    {
        var price = await sender.Send(new GetPriceQuery(id, productId, quantity), cancellationToken);
        return Success(price);
    }

    [HttpPost]
    [Authorize(Policy = PriceListPermissions.PriceListCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePriceListRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreatePriceListCommand(request.Code, request.Name, request.Type, request.CurrencyId, request.EffectiveFrom, request.EffectiveTo),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PriceListPermissions.PriceListUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdatePriceListRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdatePriceListCommand(id, request.Name, request.EffectiveFrom, request.EffectiveTo), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = PriceListPermissions.PriceListUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivatePriceListCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = PriceListPermissions.PriceListUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivatePriceListCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = PriceListPermissions.PriceListDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchivePriceListCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/items")]
    [Authorize(Policy = PriceListPermissions.PriceListUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddItem(Guid id, AddPriceListItemRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddPriceListItemCommand(id, request.ProductId, request.UnitPrice, request.MinQuantity), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/items/price")]
    [Authorize(Policy = PriceListPermissions.PriceListUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangeItemPrice(Guid id, ChangePriceListItemPriceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangePriceListItemPriceCommand(id, request.ProductId, request.MinQuantity, request.NewUnitPrice), cancellationToken);
        return NoContent();
    }
}

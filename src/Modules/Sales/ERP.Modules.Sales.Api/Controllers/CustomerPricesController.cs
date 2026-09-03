using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.CustomerPrices.Commands.ActivateCustomerPrice;
using ERP.Modules.Sales.Application.CustomerPrices.Commands.ArchiveCustomerPrice;
using ERP.Modules.Sales.Application.CustomerPrices.Commands.CreateCustomerPrice;
using ERP.Modules.Sales.Application.CustomerPrices.Commands.DeactivateCustomerPrice;
using ERP.Modules.Sales.Application.CustomerPrices.Commands.UpdateCustomerPrice;
using ERP.Modules.Sales.Application.CustomerPrices.Dtos;
using ERP.Modules.Sales.Application.CustomerPrices.Queries.GetCustomerPriceById;
using ERP.Modules.Sales.Application.CustomerPrices.Queries.SearchCustomerPrices;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// CRUD + lifecycle for the Customer Pricing feature's `CustomerPrice` aggregate. Activate is the
/// integration point with the Rule Engine module (see ActivateCustomerPriceCommandHandler's own doc
/// comment) - Deactivate/Archive mirror the same transition onto the linked RuleDefinition. There is no
/// direct "set the effective price" endpoint anywhere else: Sales Order line pricing consults Rule
/// Engine's own evaluate endpoint through ICustomerPricingResolver, never this controller.
/// </summary>
[Route("api/v1/sales/customer-prices")]
public sealed class CustomerPricesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesCustomerPricingRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CustomerPriceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] Guid? customerId, [FromQuery] Guid? productId,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCustomerPricesQuery(currentUser.RequireCompanyId(), parameters, status, customerId, productId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesCustomerPricingRead)]
    [ProducesResponseType(typeof(ApiResponse<CustomerPriceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerPriceByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesCustomerPricingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCustomerPriceRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCustomerPriceCommand(
                request.CustomerId, request.ProductId, request.CurrencyId, request.PricingType, request.UnitPrice,
                request.DiscountPercentage, request.MinQuantity, request.EffectiveFrom, request.EffectiveTo, request.Priority),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesCustomerPricingUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateCustomerPriceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateCustomerPriceCommand(
                id, request.PricingType, request.UnitPrice, request.DiscountPercentage, request.MinQuantity,
                request.EffectiveFrom, request.EffectiveTo, request.Priority),
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = SalesPermissions.SalesCustomerPricingActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateCustomerPriceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = SalesPermissions.SalesCustomerPricingDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateCustomerPriceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = SalesPermissions.SalesCustomerPricingArchive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveCustomerPriceCommand(id), cancellationToken);
        return NoContent();
    }
}

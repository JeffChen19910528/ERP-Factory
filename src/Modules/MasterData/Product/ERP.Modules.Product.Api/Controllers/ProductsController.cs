using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Product.Api.Contracts;
using ERP.Modules.Product.Application.Products.Commands.ActivateProduct;
using ERP.Modules.Product.Application.Products.Commands.AddProductAlternateCode;
using ERP.Modules.Product.Application.Products.Commands.ArchiveProduct;
using ERP.Modules.Product.Application.Products.Commands.ChangeStandardCost;
using ERP.Modules.Product.Application.Products.Commands.CreateProduct;
using ERP.Modules.Product.Application.Products.Commands.DiscontinueProduct;
using ERP.Modules.Product.Application.Products.Commands.SetProductFlags;
using ERP.Modules.Product.Application.Products.Commands.UpdateProduct;
using ERP.Modules.Product.Application.Products.Dtos;
using ERP.Modules.Product.Application.Products.Queries.GetProductById;
using ERP.Modules.Product.Application.Products.Queries.SearchProducts;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Product.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Product.Api.Controllers;

[Route("api/v1/master/products")]
public sealed class ProductsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = ProductPermissions.ProductRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProductDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchProductsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = ProductPermissions.ProductRead)]
    [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = ProductPermissions.ProductCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateProductCommand(request.Code, request.Name, request.Type), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = ProductPermissions.ProductUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateProductCommand(id, request.Name, request.Description, request.CategoryId, request.UnitOfMeasureId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = ProductPermissions.ProductUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateProductCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/discontinue")]
    [Authorize(Policy = ProductPermissions.ProductUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Discontinue(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DiscontinueProductCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = ProductPermissions.ProductDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveProductCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/flags")]
    [Authorize(Policy = ProductPermissions.ProductUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetFlags(Guid id, SetProductFlagsRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new SetProductFlagsCommand(id, request.IsSaleable, request.IsPurchasable), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/standard-cost")]
    [Authorize(Policy = ProductPermissions.ProductUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangeStandardCost(Guid id, ChangeStandardCostRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangeStandardCostCommand(id, request.NewStandardCost), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/alternate-codes")]
    [Authorize(Policy = ProductPermissions.ProductUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddAlternateCode(Guid id, AddProductAlternateCodeRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddProductAlternateCodeCommand(id, request.Type, request.Value), cancellationToken);
        return NoContent();
    }
}

using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.FixedAssets.Commands.ActivateAssetCategory;
using ERP.Modules.Finance.Application.FixedAssets.Commands.CreateAssetCategory;
using ERP.Modules.Finance.Application.FixedAssets.Commands.DeactivateAssetCategory;
using ERP.Modules.Finance.Application.FixedAssets.Commands.UpdateAssetCategory;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Queries.GetAssetCategoryById;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchAssetCategories;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Asset Category is this sprint's classification master data - the structural equivalent of Account, not a
/// rebuild of Chart of Accounts itself (docs/specifications/usecases/finance/FixedAssetManagement.md, Domain
/// Model).
/// </summary>
[Route("api/v1/finance/asset-categories")]
public sealed class AssetCategoriesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceAssetCategoryRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AssetCategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchAssetCategoriesQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceAssetCategoryRead)]
    [ProducesResponseType(typeof(ApiResponse<AssetCategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAssetCategoryByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceAssetCategoryCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateAssetCategoryRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateAssetCategoryCommand(
                request.CategoryCode, request.CategoryName, request.AssetClass, request.AssetAccountId,
                request.AccumulatedDepreciationAccountId, request.DepreciationExpenseAccountId, request.DefaultUsefulLifeMonths),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceAssetCategoryUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateAssetCategoryRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateAssetCategoryCommand(
                id, request.CategoryName, request.AssetClass, request.AssetAccountId, request.AccumulatedDepreciationAccountId,
                request.DepreciationExpenseAccountId, request.DefaultUsefulLifeMonths),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = FinancePermissions.FinanceAssetCategoryActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateAssetCategoryCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = FinancePermissions.FinanceAssetCategoryDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateAssetCategoryCommand(id), cancellationToken);
        return NoContent();
    }
}

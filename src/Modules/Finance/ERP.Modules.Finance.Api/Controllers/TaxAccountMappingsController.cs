using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.TaxPosting.Commands.ActivateTaxAccountMapping;
using ERP.Modules.Finance.Application.TaxPosting.Commands.CreateTaxAccountMapping;
using ERP.Modules.Finance.Application.TaxPosting.Commands.DeactivateTaxAccountMapping;
using ERP.Modules.Finance.Application.TaxPosting.Commands.UpdateTaxAccountMapping;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxAccountMappingById;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxAccountMappings;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>docs/specifications/usecases/finance/TaxPosting.md - Finance-owned configuration mapping an
/// existing Tax Profile + direction to an existing GL Account. Never a duplicate of Tax master data.</summary>
[Route("api/v1/finance/tax-account-mappings")]
public sealed class TaxAccountMappingsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceTaxAccountMappingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateTaxAccountMappingRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateTaxAccountMappingCommand(request.TaxProfileId, request.Direction, request.AccountId), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceTaxAccountMappingRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TaxAccountMappingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? taxProfileId, [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchTaxAccountMappingsQuery(currentUser.RequireCompanyId(), parameters, taxProfileId, isActive), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceTaxAccountMappingRead)]
    [ProducesResponseType(typeof(ApiResponse<TaxAccountMappingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTaxAccountMappingByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceTaxAccountMappingUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateTaxAccountMappingRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateTaxAccountMappingCommand(id, request.AccountId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = FinancePermissions.FinanceTaxAccountMappingUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateTaxAccountMappingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = FinancePermissions.FinanceTaxAccountMappingUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateTaxAccountMappingCommand(id), cancellationToken);
        return NoContent();
    }
}

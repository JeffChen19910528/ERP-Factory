using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Tax.Api.Contracts;
using ERP.Modules.Tax.Application.TaxProfiles.Commands.ActivateTaxProfile;
using ERP.Modules.Tax.Application.TaxProfiles.Commands.AddTaxRate;
using ERP.Modules.Tax.Application.TaxProfiles.Commands.ArchiveTaxProfile;
using ERP.Modules.Tax.Application.TaxProfiles.Commands.CreateTaxProfile;
using ERP.Modules.Tax.Application.TaxProfiles.Commands.DeactivateTaxProfile;
using ERP.Modules.Tax.Application.TaxProfiles.Commands.UpdateTaxProfile;
using ERP.Modules.Tax.Application.TaxProfiles.Dtos;
using ERP.Modules.Tax.Application.TaxProfiles.Queries.GetTaxProfileById;
using ERP.Modules.Tax.Application.TaxProfiles.Queries.GetTaxRateAsOf;
using ERP.Modules.Tax.Application.TaxProfiles.Queries.SearchTaxProfiles;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Tax.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Tax.Api.Controllers;

[Route("api/v1/master/tax-profiles")]
public sealed class TaxProfilesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = TaxPermissions.TaxRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TaxProfileDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchTaxProfilesQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = TaxPermissions.TaxRead)]
    [ProducesResponseType(typeof(ApiResponse<TaxProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTaxProfileByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/rate")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<decimal>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRateAsOf(Guid id, [FromQuery] DateOnly asOfDate, CancellationToken cancellationToken)
    {
        var rate = await sender.Send(new GetTaxRateAsOfQuery(id, asOfDate), cancellationToken);
        return Success(rate);
    }

    [HttpPost]
    [Authorize(Policy = TaxPermissions.TaxCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateTaxProfileRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateTaxProfileCommand(request.Code, request.Name, request.Type), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = TaxPermissions.TaxUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateTaxProfileRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateTaxProfileCommand(id, request.Name), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = TaxPermissions.TaxUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateTaxProfileCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = TaxPermissions.TaxUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateTaxProfileCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = TaxPermissions.TaxDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveTaxProfileCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/rates")]
    [Authorize(Policy = TaxPermissions.TaxUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddRate(Guid id, AddTaxRateRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddTaxRateCommand(id, request.Rate, request.EffectiveDate, request.ExpiryDate), cancellationToken);
        return NoContent();
    }
}

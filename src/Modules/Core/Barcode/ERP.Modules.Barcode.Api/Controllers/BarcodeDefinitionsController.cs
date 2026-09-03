using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Api.Contracts;
using ERP.Modules.Barcode.Application.Definitions.Commands.ClearBarcodeDefinitionDefault;
using ERP.Modules.Barcode.Application.Definitions.Commands.CreateBarcodeDefinition;
using ERP.Modules.Barcode.Application.Definitions.Commands.DeleteBarcodeDefinition;
using ERP.Modules.Barcode.Application.Definitions.Commands.SetBarcodeDefinitionDefault;
using ERP.Modules.Barcode.Application.Definitions.Dtos;
using ERP.Modules.Barcode.Application.Definitions.Queries.GetBarcodeDefinitionById;
using ERP.Modules.Barcode.Application.Definitions.Queries.SearchBarcodeDefinitions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Barcode.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Barcode.Api.Controllers;

[Route("api/v1/barcode/definitions")]
public sealed class BarcodeDefinitionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = BarcodePermissions.BarcodeDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BarcodeDefinitionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] string? entityType, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchBarcodeDefinitionsQuery(currentUser.RequireCompanyId(), parameters, entityType), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = BarcodePermissions.BarcodeDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<BarcodeDefinitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBarcodeDefinitionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = BarcodePermissions.BarcodeDefinitionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBarcodeDefinitionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateBarcodeDefinitionCommand(request.EntityType, request.BarcodeTemplateId, request.IsDefault), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/set-default")]
    [Authorize(Policy = BarcodePermissions.BarcodeDefinitionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetDefault(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SetBarcodeDefinitionDefaultCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/clear-default")]
    [Authorize(Policy = BarcodePermissions.BarcodeDefinitionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClearDefault(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ClearBarcodeDefinitionDefaultCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = BarcodePermissions.BarcodeDefinitionDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteBarcodeDefinitionCommand(id), cancellationToken);
        return NoContent();
    }
}

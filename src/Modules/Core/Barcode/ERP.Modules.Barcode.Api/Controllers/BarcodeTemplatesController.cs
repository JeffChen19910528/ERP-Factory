using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Api.Contracts;
using ERP.Modules.Barcode.Application.Templates.Commands.ActivateBarcodeTemplate;
using ERP.Modules.Barcode.Application.Templates.Commands.CreateBarcodeTemplate;
using ERP.Modules.Barcode.Application.Templates.Commands.DeactivateBarcodeTemplate;
using ERP.Modules.Barcode.Application.Templates.Commands.DeleteBarcodeTemplate;
using ERP.Modules.Barcode.Application.Templates.Commands.UpdateBarcodeTemplate;
using ERP.Modules.Barcode.Application.Templates.Dtos;
using ERP.Modules.Barcode.Application.Templates.Queries.GetBarcodeTemplateById;
using ERP.Modules.Barcode.Application.Templates.Queries.SearchBarcodeTemplates;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BarcodeSymbology = global::ERP.Modules.Barcode.Domain.Templates.BarcodeSymbology;
using BarcodeTemplateStatus = global::ERP.Modules.Barcode.Domain.Templates.BarcodeTemplateStatus;
using ERP.Modules.Barcode.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Barcode.Api.Controllers;

/// <summary>
/// Barcode Template management is direct, permission-gated Administrator action - no Workflow approval
/// (Business Rule 9, docs/specifications/usecases/core/BarcodeFoundation.md).
/// </summary>
[Route("api/v1/barcode/templates")]
public sealed class BarcodeTemplatesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = BarcodePermissions.BarcodeTemplateRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BarcodeTemplateDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] BarcodeSymbology? symbology, [FromQuery] BarcodeTemplateStatus? status,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchBarcodeTemplatesQuery(currentUser.RequireCompanyId(), parameters, symbology, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = BarcodePermissions.BarcodeTemplateRead)]
    [ProducesResponseType(typeof(ApiResponse<BarcodeTemplateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBarcodeTemplateByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = BarcodePermissions.BarcodeTemplateCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBarcodeTemplateRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBarcodeTemplateCommand(request.Name, request.Symbology, request.FormatPattern, request.Gs1Elements, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = BarcodePermissions.BarcodeTemplateUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateBarcodeTemplateRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateBarcodeTemplateCommand(id, request.FormatPattern, request.Gs1Elements, request.Remark), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = BarcodePermissions.BarcodeTemplateChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateBarcodeTemplateCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = BarcodePermissions.BarcodeTemplateChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateBarcodeTemplateCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = BarcodePermissions.BarcodeTemplateDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteBarcodeTemplateCommand(id), cancellationToken);
        return NoContent();
    }
}

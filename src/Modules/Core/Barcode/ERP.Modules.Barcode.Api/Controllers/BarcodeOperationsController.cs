using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Barcode.Api.Contracts;
using ERP.Modules.Barcode.Application.Operations.Dtos;
using ERP.Modules.Barcode.Application.Operations.Queries.GenerateBarcode;
using ERP.Modules.Barcode.Application.Operations.Queries.ParseBarcode;
using ERP.Modules.Barcode.Application.Operations.Queries.ValidateBarcode;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Barcode.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Barcode.Api.Controllers;

/// <summary>
/// Generate/Parse/Validate are stateless - no persistence, no mutation (Business Rule 4,
/// docs/specifications/usecases/core/BarcodeFoundation.md). This is the public entry point any business
/// module (Product, Warehouse, Bin, Lot, Batch, Serial, Shipment, Goods Receipt) will call in a future
/// sprint - see this feature's spec's own "Integration Points".
/// </summary>
[Route("api/v1/barcode")]
public sealed class BarcodeOperationsController(ISender sender) : ApiControllerBase
{
    [HttpPost("generate")]
    [Authorize(Policy = BarcodePermissions.BarcodeGenerate)]
    [ProducesResponseType(typeof(ApiResponse<GeneratedBarcodeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Generate(GenerateBarcodeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GenerateBarcodeQuery(request.EntityType, request.TemplateId, request.FieldValues), cancellationToken);
        return Success(result);
    }

    [HttpPost("parse")]
    [Authorize(Policy = BarcodePermissions.BarcodeParse)]
    [ProducesResponseType(typeof(ApiResponse<ParsedBarcodeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Parse(ParseBarcodeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ParseBarcodeQuery(request.RawValue, request.Symbology), cancellationToken);
        return Success(result);
    }

    [HttpPost("validate")]
    [Authorize(Policy = BarcodePermissions.BarcodeValidate)]
    [ProducesResponseType(typeof(ApiResponse<BarcodeValidationResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Validate(ValidateBarcodeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ValidateBarcodeQuery(request.RawValue, request.Symbology), cancellationToken);
        return Success(result);
    }
}

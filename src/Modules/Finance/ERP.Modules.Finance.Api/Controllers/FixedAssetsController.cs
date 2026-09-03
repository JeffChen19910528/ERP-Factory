using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.FixedAssets.Commands.AcquireFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.AddAdditionalCost;
using ERP.Modules.Finance.Application.FixedAssets.Commands.CreateFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.RevalueFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetCapitalization;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetDisposal;
using ERP.Modules.Finance.Application.FixedAssets.Commands.TransferFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.UpdateFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Queries.GetFixedAssetById;
using ERP.Modules.Finance.Application.FixedAssets.Queries.GetFixedAssetHistory;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchFixedAssets;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Fixed Asset owns the asset master and its lifecycle only - it never updates General Ledger directly.
/// Capitalize/Dispose/Retire/RejectCapitalization/RejectDisposal are never Fixed-Asset-specific endpoints
/// here - Workflow's own generic approve/reject endpoints are the only path, mirroring Voucher's/AP's own
/// precedent exactly (docs/specifications/usecases/finance/FixedAssetManagement.md).
/// </summary>
[Route("api/v1/finance/fixed-assets")]
public sealed class FixedAssetsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<FixedAssetDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? assetCategoryId, [FromQuery] string? status,
        [FromQuery] Guid? departmentId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchFixedAssetsQuery(currentUser.RequireCompanyId(), parameters, assetCategoryId, status, departmentId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetRead)]
    [ProducesResponseType(typeof(ApiResponse<FixedAssetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetFixedAssetByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetRead)]
    [ProducesResponseType(typeof(ApiResponse<FixedAssetHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetFixedAssetHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateFixedAssetRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateFixedAssetCommand(
                request.AssetName, request.AssetCategoryId, request.WarehouseLocationId, request.LocationDescription, request.DepartmentId,
                request.CustodianName, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateFixedAssetRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateFixedAssetCommand(
                id, request.AssetName, request.WarehouseLocationId, request.LocationDescription, request.DepartmentId,
                request.CustodianName, request.Remark),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/acquire")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetAcquire)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Acquire(Guid id, AcquireFixedAssetRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new AcquireFixedAssetCommand(id, request.AcquisitionDate, request.AcquisitionCost, request.SupplierId, request.SupplierInvoiceId, request.CurrencyId),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/add-additional-cost")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddAdditionalCost(Guid id, AddAdditionalCostRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddAdditionalCostCommand(id, request.Amount), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit-capitalization")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetCapitalize)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SubmitCapitalization(Guid id, SubmitFixedAssetCapitalizationRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new SubmitFixedAssetCapitalizationCommand(id, request.FiscalPeriodId, request.PostingDate, request.OffsetAccountId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transfer")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetTransfer)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Transfer(Guid id, TransferFixedAssetRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new TransferFixedAssetCommand(id, request.ToLocation, request.ToDepartmentId, request.ToCustodianName, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/revalue")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetRevalue)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Revalue(Guid id, RevalueFixedAssetRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RevalueFixedAssetCommand(id, request.NewValue, request.Reason, request.AppraisedBy), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit-disposal")]
    [Authorize(Policy = FinancePermissions.FinanceFixedAssetDispose)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SubmitDisposal(Guid id, SubmitFixedAssetDisposalRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new SubmitFixedAssetDisposalCommand(
                id, request.DisposalKind, request.DisposalProceeds, request.Reason, request.FiscalPeriodId, request.PostingDate,
                request.OffsetAccountId, request.GainLossAccountId),
            cancellationToken);
        return NoContent();
    }
}

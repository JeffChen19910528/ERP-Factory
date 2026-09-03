using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.TaxPosting.Commands.AdjustTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Commands.PostTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Commands.ReverseTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxPeriodStatus;
using ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxPostingById;
using ERP.Modules.Finance.Application.TaxPosting.Queries.PreviewTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxPostings;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>docs/specifications/usecases/finance/TaxPosting.md. Tax Posting History is the same paged Search
/// the "Tax Posting History" screen uses.</summary>
[Route("api/v1/finance/tax-postings")]
public sealed class TaxPostingsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpPost("preview")]
    [Authorize(Policy = FinancePermissions.FinanceTaxPostingPreview)]
    [ProducesResponseType(typeof(ApiResponse<TaxPostingPreviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview(PreviewTaxPostingRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new PreviewTaxPostingQuery(
                request.Direction, request.SourceReferenceType, request.SourceReferenceId, request.TaxProfileId, request.TaxableAmount,
                request.CurrencyId, request.FiscalPeriodId, request.PostingDate),
            cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceTaxPostingPost)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Post(PostTaxPostingRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new PostTaxPostingCommand(
                request.Direction, request.SourceReferenceType, request.SourceReferenceId, request.TaxProfileId, request.TaxableAmount,
                request.ContraAccountId, request.CurrencyId, request.FiscalPeriodId, request.PostingDate, request.Description),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceTaxPostingRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TaxPostingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] string? direction,
        [FromQuery] Guid? fiscalPeriodId, [FromQuery] string? sourceReferenceType, [FromQuery] Guid? sourceReferenceId,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchTaxPostingsQuery(
                currentUser.RequireCompanyId(), parameters, status, direction, fiscalPeriodId, sourceReferenceType, sourceReferenceId),
            cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceTaxPostingRead)]
    [ProducesResponseType(typeof(ApiResponse<TaxPostingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTaxPostingByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("{id:guid}/adjust")]
    [Authorize(Policy = FinancePermissions.FinanceTaxPostingAdjust)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Adjust(Guid id, AdjustTaxPostingRequest request, CancellationToken cancellationToken)
    {
        var adjustmentId = await sender.Send(
            new AdjustTaxPostingCommand(
                id, request.AdjustmentSourceReferenceId, request.AdjustmentTaxAmount, request.ContraAccountId, request.FiscalPeriodId,
                request.PostingDate, request.Reason),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = adjustmentId }, ApiResponse<Guid>.Ok(adjustmentId));
    }

    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceTaxPostingReverse)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reverse(Guid id, ReverseTaxPostingRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReverseTaxPostingCommand(id, request.ReversalReason, request.ReversalPostingDate), cancellationToken);
        return NoContent();
    }

    [HttpGet("~/api/v1/finance/tax-period-status")]
    [Authorize(Policy = FinancePermissions.FinanceTaxPeriodStatusRead)]
    [ProducesResponseType(typeof(ApiResponse<TaxPeriodStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTaxPeriodStatus([FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTaxPeriodStatusQuery(fiscalPeriodId), cancellationToken);
        return Success(result);
    }
}

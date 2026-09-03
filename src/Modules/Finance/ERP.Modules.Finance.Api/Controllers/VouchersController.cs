using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;
using ERP.Modules.Finance.Application.Vouchers.Commands.SubmitVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Queries.GetVoucherById;
using ERP.Modules.Finance.Application.Vouchers.Queries.SearchVouchers;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Voucher owns the accounting document and its approval; Journal owns the accounting entry; Ledger owns the
/// balance (docs/specifications/usecases/finance/Voucher.md). Approve/Reject are never Finance-specific
/// actions here - the Workflow module's own generic `PATCH /api/v1/core/workflow/{id}/approve|reject`
/// endpoints are the only path, gated by Workflow's own `Workflow.Approve`/`Workflow.Reject` policies.
/// </summary>
[Route("api/v1/finance/vouchers")]
public sealed class VouchersController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceVoucherRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<VoucherDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? fiscalPeriodId, [FromQuery] string? voucherType,
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchVouchersQuery(currentUser.RequireCompanyId(), parameters, fiscalPeriodId, voucherType, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceVoucherRead)]
    [ProducesResponseType(typeof(ApiResponse<VoucherDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetVoucherByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceVoucherCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateVoucherRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateVoucherCommand(
                request.VoucherNumber, request.VoucherType, request.FiscalPeriodId, request.PostingDate, request.Description, request.Lines),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceVoucherSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitVoucherCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceVoucherReverse)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Reverse(Guid id, ReverseVoucherRequest request, CancellationToken cancellationToken)
    {
        var reversalId = await sender.Send(new ReverseVoucherCommand(id, request.ReversalPostingDate), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = reversalId }, ApiResponse<Guid>.Ok(reversalId));
    }
}

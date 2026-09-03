using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.TaxPosting.Commands.CreateTaxSettlement;
using ERP.Modules.Finance.Application.TaxPosting.Commands.ReverseTaxSettlement;
using ERP.Modules.Finance.Application.TaxPosting.Commands.SettleTaxSettlement;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxSettlementById;
using ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxSettlementStatus;
using ERP.Modules.Finance.Application.TaxPosting.Queries.PreviewTaxSettlement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>docs/specifications/usecases/finance/TaxPosting.md - the periodic net settlement of accumulated
/// Input Tax against Output Tax for one Tax Profile in one Fiscal Period.</summary>
[Route("api/v1/finance/tax-settlements")]
public sealed class TaxSettlementsController(ISender sender) : ApiControllerBase
{
    [HttpPost("preview")]
    [Authorize(Policy = FinancePermissions.FinanceTaxSettlementRead)]
    [ProducesResponseType(typeof(ApiResponse<TaxSettlementPreviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview([FromQuery] Guid fiscalPeriodId, [FromQuery] Guid taxProfileId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new PreviewTaxSettlementQuery(fiscalPeriodId, taxProfileId), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceTaxSettlementCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateTaxSettlementRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateTaxSettlementCommand(request.FiscalPeriodId, request.TaxProfileId, request.SettlementDate, request.ClearingAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceTaxSettlementRead)]
    [ProducesResponseType(typeof(ApiResponse<TaxSettlementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTaxSettlementByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("{id:guid}/settle")]
    [Authorize(Policy = FinancePermissions.FinanceTaxSettlementSettle)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Settle(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SettleTaxSettlementCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceTaxSettlementReverse)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reverse(Guid id, ReverseTaxSettlementRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReverseTaxSettlementCommand(id, request.ReversalReason, request.ReversalPostingDate), cancellationToken);
        return NoContent();
    }

    [HttpGet("~/api/v1/finance/tax-settlement-status")]
    [Authorize(Policy = FinancePermissions.FinanceTaxSettlementRead)]
    [ProducesResponseType(typeof(ApiResponse<TaxSettlementStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus([FromQuery] Guid fiscalPeriodId, [FromQuery] Guid taxProfileId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTaxSettlementStatusQuery(fiscalPeriodId, taxProfileId), cancellationToken);
        return Success(result);
    }
}

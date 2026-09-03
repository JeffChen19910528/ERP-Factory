using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.CommissionCalculations.Commands.ApproveCommissionCalculation;
using ERP.Modules.Sales.Application.CommissionCalculations.Commands.RejectCommissionCalculation;
using ERP.Modules.Sales.Application.CommissionCalculations.Commands.SettleCommissionCalculation;
using ERP.Modules.Sales.Application.CommissionCalculations.Commands.VoidCommissionCalculation;
using ERP.Modules.Sales.Application.CommissionCalculations.Dtos;
using ERP.Modules.Sales.Application.CommissionCalculations.Queries.GetCommissionCalculationById;
using ERP.Modules.Sales.Application.CommissionCalculations.Queries.SearchCommissionCalculations;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// Read + lifecycle for the Commission feature's `CommissionCalculation` aggregate - the computed,
/// one-per-Sales-Order fact of what a Salesperson earned. There is deliberately no Create endpoint: a
/// CommissionCalculation is only ever created automatically by SalesOrderClosedCommissionHandler
/// reacting to a Sales Order reaching Closed (see that handler's own doc comment). Approve/Reject/Settle/
/// Void are direct, permission-gated status changes rather than full Workflow-module integration - see
/// CommissionCalculation.Approve's own doc comment for the reasoning.
/// </summary>
[Route("api/v1/sales/commission-calculations")]
public sealed class CommissionCalculationsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesCommissionCalculationRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CommissionCalculationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] Guid? salespersonId,
        [FromQuery] Guid? salesOrderId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchCommissionCalculationsQuery(currentUser.RequireCompanyId(), parameters, status, salespersonId, salesOrderId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesCommissionCalculationRead)]
    [ProducesResponseType(typeof(ApiResponse<CommissionCalculationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCommissionCalculationByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPatch("{id:guid}/approve")]
    [Authorize(Policy = SalesPermissions.SalesCommissionCalculationApprove)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ApproveCommissionCalculationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/reject")]
    [Authorize(Policy = SalesPermissions.SalesCommissionCalculationReject)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reject(Guid id, RejectCommissionCalculationRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RejectCommissionCalculationCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/settle")]
    [Authorize(Policy = SalesPermissions.SalesCommissionCalculationSettle)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Settle(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SettleCommissionCalculationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/void")]
    [Authorize(Policy = SalesPermissions.SalesCommissionCalculationVoid)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Void(Guid id, VoidCommissionCalculationRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new VoidCommissionCalculationCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }
}

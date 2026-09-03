using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.SalesReturns.Commands.CancelSalesReturn;
using ERP.Modules.Sales.Application.SalesReturns.Commands.CreateSalesReturn;
using ERP.Modules.Sales.Application.SalesReturns.Commands.SubmitSalesReturn;
using ERP.Modules.Sales.Application.SalesReturns.Dtos;
using ERP.Modules.Sales.Application.SalesReturns.Queries.GetSalesReturnById;
using ERP.Modules.Sales.Application.SalesReturns.Queries.GetSalesReturnDashboard;
using ERP.Modules.Sales.Application.SalesReturns.Queries.SearchSalesReturns;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// There is no Approve/Reject endpoint here by design: Submit starts a Workflow approval instance
/// (see SubmitSalesReturnCommandHandler) and the approve/reject decision is made through the Workflow
/// module's own API (`PATCH /api/v1/core/workflow/{workflowInstanceId}/approve` or `/reject`, using
/// the `workflowInstanceId` returned on this return's GetById response) - never here directly, per
/// docs/specifications/workflows/ApprovalWorkflow.md, the same pattern QuotationsController established.
/// </summary>
[Route("api/v1/sales/returns")]
public sealed class SalesReturnsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesReturnRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SalesReturnDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchSalesReturnsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesReturnRead)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSalesReturnByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("dashboard")]
    [Authorize(Policy = SalesPermissions.SalesReturnRead)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSalesReturnDashboardQuery(currentUser.RequireCompanyId()), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesReturnCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateSalesReturnRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateSalesReturnCommand(
            request.Code, request.SalesOrderId, request.WarehouseId, request.ReturnDate, request.Reason, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("{id:guid}/submit")]
    [Authorize(Policy = SalesPermissions.SalesReturnSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitSalesReturnCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = SalesPermissions.SalesReturnUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelSalesReturnCommand(id), cancellationToken);
        return NoContent();
    }
}

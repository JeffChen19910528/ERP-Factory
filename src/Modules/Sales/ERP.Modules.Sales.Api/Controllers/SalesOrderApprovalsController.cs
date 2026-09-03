using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.ApproveSalesOrder;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.DelegateApprovalStep;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.EscalateApprovalStep;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.OverrideSalesOrderApproval;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.RecallSalesOrder;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.RejectSalesOrder;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetSalesOrderApprovalHistory;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetSalesOrderApprovalStatus;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// The Sales Order Approval feature's per-order REST surface. Submit lives on SalesOrdersController
/// (`PATCH /api/v1/sales/orders/{id}/submit`, unchanged route, now backed by
/// SubmitSalesOrderForApprovalCommand) since it is conceptually still "an action on the order"; every
/// other approval action lives here under its own `/approval` sub-resource. See
/// src/Modules/Sales/README.md's Workflow Review section for the full design rationale (SalesOrderApproval
/// vs. the generic Workflow module).
/// </summary>
[Route("api/v1/sales/orders/{salesOrderId:guid}/approval")]
public sealed class SalesOrderApprovalsController(ISender sender) : ApiControllerBase
{
    [HttpGet("status")]
    [Authorize(Policy = SalesPermissions.SalesOrderRead)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderApprovalDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid salesOrderId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSalesOrderApprovalStatusQuery(salesOrderId), cancellationToken);
        return Success(result);
    }

    [HttpGet("history")]
    [Authorize(Policy = SalesPermissions.SalesOrderRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<ApprovalHistoryEntryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid salesOrderId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSalesOrderApprovalHistoryQuery(salesOrderId), cancellationToken);
        return Success(result);
    }

    [HttpPost("approve")]
    [Authorize(Policy = SalesPermissions.SalesOrderApprove)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid salesOrderId, ApproveSalesOrderRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ApproveSalesOrderCommand(salesOrderId, request.StepNumber, request.Comment), cancellationToken);
        return NoContent();
    }

    [HttpPost("reject")]
    [Authorize(Policy = SalesPermissions.SalesOrderReject)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reject(Guid salesOrderId, RejectSalesOrderRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RejectSalesOrderCommand(salesOrderId, request.StepNumber, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPost("recall")]
    [Authorize(Policy = SalesPermissions.SalesOrderSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Recall(Guid salesOrderId, CancellationToken cancellationToken)
    {
        await sender.Send(new RecallSalesOrderCommand(salesOrderId), cancellationToken);
        return NoContent();
    }

    [HttpPost("delegate")]
    [Authorize(Policy = SalesPermissions.SalesOrderApprove)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delegate(Guid salesOrderId, DelegateApprovalStepRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new DelegateApprovalStepCommand(salesOrderId, request.StepNumber, request.ToApproverId), cancellationToken);
        return NoContent();
    }

    [HttpPost("escalate")]
    [Authorize(Policy = SalesPermissions.SalesOrderApprove)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Escalate(Guid salesOrderId, EscalateApprovalStepRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new EscalateApprovalStepCommand(salesOrderId, request.StepNumber, request.Reason), cancellationToken);
        return NoContent();
    }

    /// <summary>Administrative bypass - see OverrideSalesOrderApprovalCommand's doc comment. This is the
    /// only endpoint in the Sales module gated by `Sales.Order.Override`.</summary>
    [HttpPost("override")]
    [Authorize(Policy = SalesPermissions.SalesOrderOverride)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Override(Guid salesOrderId, OverrideSalesOrderApprovalRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new OverrideSalesOrderApprovalCommand(salesOrderId, request.Approved, request.Reason), cancellationToken);
        return NoContent();
    }
}

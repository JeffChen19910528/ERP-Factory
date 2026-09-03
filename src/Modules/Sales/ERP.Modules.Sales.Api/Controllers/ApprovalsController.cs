using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetApprovalDashboard;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.SearchPendingApprovals;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>Cross-order approval views - the Approval Inbox / Pending Approval List and the Dashboard.
/// See SearchPendingApprovalsQuery's doc comment for the "visible to anyone with Sales.Order.Approve,
/// not filtered by the current user's specific role" simplification.</summary>
[Route("api/v1/sales/approvals")]
public sealed class ApprovalsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet("pending")]
    [Authorize(Policy = SalesPermissions.SalesOrderApprove)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PendingApprovalSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPending([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPendingApprovalsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("dashboard")]
    [Authorize(Policy = SalesPermissions.SalesOrderApprove)]
    [ProducesResponseType(typeof(ApiResponse<ApprovalDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetApprovalDashboardQuery(currentUser.RequireCompanyId()), cancellationToken);
        return Success(result);
    }
}

using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Api.Contracts;
using ERP.Modules.Purchase.Application.PurchaseRequests.Commands.CancelPurchaseRequest;
using ERP.Modules.Purchase.Application.PurchaseRequests.Commands.CreatePurchaseRequest;
using ERP.Modules.Purchase.Application.PurchaseRequests.Commands.SubmitPurchaseRequest;
using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using ERP.Modules.Purchase.Application.PurchaseRequests.Queries.GetPurchaseRequestById;
using ERP.Modules.Purchase.Application.PurchaseRequests.Queries.SearchPurchaseRequests;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Purchase.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Purchase.Api.Controllers;

/// <summary>
/// There is no Approve/Reject endpoint here by design: Submit starts a Workflow approval instance (see
/// SubmitPurchaseRequestCommandHandler) and the approve/reject decision is made through the Workflow
/// module's own API (`PATCH /api/v1/core/workflow/{workflowInstanceId}/approve` or `/reject`, using the
/// `workflowInstanceId` returned on this Purchase Request's GetById response) - never here directly.
/// </summary>
[Route("api/v1/purchase/purchase-requests")]
public sealed class PurchaseRequestsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseRequestRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PurchaseRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPurchaseRequestsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseRequestRead)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPurchaseRequestByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseRequestCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePurchaseRequestRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreatePurchaseRequestCommand(
            request.Code, request.DepartmentId, request.Priority, request.RequiredDate, request.CostCenter,
            request.BudgetReference, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseRequestSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitPurchaseRequestCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseRequestCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelPurchaseRequestCommand(id), cancellationToken);
        return NoContent();
    }
}

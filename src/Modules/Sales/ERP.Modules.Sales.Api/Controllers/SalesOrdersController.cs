using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.SalesOrders.Commands.AddSalesOrderLine;
using ERP.Modules.Sales.Application.SalesOrders.Commands.CancelSalesOrder;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.SubmitSalesOrderForApproval;
using ERP.Modules.Sales.Application.SalesOrders.Commands.CloseSalesOrder;
using ERP.Modules.Sales.Application.SalesOrders.Commands.CreateSalesOrder;
using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using ERP.Modules.Sales.Application.SalesOrders.Queries.GetSalesOrderById;
using ERP.Modules.Sales.Application.SalesOrders.Queries.SearchSalesOrders;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// docs/specifications/usecases/sales/CreateSalesOrder.md's REST API section. Route uses
/// api/v1/sales/orders (matching docs/specifications/blueprints/SalesBlueprint.md's
/// /api/sales/orders, versioned per docs/standards/api-standard.md alongside every other module).
/// Permission policies use the `Sales.Order.*` prefix per
/// docs/metadata/document-types/sales-order.metadata.md's Security section (Permission Prefix:
/// Sales.Order) - there is no Approve/Reject endpoint here by design: Submit starts a Workflow
/// approval instance and the decision is made through the Workflow module's own API
/// (`PATCH /api/v1/core/workflow/{workflowInstanceId}/approve|reject`, using the `workflowInstanceId`
/// returned on this order's GetById response), never here directly - see QuotationsController for the
/// identical pattern established for Quotation.
/// </summary>
[Route("api/v1/sales/orders")]
public sealed class SalesOrdersController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesOrderRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SalesOrderDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchSalesOrdersQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesOrderRead)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSalesOrderByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesOrderCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateSalesOrderRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateSalesOrderCommand(
            request.CustomerId, request.WarehouseId, request.CurrencyId, request.PriceListId, request.ExchangeRate,
            request.OrderDate, request.DeliveryDate, request.SalespersonId, request.DepartmentId, request.ProjectId,
            request.DocumentDiscountPercentage, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/lines")]
    [Authorize(Policy = SalesPermissions.SalesOrderUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddLine(Guid id, AddSalesOrderLineRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddSalesOrderLineCommand(id, request.Line), cancellationToken);
        return NoContent();
    }

    /// <summary>Starts the Sales Order Approval feature's chain resolution + Workflow instance - see
    /// SalesOrderApprovalsController for Approve/Reject/Recall/Delegate/Escalate/Override.</summary>
    [HttpPatch("{id:guid}/submit")]
    [Authorize(Policy = SalesPermissions.SalesOrderSubmit)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        var approvalId = await sender.Send(new SubmitSalesOrderForApprovalCommand(id), cancellationToken);
        return Success(approvalId);
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = SalesPermissions.SalesOrderUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelSalesOrderCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/close")]
    [Authorize(Policy = SalesPermissions.SalesOrderUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseSalesOrderCommand(id), cancellationToken);
        return NoContent();
    }
}

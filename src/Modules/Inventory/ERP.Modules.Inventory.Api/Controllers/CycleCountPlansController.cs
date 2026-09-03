using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.CancelCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.CompleteCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.CreateCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.RecordPhysicalCount;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.RequestCycleCountTaskRecount;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.SubmitCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.Dtos;
using ERP.Modules.Inventory.Application.CycleCounts.Queries.GetCountSheet;
using ERP.Modules.Inventory.Application.CycleCounts.Queries.GetCycleCountPlanById;
using ERP.Modules.Inventory.Application.CycleCounts.Queries.SearchCycleCountPlans;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Inventory.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Inventory.Api.Controllers;

/// <summary>
/// There is no direct "approve"/"reject" endpoint here by design: Submit starts a Workflow approval instance
/// and the decision is applied entirely by CycleCountWorkflowOutcomeHandler. Approval alone does not post to
/// Inventory - `POST /{id}/complete` is the distinct, explicit action that does, mirroring
/// PurchaseReturnsController exactly.
/// </summary>
[Route("api/v1/inventory/cycle-count-plans")]
public sealed class CycleCountPlansController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CycleCountPlanDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCycleCountPlansQuery(currentUser.RequireCompanyId(), parameters, warehouseId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountRead)]
    [ProducesResponseType(typeof(ApiResponse<CycleCountPlanDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCycleCountPlanByIdQuery(id), cancellationToken);
        return Success(result);
    }

    /// <summary>A field-ready projection of the Plan's own Tasks - see GetCountSheetQuery's own doc
    /// comment.</summary>
    [HttpGet("{id:guid}/count-sheet")]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountRead)]
    [ProducesResponseType(typeof(ApiResponse<CountSheetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCountSheet(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCountSheetQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCycleCountPlanRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateCycleCountPlanCommand(request.WarehouseId, request.PlanDate, request.Remark, request.Tasks), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/tasks/{taskId:guid}/count")]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountCreate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RecordPhysicalCount(Guid id, Guid taskId, RecordPhysicalCountRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RecordPhysicalCountCommand(id, taskId, request.CountedQuantity, request.Remark), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/tasks/{taskId:guid}/recount")]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountCreate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RequestRecount(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await sender.Send(new RequestCycleCountTaskRecountCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitCycleCountPlanCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Approved -> Completed: posts one Inventory Adjustment per non-zero-variance Task, then
    /// transitions the status. See CompleteCycleCountPlanCommand's own doc comment.</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteCycleCountPlanCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = InventoryPermissions.InventoryCycleCountCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelCycleCountPlanCommand(id), cancellationToken);
        return NoContent();
    }
}

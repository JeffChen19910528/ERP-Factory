using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Api.Contracts;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.AssignWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CancelWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.ChangeWarehouseTaskPriority;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CompleteWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CreateWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.StartWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskById;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.SearchWarehouseTasks;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;
using WarehouseTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskStatus;
using WarehouseTaskType = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskType;
using ERP.Modules.WarehouseManagement.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.WarehouseManagement.Api.Controllers;

/// <summary>
/// Warehouse Task execution is direct, permission-gated action - no Workflow approval (Business Rule 8,
/// docs/specifications/usecases/warehouse/WarehouseTask.md). Completion never calls Inventory - see
/// CompleteWarehouseTaskCommand's own doc comment.
/// </summary>
[Route("api/v1/warehouse-management/warehouse-tasks")]
public sealed class WarehouseTasksController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<WarehouseTaskDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? warehouseId, [FromQuery] Guid? productId,
        [FromQuery] WarehouseTaskType? taskType, [FromQuery] WarehouseTaskStatus? status, [FromQuery] WarehouseTaskPriority? priority,
        [FromQuery] Guid? assignedToUserId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchWarehouseTasksQuery(currentUser.RequireCompanyId(), parameters, warehouseId, productId, taskType, status, priority, assignedToUserId),
            cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskRead)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWarehouseTaskByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<WarehouseTaskHistoryEntryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWarehouseTaskHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateWarehouseTaskRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateWarehouseTaskCommand(
                request.TaskType, request.WarehouseId, request.ProductId, request.Quantity, request.LotNumber,
                request.BatchNumber, request.SerialNumbers, request.SourceBinId, request.DestinationBinId,
                request.Priority, request.SourceReferenceType, request.SourceReferenceId, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskAssign)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Assign(Guid id, AssignWarehouseTaskRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AssignWarehouseTaskCommand(id, request.AssignedToUserId, request.AssignedToUserName), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/priority")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskChangePriority)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePriority(Guid id, ChangeWarehouseTaskPriorityRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangeWarehouseTaskPriorityCommand(id, request.Priority), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/start")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskStart)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Start(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new StartWarehouseTaskCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteWarehouseTaskCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWarehouseTaskCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelWarehouseTaskCommand(id), cancellationToken);
        return NoContent();
    }
}

using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Workflow.Api.Contracts;
using ERP.Modules.Workflow.Application.Instances.Commands.ApproveWorkflowInstance;
using ERP.Modules.Workflow.Application.Instances.Commands.CancelWorkflowInstance;
using ERP.Modules.Workflow.Application.Instances.Commands.CompleteWorkflowInstance;
using ERP.Modules.Workflow.Application.Instances.Commands.RejectWorkflowInstance;
using ERP.Modules.Workflow.Application.Instances.Commands.ResubmitWorkflowInstance;
using ERP.Modules.Workflow.Application.Instances.Commands.ReturnWorkflowInstance;
using ERP.Modules.Workflow.Application.Instances.Commands.StartWorkflowInstance;
using ERP.Modules.Workflow.Application.Instances.Dtos;
using ERP.Modules.Workflow.Application.Instances.Queries.GetPendingApproval;
using ERP.Modules.Workflow.Application.Instances.Queries.GetWorkflowInstanceById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Workflow.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Workflow.Api.Controllers;

[Route("api/v1/core/workflow")]
public sealed class WorkflowInstancesController(ISender sender) : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    [Authorize(Policy = WorkflowPermissions.WorkflowView)]
    [ProducesResponseType(typeof(ApiResponse<WorkflowInstanceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWorkflowInstanceByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("pending")]
    [Authorize(Policy = WorkflowPermissions.WorkflowApprove)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<WorkflowInstanceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingApproval(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPendingApprovalQuery(), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WorkflowPermissions.WorkflowSubmit)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Start(StartWorkflowInstanceRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new StartWorkflowInstanceCommand(request.WorkflowDefinitionId, request.TargetModule, request.TargetEntityId),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("{id:guid}/approve")]
    [Authorize(Policy = WorkflowPermissions.WorkflowApprove)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, ApproveWorkflowInstanceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ApproveWorkflowInstanceCommand(id, request.Comment), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/reject")]
    [Authorize(Policy = WorkflowPermissions.WorkflowReject)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reject(Guid id, RejectWorkflowInstanceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RejectWorkflowInstanceCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/return")]
    [Authorize(Policy = WorkflowPermissions.WorkflowReturn)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Return(Guid id, ReturnWorkflowInstanceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReturnWorkflowInstanceCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/resubmit")]
    [Authorize(Policy = WorkflowPermissions.WorkflowSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Resubmit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ResubmitWorkflowInstanceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = WorkflowPermissions.WorkflowCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelWorkflowInstanceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/complete")]
    [Authorize(Policy = WorkflowPermissions.WorkflowAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteWorkflowInstanceCommand(id), cancellationToken);
        return NoContent();
    }
}

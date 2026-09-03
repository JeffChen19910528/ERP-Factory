using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Workflow.Api.Contracts;
using ERP.Modules.Workflow.Application.Definitions.Commands.AddWorkflowStep;
using ERP.Modules.Workflow.Application.Definitions.Commands.CreateWorkflowDefinition;
using ERP.Modules.Workflow.Application.Definitions.Commands.DisableWorkflowDefinition;
using ERP.Modules.Workflow.Application.Definitions.Commands.EnableWorkflowDefinition;
using ERP.Modules.Workflow.Application.Definitions.Dtos;
using ERP.Modules.Workflow.Application.Definitions.Queries.GetWorkflowDefinitionById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Workflow.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Workflow.Api.Controllers;

[Route("api/v1/core/workflow-definitions")]
public sealed class WorkflowDefinitionsController(ISender sender) : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    [Authorize(Policy = WorkflowPermissions.WorkflowDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDefinitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWorkflowDefinitionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WorkflowPermissions.WorkflowDefinitionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateWorkflowDefinitionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateWorkflowDefinitionCommand(request.Code, request.Name, request.Type, request.TargetModule),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/steps")]
    [Authorize(Policy = WorkflowPermissions.WorkflowDefinitionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddStep(Guid id, AddWorkflowStepRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new AddWorkflowStepCommand(id, request.Level, request.ApproverRoleId, request.ApproverUserId, request.TimeoutHours),
            cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/disable")]
    [Authorize(Policy = WorkflowPermissions.WorkflowDefinitionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DisableWorkflowDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/enable")]
    [Authorize(Policy = WorkflowPermissions.WorkflowDefinitionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Enable(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new EnableWorkflowDefinitionCommand(id), cancellationToken);
        return NoContent();
    }
}

using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Api.Contracts;
using ERP.Modules.Reporting.Application.ReportExecutions.Commands.RunReport;
using ERP.Modules.Reporting.Application.ReportExecutions.Commands.RunReportAsync;
using ERP.Modules.Reporting.Application.ReportExecutions.Dtos;
using ERP.Modules.Reporting.Application.ReportExecutions.Queries.GetExecutionResult;
using ERP.Modules.Reporting.Application.ReportExecutions.Queries.GetExecutionStatus;
using ERP.Modules.Reporting.Application.ReportExecutions.Queries.SearchExecutionHistory;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Reporting.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Reporting.Api.Controllers;

[Route("api/v1/core/report-executions")]
public sealed class ReportExecutionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = ReportingPermissions.ReportingExecutionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ReportExecutionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? reportDefinitionId,
        [FromQuery] string? status,
        [FromQuery] PagedQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchExecutionHistoryQuery(currentUser.TenantId, reportDefinitionId, status, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = ReportingPermissions.ReportingExecutionRead)]
    [ProducesResponseType(typeof(ApiResponse<ReportExecutionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetExecutionStatusQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/download")]
    [Authorize(Policy = ReportingPermissions.ReportingExecutionRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await sender.Send(new GetExecutionResultQuery(id), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>Synchronous run for small/interactive reports - returns the exported bytes directly.</summary>
    [HttpPost("{reportDefinitionId:guid}/run")]
    [Authorize(Policy = ReportingPermissions.ReportingExecutionRun)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Run(Guid reportDefinitionId, RunReportRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RunReportCommand(reportDefinitionId, request.Parameters, request.OutputFormat), cancellationToken);
        return File(result.Content, result.ContentType, result.FileName);
    }

    /// <summary>Queues the run via the existing Hangfire scheduler and returns immediately with the execution id for polling.</summary>
    [HttpPost("{reportDefinitionId:guid}/run-async")]
    [Authorize(Policy = ReportingPermissions.ReportingExecutionRun)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RunAsync(Guid reportDefinitionId, RunReportRequest request, CancellationToken cancellationToken)
    {
        var executionId = await sender.Send(new RunReportAsyncCommand(reportDefinitionId, request.Parameters, request.OutputFormat), cancellationToken);
        return AcceptedAtAction(nameof(GetStatus), new { id = executionId }, ApiResponse<Guid>.Ok(executionId));
    }
}

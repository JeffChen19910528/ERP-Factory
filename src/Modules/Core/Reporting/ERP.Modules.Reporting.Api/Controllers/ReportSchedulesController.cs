using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Api.Contracts;
using ERP.Modules.Reporting.Application.ReportSchedules.Commands.CreateReportSchedule;
using ERP.Modules.Reporting.Application.ReportSchedules.Commands.DeleteReportSchedule;
using ERP.Modules.Reporting.Application.ReportSchedules.Commands.UpdateReportSchedule;
using ERP.Modules.Reporting.Application.ReportSchedules.Dtos;
using ERP.Modules.Reporting.Application.ReportSchedules.Queries.GetReportScheduleById;
using ERP.Modules.Reporting.Application.ReportSchedules.Queries.SearchReportSchedules;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Reporting.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Reporting.Api.Controllers;

[Route("api/v1/core/report-schedules")]
public sealed class ReportSchedulesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = ReportingPermissions.ReportingScheduleRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ReportScheduleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? reportDefinitionId,
        [FromQuery] PagedQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchReportSchedulesQuery(currentUser.TenantId, reportDefinitionId, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = ReportingPermissions.ReportingScheduleRead)]
    [ProducesResponseType(typeof(ApiResponse<ReportScheduleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetReportScheduleByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = ReportingPermissions.ReportingScheduleCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateReportScheduleRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateReportScheduleCommand(request.ReportDefinitionId, request.Name, request.CronExpression, request.Parameters, request.OutputFormat, request.RecipientEmail),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = ReportingPermissions.ReportingScheduleUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateReportScheduleRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateReportScheduleCommand(id, request.Name, request.CronExpression, request.Parameters, request.OutputFormat, request.RecipientEmail),
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = ReportingPermissions.ReportingScheduleDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteReportScheduleCommand(id), cancellationToken);
        return NoContent();
    }
}

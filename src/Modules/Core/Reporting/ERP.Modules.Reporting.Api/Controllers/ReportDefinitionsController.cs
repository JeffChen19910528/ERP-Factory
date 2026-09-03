using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Api.Contracts;
using ERP.Modules.Reporting.Application.ReportDefinitions.Commands.ActivateReportDefinition;
using ERP.Modules.Reporting.Application.ReportDefinitions.Commands.ArchiveReportDefinition;
using ERP.Modules.Reporting.Application.ReportDefinitions.Commands.CreateReportDefinition;
using ERP.Modules.Reporting.Application.ReportDefinitions.Commands.DeactivateReportDefinition;
using ERP.Modules.Reporting.Application.ReportDefinitions.Commands.UpdateReportDefinition;
using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;
using ERP.Modules.Reporting.Application.ReportDefinitions.Queries.GetReportDefinitionById;
using ERP.Modules.Reporting.Application.ReportDefinitions.Queries.SearchReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Reporting.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Reporting.Api.Controllers;

[Route("api/v1/core/report-definitions")]
public sealed class ReportDefinitionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = ReportingPermissions.ReportingDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ReportDefinitionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] string? providerKey,
        [FromQuery] string? status,
        [FromQuery] string? code,
        [FromQuery] PagedQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchReportDefinitionsQuery(currentUser.TenantId, providerKey, status, code, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = ReportingPermissions.ReportingDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<ReportDefinitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetReportDefinitionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = ReportingPermissions.ReportingDefinitionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateReportDefinitionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateReportDefinitionCommand(request.Code, request.Name, request.Description, request.ProviderKey, request.Template, request.Parameters),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = ReportingPermissions.ReportingDefinitionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateReportDefinitionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateReportDefinitionCommand(id, request.Name, request.Description, request.ProviderKey, request.Template, request.Parameters),
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = ReportingPermissions.ReportingDefinitionActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateReportDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = ReportingPermissions.ReportingDefinitionDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateReportDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = ReportingPermissions.ReportingDefinitionArchive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveReportDefinitionCommand(id), cancellationToken);
        return NoContent();
    }
}

using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Audit.Application.AuditLogs.Dtos;
using ERP.Modules.Audit.Application.AuditLogs.Queries.GetAuditLogById;
using ERP.Modules.Audit.Application.AuditLogs.Queries.SearchAuditLogs;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Audit.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Audit.Api.Controllers;

/// <summary>Read-only by design - audit records are never created or modified through this API; only the AuditEntryRequested event pipeline writes them.</summary>
[Route("api/v1/core/audit-logs")]
public sealed class AuditLogsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuditPermissions.AuditRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] string? moduleName,
        [FromQuery] string? entityName,
        [FromQuery] string? entityId,
        [FromQuery] PagedQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchAuditLogsQuery(currentUser.TenantId, moduleName, entityName, entityId, parameters),
            cancellationToken);

        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuditPermissions.AuditRead)]
    [ProducesResponseType(typeof(ApiResponse<AuditLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAuditLogByIdQuery(id), cancellationToken);
        return Success(result);
    }
}

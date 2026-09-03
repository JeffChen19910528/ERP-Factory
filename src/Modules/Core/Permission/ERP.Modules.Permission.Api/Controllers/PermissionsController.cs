using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Permission.Api.Contracts;
using ERP.Modules.Permission.Application.Catalog.Commands.DeprecatePermission;
using ERP.Modules.Permission.Application.Catalog.Commands.RegisterPermission;
using ERP.Modules.Permission.Application.Catalog.Queries.GetPermissionCatalog;
using ERP.Modules.Permission.Application.Roles.Queries.ResolvePermissions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Permission.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Permission.Api.Controllers;

[Route("api/v1/core/permissions")]
public sealed class PermissionsController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// Public read API other modules call to resolve the effective permission set of a set of Role
    /// ids (module-boundary-standard.md: cross-module reads only through the owning module's Public
    /// API). Requires authentication only, not a specific permission - it backs the login flow itself.
    /// </summary>
    [HttpGet("resolve")]
    [Authorize]
    [ProducesResponseType(typeof(string[]), StatusCodes.Status200OK)]
    public async Task<IActionResult> Resolve([FromQuery] Guid[] roleIds, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ResolvePermissionsQuery(roleIds), cancellationToken);
        return Ok(result);
    }

    [HttpGet("catalog")]
    [Authorize(Policy = PermissionPermissions.PermissionCatalogRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<PermissionDefinitionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Catalog(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPermissionCatalogQuery(), cancellationToken);
        return Success(result);
    }

    [HttpPost("catalog")]
    [Authorize(Policy = PermissionPermissions.PermissionCatalogRegister)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterPermissionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new RegisterPermissionCommand(request.Module, request.Resource, request.Action, request.Description),
            cancellationToken);

        return CreatedAtAction(nameof(Catalog), ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("catalog/{id:guid}/deprecate")]
    [Authorize(Policy = PermissionPermissions.PermissionCatalogRegister)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deprecate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeprecatePermissionCommand(id), cancellationToken);
        return NoContent();
    }
}

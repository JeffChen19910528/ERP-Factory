using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Api.Contracts;
using ERP.Modules.Permission.Application.Roles.Commands.ArchiveRole;
using ERP.Modules.Permission.Application.Roles.Commands.CreateRole;
using ERP.Modules.Permission.Application.Roles.Commands.DisableRole;
using ERP.Modules.Permission.Application.Roles.Commands.EnableRole;
using ERP.Modules.Permission.Application.Roles.Commands.GrantPermission;
using ERP.Modules.Permission.Application.Roles.Commands.RevokePermission;
using ERP.Modules.Permission.Application.Roles.Commands.UpdateRole;
using ERP.Modules.Permission.Application.Roles.Dtos;
using ERP.Modules.Permission.Application.Roles.Queries.GetRoleById;
using ERP.Modules.Permission.Application.Roles.Queries.SearchRoles;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Permission.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Permission.Api.Controllers;

[Route("api/v1/core/roles")]
public sealed class RolesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionPermissions.PermissionRoleRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RoleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchRolesQuery(currentUser.TenantId, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionPermissions.PermissionRoleRead)]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRoleByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = PermissionPermissions.PermissionRoleCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateRoleCommand(request.Code, request.Name, request.Description), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionPermissions.PermissionRoleUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateRoleCommand(id, request.Name, request.Description), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/disable")]
    [Authorize(Policy = PermissionPermissions.PermissionRoleUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DisableRoleCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/enable")]
    [Authorize(Policy = PermissionPermissions.PermissionRoleUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Enable(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new EnableRoleCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionPermissions.PermissionRoleDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveRoleCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/permissions")]
    [Authorize(Policy = PermissionPermissions.PermissionRoleAssignPermission)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GrantPermission(Guid id, GrantPermissionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new GrantPermissionCommand(id, request.PermissionCode), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/permissions/{permissionCode}")]
    [Authorize(Policy = PermissionPermissions.PermissionRoleAssignPermission)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokePermission(Guid id, string permissionCode, CancellationToken cancellationToken)
    {
        await sender.Send(new RevokePermissionCommand(id, permissionCode), cancellationToken);
        return NoContent();
    }
}

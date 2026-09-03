using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Identity.Api.Contracts;
using ERP.Modules.Identity.Application.Users.Commands.AssignCompany;
using ERP.Modules.Identity.Application.Users.Commands.AssignRole;
using ERP.Modules.Identity.Application.Users.Commands.ChangePassword;
using ERP.Modules.Identity.Application.Users.Commands.CreateUser;
using ERP.Modules.Identity.Application.Users.Commands.DeleteUser;
using ERP.Modules.Identity.Application.Users.Commands.DisableUser;
using ERP.Modules.Identity.Application.Users.Commands.EnableUser;
using ERP.Modules.Identity.Application.Users.Commands.LockUser;
using ERP.Modules.Identity.Application.Users.Commands.RemoveCompany;
using ERP.Modules.Identity.Application.Users.Commands.RemoveRole;
using ERP.Modules.Identity.Application.Users.Commands.UnlockUser;
using ERP.Modules.Identity.Application.Users.Dtos;
using ERP.Modules.Identity.Application.Users.Queries.GetUserById;
using ERP.Modules.Identity.Application.Users.Queries.SearchUsers;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Identity.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Identity.Api.Controllers;

[Route("api/v1/core/users")]
public sealed class UsersController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = IdentityPermissions.IdentityUserRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchUsersQuery(currentUser.TenantId, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = IdentityPermissions.IdentityUserRead)]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetUserByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = IdentityPermissions.IdentityUserCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateUserCommand(
                currentUser.TenantId,
                request.UserName,
                request.DisplayName,
                request.Email,
                request.Password,
                request.InitialCompanyId,
                request.InitialRoleId),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("{id:guid}/password")]
    [Authorize(Policy = IdentityPermissions.IdentityUserUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(Guid id, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangePasswordCommand(id, request.NewPassword), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/lock")]
    [Authorize(Policy = IdentityPermissions.IdentityUserLock)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Lock(Guid id, LockUserRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new LockUserCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/unlock")]
    [Authorize(Policy = IdentityPermissions.IdentityUserUnlock)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unlock(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new UnlockUserCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/disable")]
    [Authorize(Policy = IdentityPermissions.IdentityUserUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DisableUserCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/enable")]
    [Authorize(Policy = IdentityPermissions.IdentityUserUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Enable(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new EnableUserCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/role")]
    [Authorize(Policy = IdentityPermissions.IdentityUserAssignRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AssignRole(Guid id, AssignRoleRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AssignRoleCommand(id, request.RoleId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/role/{roleId:guid}")]
    [Authorize(Policy = IdentityPermissions.IdentityUserAssignRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveRole(Guid id, Guid roleId, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveRoleCommand(id, roleId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/company")]
    [Authorize(Policy = IdentityPermissions.IdentityUserAssignCompany)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AssignCompany(Guid id, AssignCompanyRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AssignCompanyCommand(id, request.CompanyId, request.IsDefault), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/company/{companyId:guid}")]
    [Authorize(Policy = IdentityPermissions.IdentityUserAssignCompany)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveCompany(Guid id, Guid companyId, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveCompanyCommand(id, companyId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = IdentityPermissions.IdentityUserDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteUserCommand(id), cancellationToken);
        return NoContent();
    }
}

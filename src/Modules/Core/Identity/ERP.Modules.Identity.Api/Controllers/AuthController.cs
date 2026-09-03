using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Identity.Api.Contracts;
using ERP.Modules.Identity.Application.Authentication;
using ERP.Modules.Identity.Application.Authentication.Login;
using ERP.Modules.Identity.Application.Authentication.Logout;
using ERP.Modules.Identity.Application.Authentication.LogoutAllSessions;
using ERP.Modules.Identity.Application.Authentication.RefreshToken;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Identity.Api.Controllers;

[Route("api/v1/core/auth")]
public sealed class AuthController(ISender sender) : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<AuthenticationResult>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(request.TenantId, request.UserName, request.Password), cancellationToken);
        return Success(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<AuthenticationResult>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RefreshTokenCommand(request.RefreshToken), cancellationToken);
        return Success(result);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutCommand(request.RefreshToken), cancellationToken);
        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAllSessions(CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutAllSessionsCommand(), cancellationToken);
        return NoContent();
    }
}

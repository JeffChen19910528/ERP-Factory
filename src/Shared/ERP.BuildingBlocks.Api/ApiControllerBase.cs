using ERP.BuildingBlocks.Api.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.BuildingBlocks.Api;

/// <summary>
/// Common controller plumbing shared by every module's Api controllers: the standard attribute set
/// (`[ApiController]`, `[Authorize]`, `[Produces("application/json")]`, all inherited by derived
/// controllers) plus the `ApiResponse&lt;T&gt;` success-envelope wrapping every action otherwise repeats by hand.
/// A controller that needs anonymous access still declares `[AllowAnonymous]` on the individual action,
/// which overrides the inherited class-level `[Authorize]` as usual.
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult Success<T>(T data, string? message = null) => Ok(ApiResponse<T>.Ok(data, message));
}

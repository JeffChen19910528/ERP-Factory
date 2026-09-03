using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;

namespace ERP.Modules.Identity.Application.Authentication.Logout;

/// <summary>
/// Revokes the one <c>UserSession</c> identified by <paramref name="RefreshToken"/> - mirrors
/// <c>RefreshTokenCommand</c>'s own input shape exactly (docs/specifications/usecases/core/TokenRevocation.md
/// Business Rule 1). The calling user's identity comes from the authenticated caller
/// (<c>ICurrentUserContext</c>), never from the token being revoked - the endpoint is itself
/// <c>[Authorize]</c>-gated.
/// </summary>
public sealed record LogoutCommand(string RefreshToken) : ICommand, IAuditableCommand
{
    public string ModuleName => "Identity";
    public string EntityName => "User";
    public string Action => "Logout";
    public string? EntityId => null;
}

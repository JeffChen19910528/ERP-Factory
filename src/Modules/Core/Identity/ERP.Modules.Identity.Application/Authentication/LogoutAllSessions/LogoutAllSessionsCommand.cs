using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;

namespace ERP.Modules.Identity.Application.Authentication.LogoutAllSessions;

/// <summary>
/// Revokes every currently-active session for the authenticated caller (account-compromise response -
/// docs/specifications/usecases/core/TokenRevocation.md Business Rule 1/3). No refresh token needed -
/// targets all sessions, identified purely by the caller's own Id from JWT claims.
/// </summary>
public sealed record LogoutAllSessionsCommand : ICommand, IAuditableCommand
{
    public string ModuleName => "Identity";
    public string EntityName => "User";
    public string Action => "LogoutAllSessions";
    public string? EntityId => null;
}

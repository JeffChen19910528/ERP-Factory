using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;

namespace ERP.Modules.Identity.Application.Authentication.Login;

public sealed record LoginCommand(Guid TenantId, string UserName, string Password)
    : ICommand<AuthenticationResult>, IAuditableCommand
{
    public string ModuleName => "Identity";
    public string EntityName => "User";
    public string Action => "Login";
    public string? EntityId => null;
}

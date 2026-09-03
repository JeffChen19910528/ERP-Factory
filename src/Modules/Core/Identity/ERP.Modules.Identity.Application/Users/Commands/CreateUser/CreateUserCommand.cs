using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;

namespace ERP.Modules.Identity.Application.Users.Commands.CreateUser;

public sealed record CreateUserCommand(
    Guid TenantId,
    string UserName,
    string DisplayName,
    string Email,
    string Password,
    Guid InitialCompanyId,
    Guid InitialRoleId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Identity";
    public string EntityName => "User";
    public string Action => "Create";
    public string? EntityId => null;
}

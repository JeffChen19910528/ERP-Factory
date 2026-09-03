using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;

namespace ERP.Modules.Identity.Application.Users.Commands.ChangePassword;

public sealed record ChangePasswordCommand(Guid UserId, string NewPassword) : ICommand, IAuditableCommand
{
    public string ModuleName => "Identity";
    public string EntityName => "User";
    public string Action => "ChangePassword";
    public string? EntityId => UserId.ToString();
}

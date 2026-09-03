using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Commands.RevokePermission;

public sealed record RevokePermissionCommand(Guid RoleId, string PermissionCode) : ICommand, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "Role";
    public string Action => "RevokePermission";
    public string? EntityId => RoleId.ToString();
}

public sealed class RevokePermissionCommandValidator : AbstractValidator<RevokePermissionCommand>
{
    public RevokePermissionCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.PermissionCode).NotEmpty();
    }
}

public sealed class RevokePermissionCommandHandler(
    IRoleRepository roleRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RevokePermissionCommand>
{
    public async Task Handle(RevokePermissionCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new EntityNotFoundException("Role", request.RoleId);

        role.RevokePermission(request.PermissionCode, currentUser.UserId);
        roleRepository.Update(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Commands.DisableRole;

public sealed record DisableRoleCommand(Guid RoleId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "Role";
    public string Action => "Disable";
    public string? EntityId => RoleId.ToString();
}

public sealed class DisableRoleCommandValidator : AbstractValidator<DisableRoleCommand>
{
    public DisableRoleCommandValidator() => RuleFor(x => x.RoleId).NotEmpty();
}

public sealed class DisableRoleCommandHandler(
    IRoleRepository roleRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DisableRoleCommand>
{
    public async Task Handle(DisableRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new EntityNotFoundException("Role", request.RoleId);

        role.Disable(currentUser.UserId);
        roleRepository.Update(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Commands.EnableRole;

public sealed record EnableRoleCommand(Guid RoleId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "Role";
    public string Action => "Enable";
    public string? EntityId => RoleId.ToString();
}

public sealed class EnableRoleCommandValidator : AbstractValidator<EnableRoleCommand>
{
    public EnableRoleCommandValidator() => RuleFor(x => x.RoleId).NotEmpty();
}

public sealed class EnableRoleCommandHandler(
    IRoleRepository roleRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<EnableRoleCommand>
{
    public async Task Handle(EnableRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new EntityNotFoundException("Role", request.RoleId);

        role.Enable(currentUser.UserId);
        roleRepository.Update(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

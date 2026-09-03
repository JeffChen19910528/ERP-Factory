using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Commands.ArchiveRole;

public sealed record ArchiveRoleCommand(Guid RoleId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "Role";
    public string Action => "Archive";
    public string? EntityId => RoleId.ToString();
}

public sealed class ArchiveRoleCommandValidator : AbstractValidator<ArchiveRoleCommand>
{
    public ArchiveRoleCommandValidator() => RuleFor(x => x.RoleId).NotEmpty();
}

public sealed class ArchiveRoleCommandHandler(
    IRoleRepository roleRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveRoleCommand>
{
    public async Task Handle(ArchiveRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new EntityNotFoundException("Role", request.RoleId);

        role.Archive(currentUser.UserId);
        roleRepository.Update(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

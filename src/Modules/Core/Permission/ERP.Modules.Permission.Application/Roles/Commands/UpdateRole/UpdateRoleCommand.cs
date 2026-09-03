using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Commands.UpdateRole;

public sealed record UpdateRoleCommand(Guid RoleId, string Name, string? Description) : ICommand, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "Role";
    public string Action => "Update";
    public string? EntityId => RoleId.ToString();
}

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateRoleCommandHandler(
    IRoleRepository roleRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateRoleCommand>
{
    public async Task Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new EntityNotFoundException("Role", request.RoleId);

        role.Update(request.Name, request.Description, currentUser.UserId);
        roleRepository.Update(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

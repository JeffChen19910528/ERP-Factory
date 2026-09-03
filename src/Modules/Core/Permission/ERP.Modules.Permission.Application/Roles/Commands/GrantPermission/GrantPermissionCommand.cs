using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Catalog;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Commands.GrantPermission;

public sealed record GrantPermissionCommand(Guid RoleId, string PermissionCode) : ICommand, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "Role";
    public string Action => "GrantPermission";
    public string? EntityId => RoleId.ToString();
}

public sealed class GrantPermissionCommandValidator : AbstractValidator<GrantPermissionCommand>
{
    public GrantPermissionCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.PermissionCode).NotEmpty();
    }
}

/// <summary>Only permissions registered in the catalog may be granted (metadata before hardcoding - PRODUCT.md).</summary>
public sealed class GrantPermissionCommandHandler(
    IRoleRepository roleRepository,
    IPermissionDefinitionRepository permissionDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<GrantPermissionCommand>
{
    public async Task Handle(GrantPermissionCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new EntityNotFoundException("Role", request.RoleId);

        if (!await permissionDefinitionRepository.CodeExistsAsync(request.PermissionCode, cancellationToken))
        {
            throw new DomainException("PERMISSION_NOT_REGISTERED", $"Permission '{request.PermissionCode}' is not registered in the catalog.");
        }

        role.GrantPermission(request.PermissionCode, currentUser.UserId);
        roleRepository.Update(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

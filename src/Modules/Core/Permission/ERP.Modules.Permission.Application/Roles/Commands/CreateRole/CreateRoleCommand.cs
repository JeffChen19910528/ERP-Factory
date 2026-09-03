using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Commands.CreateRole;

public sealed record CreateRoleCommand(string Code, string Name, string? Description) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "Role";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class CreateRoleCommandHandler(
    IRoleRepository roleRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateRoleCommand, Guid>
{
    public async Task<Guid> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        if (await roleRepository.CodeExistsAsync(currentUser.TenantId, request.Code, cancellationToken))
        {
            throw new ERP.SharedKernel.Exceptions.DomainException("ROLE_CODE_TAKEN", $"Role code '{request.Code}' already exists.");
        }

        var role = Role.Create(currentUser.TenantId, request.Code, request.Name, request.Description, isSystemRole: false, currentUser.UserId);

        roleRepository.Add(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return role.Id;
    }
}

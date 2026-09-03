using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Catalog;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Catalog.Commands.DeprecatePermission;

public sealed record DeprecatePermissionCommand(Guid PermissionDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Permission";
    public string EntityName => "PermissionDefinition";
    public string Action => "Deprecate";
    public string? EntityId => PermissionDefinitionId.ToString();
}

public sealed class DeprecatePermissionCommandValidator : AbstractValidator<DeprecatePermissionCommand>
{
    public DeprecatePermissionCommandValidator() => RuleFor(x => x.PermissionDefinitionId).NotEmpty();
}

public sealed class DeprecatePermissionCommandHandler(
    IPermissionDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeprecatePermissionCommand>
{
    public async Task Handle(DeprecatePermissionCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.PermissionDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("PermissionDefinition", request.PermissionDefinitionId);

        definition.Deprecate(currentUser.UserId);
        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

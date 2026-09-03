using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Permission.Domain.Catalog;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Permission.Application.Catalog.Commands.RegisterPermission;

public sealed record RegisterPermissionCommand(string Module, string Resource, string Action, string? Description)
    : ICommand<Guid>, IAuditableCommand
{
    string IAuditableCommand.ModuleName => "Permission";
    string IAuditableCommand.EntityName => "PermissionDefinition";
    string IAuditableCommand.Action => "Register";
    string? IAuditableCommand.EntityId => null;
}

public sealed class RegisterPermissionCommandValidator : AbstractValidator<RegisterPermissionCommand>
{
    public RegisterPermissionCommandValidator()
    {
        RuleFor(x => x.Module).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Resource).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Action).NotEmpty().MaximumLength(50);
    }
}

public sealed class RegisterPermissionCommandHandler(
    IPermissionDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RegisterPermissionCommand, Guid>
{
    public async Task<Guid> Handle(RegisterPermissionCommand request, CancellationToken cancellationToken)
    {
        var code = $"{request.Module}.{request.Resource}.{request.Action}";

        if (await repository.CodeExistsAsync(code, cancellationToken))
        {
            throw new DomainException("PERMISSION_ALREADY_REGISTERED", $"Permission '{code}' is already registered.");
        }

        var definition = PermissionDefinition.Register(
            request.Module, request.Resource, request.Action, request.Description, currentUser.UserId);

        repository.Add(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}

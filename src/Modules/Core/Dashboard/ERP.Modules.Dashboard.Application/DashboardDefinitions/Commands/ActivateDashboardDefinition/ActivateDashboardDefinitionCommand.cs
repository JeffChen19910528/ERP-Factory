using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.ActivateDashboardDefinition;

public sealed record ActivateDashboardDefinitionCommand(Guid DashboardDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardDefinition";
    public string Action => "Activate";
    public string? EntityId => DashboardDefinitionId.ToString();
}

public sealed class ActivateDashboardDefinitionCommandValidator : AbstractValidator<ActivateDashboardDefinitionCommand>
{
    public ActivateDashboardDefinitionCommandValidator() => RuleFor(x => x.DashboardDefinitionId).NotEmpty();
}

public sealed class ActivateDashboardDefinitionCommandHandler(
    IDashboardDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateDashboardDefinitionCommand>
{
    public async Task Handle(ActivateDashboardDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        definition.Activate(currentUser.UserId);
        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

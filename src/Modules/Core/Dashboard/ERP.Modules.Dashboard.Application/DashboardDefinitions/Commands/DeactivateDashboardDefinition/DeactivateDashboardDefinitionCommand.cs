using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.DeactivateDashboardDefinition;

public sealed record DeactivateDashboardDefinitionCommand(Guid DashboardDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardDefinition";
    public string Action => "Deactivate";
    public string? EntityId => DashboardDefinitionId.ToString();
}

public sealed class DeactivateDashboardDefinitionCommandValidator : AbstractValidator<DeactivateDashboardDefinitionCommand>
{
    public DeactivateDashboardDefinitionCommandValidator() => RuleFor(x => x.DashboardDefinitionId).NotEmpty();
}

public sealed class DeactivateDashboardDefinitionCommandHandler(
    IDashboardDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateDashboardDefinitionCommand>
{
    public async Task Handle(DeactivateDashboardDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        definition.Deactivate(currentUser.UserId);
        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

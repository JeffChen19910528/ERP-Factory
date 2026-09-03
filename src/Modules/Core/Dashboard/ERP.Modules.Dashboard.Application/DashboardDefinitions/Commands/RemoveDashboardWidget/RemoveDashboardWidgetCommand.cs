using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.RemoveDashboardWidget;

public sealed record RemoveDashboardWidgetCommand(Guid DashboardDefinitionId, Guid WidgetId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardWidget";
    public string Action => "Remove";
    public string? EntityId => WidgetId.ToString();
}

public sealed class RemoveDashboardWidgetCommandValidator : AbstractValidator<RemoveDashboardWidgetCommand>
{
    public RemoveDashboardWidgetCommandValidator()
    {
        RuleFor(x => x.DashboardDefinitionId).NotEmpty();
        RuleFor(x => x.WidgetId).NotEmpty();
    }
}

public sealed class RemoveDashboardWidgetCommandHandler(
    IDashboardDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RemoveDashboardWidgetCommand>
{
    public async Task Handle(RemoveDashboardWidgetCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        definition.RemoveWidget(request.WidgetId, currentUser.UserId);

        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

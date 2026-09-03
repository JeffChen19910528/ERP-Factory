using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.RepositionDashboardWidget;

public sealed record RepositionDashboardWidgetCommand(
    Guid DashboardDefinitionId, Guid WidgetId, int Row, int Column, int Width, int Height) : ICommand, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardWidget";
    public string Action => "Reposition";
    public string? EntityId => WidgetId.ToString();
}

public sealed class RepositionDashboardWidgetCommandValidator : AbstractValidator<RepositionDashboardWidgetCommand>
{
    public RepositionDashboardWidgetCommandValidator()
    {
        RuleFor(x => x.DashboardDefinitionId).NotEmpty();
        RuleFor(x => x.WidgetId).NotEmpty();
        RuleFor(x => x.Row).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Column).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Width).GreaterThan(0);
        RuleFor(x => x.Height).GreaterThan(0);
    }
}

public sealed class RepositionDashboardWidgetCommandHandler(
    IDashboardDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RepositionDashboardWidgetCommand>
{
    public async Task Handle(RepositionDashboardWidgetCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        definition.RepositionWidget(request.WidgetId, request.Row, request.Column, request.Width, request.Height, currentUser.UserId);

        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

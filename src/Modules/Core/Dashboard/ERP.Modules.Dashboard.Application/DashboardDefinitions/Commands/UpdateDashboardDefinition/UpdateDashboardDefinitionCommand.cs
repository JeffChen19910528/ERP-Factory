using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.UpdateDashboardDefinition;

public sealed record UpdateDashboardDefinitionCommand(
    Guid Id,
    string Name,
    string Category,
    string? Description,
    int? ColumnCount,
    int? RowHeightPx,
    int? GapPx,
    string? RequiredPermission) : ICommand, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardDefinition";
    public string Action => "Update";
    public string? EntityId => Id.ToString();
}

public sealed class UpdateDashboardDefinitionCommandValidator : AbstractValidator<UpdateDashboardDefinitionCommand>
{
    public UpdateDashboardDefinitionCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.RequiredPermission).MaximumLength(150);
        RuleFor(x => x.ColumnCount!.Value).GreaterThan(0).When(x => x.ColumnCount.HasValue);
        RuleFor(x => x.RowHeightPx!.Value).GreaterThan(0).When(x => x.RowHeightPx.HasValue);
        RuleFor(x => x.GapPx!.Value).GreaterThanOrEqualTo(0).When(x => x.GapPx.HasValue);
    }
}

public sealed class UpdateDashboardDefinitionCommandHandler(
    IDashboardDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateDashboardDefinitionCommand>
{
    public async Task Handle(UpdateDashboardDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.Id);

        var layout = new DashboardLayout(request.ColumnCount ?? 12, request.RowHeightPx ?? 96, request.GapPx ?? 8);

        definition.Update(request.Name, request.Category, request.Description, layout, request.RequiredPermission, currentUser.UserId);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

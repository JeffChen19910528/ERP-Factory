using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.CreateDashboardDefinition;

public sealed record CreateDashboardDefinitionCommand(
    string Code,
    string Name,
    string Category,
    string? Description,
    int? ColumnCount,
    int? RowHeightPx,
    int? GapPx,
    string? RequiredPermission) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardDefinition";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateDashboardDefinitionCommandValidator : AbstractValidator<CreateDashboardDefinitionCommand>
{
    public CreateDashboardDefinitionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.RequiredPermission).MaximumLength(150);
        RuleFor(x => x.ColumnCount!.Value).GreaterThan(0).When(x => x.ColumnCount.HasValue);
        RuleFor(x => x.RowHeightPx!.Value).GreaterThan(0).When(x => x.RowHeightPx.HasValue);
        RuleFor(x => x.GapPx!.Value).GreaterThanOrEqualTo(0).When(x => x.GapPx.HasValue);
    }
}

public sealed class CreateDashboardDefinitionCommandHandler(
    IDashboardDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateDashboardDefinitionCommand, Guid>
{
    public async Task<Guid> Handle(CreateDashboardDefinitionCommand request, CancellationToken cancellationToken)
    {
        if (await repository.CodeExistsAsync(currentUser.TenantId, request.Code, cancellationToken))
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_CODE_DUPLICATE", $"A dashboard definition with code '{request.Code}' already exists.");
        }

        var layout = new DashboardLayout(request.ColumnCount ?? 12, request.RowHeightPx ?? 96, request.GapPx ?? 8);

        var definition = DashboardDefinition.Create(
            currentUser.TenantId, request.Code, request.Name, request.Category, request.Description,
            layout, request.RequiredPermission, currentUser.UserId);

        repository.Add(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}

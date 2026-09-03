using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.ArchiveDashboardDefinition;

public sealed record ArchiveDashboardDefinitionCommand(Guid DashboardDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardDefinition";
    public string Action => "Archive";
    public string? EntityId => DashboardDefinitionId.ToString();
}

public sealed class ArchiveDashboardDefinitionCommandValidator : AbstractValidator<ArchiveDashboardDefinitionCommand>
{
    public ArchiveDashboardDefinitionCommandValidator() => RuleFor(x => x.DashboardDefinitionId).NotEmpty();
}

public sealed class ArchiveDashboardDefinitionCommandHandler(
    IDashboardDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveDashboardDefinitionCommand>
{
    public async Task Handle(ArchiveDashboardDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        definition.Archive(currentUser.UserId);
        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

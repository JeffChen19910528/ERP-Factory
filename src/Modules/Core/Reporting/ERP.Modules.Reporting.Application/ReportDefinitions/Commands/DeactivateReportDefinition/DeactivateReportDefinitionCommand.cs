using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Commands.DeactivateReportDefinition;

public sealed record DeactivateReportDefinitionCommand(Guid ReportDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportDefinition";
    public string Action => "Deactivate";
    public string? EntityId => ReportDefinitionId.ToString();
}

public sealed class DeactivateReportDefinitionCommandValidator : AbstractValidator<DeactivateReportDefinitionCommand>
{
    public DeactivateReportDefinitionCommandValidator() => RuleFor(x => x.ReportDefinitionId).NotEmpty();
}

public sealed class DeactivateReportDefinitionCommandHandler(
    IReportDefinitionRepository reportDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateReportDefinitionCommand>
{
    public async Task Handle(DeactivateReportDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await reportDefinitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        definition.Deactivate(currentUser.UserId);
        reportDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

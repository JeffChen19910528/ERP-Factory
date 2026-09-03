using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Commands.ActivateReportDefinition;

public sealed record ActivateReportDefinitionCommand(Guid ReportDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportDefinition";
    public string Action => "Activate";
    public string? EntityId => ReportDefinitionId.ToString();
}

public sealed class ActivateReportDefinitionCommandValidator : AbstractValidator<ActivateReportDefinitionCommand>
{
    public ActivateReportDefinitionCommandValidator() => RuleFor(x => x.ReportDefinitionId).NotEmpty();
}

public sealed class ActivateReportDefinitionCommandHandler(
    IReportDefinitionRepository reportDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateReportDefinitionCommand>
{
    public async Task Handle(ActivateReportDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await reportDefinitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        definition.Activate(currentUser.UserId);
        reportDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

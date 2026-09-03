using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Commands.ArchiveReportDefinition;

public sealed record ArchiveReportDefinitionCommand(Guid ReportDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportDefinition";
    public string Action => "Archive";
    public string? EntityId => ReportDefinitionId.ToString();
}

public sealed class ArchiveReportDefinitionCommandValidator : AbstractValidator<ArchiveReportDefinitionCommand>
{
    public ArchiveReportDefinitionCommandValidator() => RuleFor(x => x.ReportDefinitionId).NotEmpty();
}

public sealed class ArchiveReportDefinitionCommandHandler(
    IReportDefinitionRepository reportDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveReportDefinitionCommand>
{
    public async Task Handle(ArchiveReportDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await reportDefinitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        definition.Archive(currentUser.UserId);
        reportDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

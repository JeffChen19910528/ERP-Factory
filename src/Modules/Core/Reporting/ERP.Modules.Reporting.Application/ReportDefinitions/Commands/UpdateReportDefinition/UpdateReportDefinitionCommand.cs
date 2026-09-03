using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Application.ReportDefinitions.Commands.CreateReportDefinition;
using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;
using ERP.Modules.Reporting.Application.ReportDefinitions.Mapping;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Commands.UpdateReportDefinition;

/// <summary>Draft-only edit: name/description/providerKey/template and the full parameter set (replaced wholesale), re-validated against the (possibly new) provider's schema.</summary>
public sealed record UpdateReportDefinitionCommand(
    Guid ReportDefinitionId,
    string Name,
    string? Description,
    string ProviderKey,
    ReportTemplateDto Template,
    IReadOnlyCollection<ReportParameterInput> Parameters) : ICommand, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportDefinition";
    public string Action => "Update";
    public string? EntityId => ReportDefinitionId.ToString();
}

public sealed class UpdateReportDefinitionCommandValidator : AbstractValidator<UpdateReportDefinitionCommand>
{
    public UpdateReportDefinitionCommandValidator()
    {
        RuleFor(x => x.ReportDefinitionId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ProviderKey).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Template).NotNull();
    }
}

public sealed class UpdateReportDefinitionCommandHandler(
    IReportDefinitionRepository reportDefinitionRepository,
    IReportDataProviderRegistry providerRegistry,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateReportDefinitionCommand>
{
    public async Task Handle(UpdateReportDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await reportDefinitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        var provider = providerRegistry.Find(request.ProviderKey)
            ?? throw new BusinessRuleViolationException("REPORT_DEFINITION_PROVIDER_UNKNOWN", $"No report data provider is registered for key '{request.ProviderKey}'.");

        var schema = await provider.GetSchemaAsync(cancellationToken);
        ReportParameterSchemaValidator.Validate(schema, request.Parameters.Select(p => (p.Name, p.DataType, p.Required, p.DefaultValue)).ToList());

        definition.Update(request.Name, request.Description, request.ProviderKey, request.Template.ToDomain(), currentUser.UserId);
        definition.ReplaceParameters(request.Parameters.Select(p => (p.Name, p.DataType, p.Required, p.DefaultValue)), currentUser.UserId);

        reportDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

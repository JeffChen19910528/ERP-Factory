using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;
using ERP.Modules.Reporting.Application.ReportDefinitions.Mapping;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Commands.CreateReportDefinition;

public sealed record ReportParameterInput(string Name, ReportParameterType DataType, bool Required, string? DefaultValue);

public sealed record CreateReportDefinitionCommand(
    string Code,
    string Name,
    string? Description,
    string ProviderKey,
    ReportTemplateDto Template,
    IReadOnlyCollection<ReportParameterInput> Parameters) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportDefinition";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateReportDefinitionCommandValidator : AbstractValidator<CreateReportDefinitionCommand>
{
    public CreateReportDefinitionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ProviderKey).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Template).NotNull();
        RuleForEach(x => x.Parameters).ChildRules(parameter =>
        {
            parameter.RuleFor(p => p.Name).NotEmpty().MaximumLength(100);
            parameter.RuleFor(p => p.DataType).IsInEnum();
        });
    }
}

/// <summary>
/// Validates the declared Parameters against the provider's published schema before the ReportDefinition
/// is created ("validated against the provider's declared parameter schema at Create/Update time, not
/// blindly trusted"), then enforces "Code unique per tenant" (check-then-create in one unit of work, the
/// same pattern RuleEngine/Warehouse use for their own uniqueness invariants).
/// </summary>
public sealed class CreateReportDefinitionCommandHandler(
    IReportDefinitionRepository reportDefinitionRepository,
    IReportDataProviderRegistry providerRegistry,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateReportDefinitionCommand, Guid>
{
    public async Task<Guid> Handle(CreateReportDefinitionCommand request, CancellationToken cancellationToken)
    {
        var provider = providerRegistry.Find(request.ProviderKey)
            ?? throw new BusinessRuleViolationException("REPORT_DEFINITION_PROVIDER_UNKNOWN", $"No report data provider is registered for key '{request.ProviderKey}'.");

        var schema = await provider.GetSchemaAsync(cancellationToken);
        ReportParameterSchemaValidator.Validate(schema, request.Parameters.Select(p => (p.Name, p.DataType, p.Required, p.DefaultValue)).ToList());

        if (await reportDefinitionRepository.CodeExistsAsync(currentUser.TenantId, request.Code, cancellationToken))
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_CODE_DUPLICATE", $"A report definition with code '{request.Code}' already exists.");
        }

        var definition = ReportDefinition.Create(
            currentUser.TenantId, request.Code, request.Name, request.Description, request.ProviderKey, request.Template.ToDomain(), currentUser.UserId);

        definition.ReplaceParameters(request.Parameters.Select(p => (p.Name, p.DataType, p.Required, p.DefaultValue)), currentUser.UserId);

        reportDefinitionRepository.Add(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}

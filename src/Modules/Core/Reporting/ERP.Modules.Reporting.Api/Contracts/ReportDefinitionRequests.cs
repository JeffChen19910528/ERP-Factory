using ERP.Modules.Reporting.Application.ReportDefinitions.Commands.CreateReportDefinition;
using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;

namespace ERP.Modules.Reporting.Api.Contracts;

public sealed record CreateReportDefinitionRequest(
    string Code,
    string Name,
    string? Description,
    string ProviderKey,
    ReportTemplateDto Template,
    IReadOnlyCollection<ReportParameterInput> Parameters);

public sealed record UpdateReportDefinitionRequest(
    string Name,
    string? Description,
    string ProviderKey,
    ReportTemplateDto Template,
    IReadOnlyCollection<ReportParameterInput> Parameters);

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;

public sealed record ReportParameterDto(Guid Id, string Name, string DataType, bool Required, string? DefaultValue);

public sealed record ReportTemplateColumnDto(string FieldName, string DisplayLabel, int Order, string? Format);

public sealed record ReportTemplateDto(
    IReadOnlyCollection<ReportTemplateColumnDto> Columns,
    IReadOnlyCollection<string> GroupByFields,
    string? SortByField,
    bool SortDescending);

public sealed record ReportDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string ProviderKey,
    ReportTemplateDto Template,
    string Status,
    IReadOnlyCollection<ReportParameterDto> Parameters);

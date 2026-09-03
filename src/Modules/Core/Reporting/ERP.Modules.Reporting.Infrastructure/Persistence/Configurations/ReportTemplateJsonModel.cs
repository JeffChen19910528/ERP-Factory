namespace ERP.Modules.Reporting.Infrastructure.Persistence.Configurations;

/// <summary>
/// Plain serialization shape for ReportTemplate's JSON column (System.Text.Json needs a settable,
/// parameterless-constructible model; the domain ReportTemplate/ReportTemplateColumn types keep private
/// setters by design). Converted to/from the domain type by ReportTemplateValueConverter.
/// </summary>
public sealed class ReportTemplateJsonModel
{
    public List<ReportTemplateColumnJsonModel> Columns { get; set; } = [];

    public List<string> GroupByFields { get; set; } = [];

    public string? SortByField { get; set; }

    public bool SortDescending { get; set; }
}

public sealed class ReportTemplateColumnJsonModel
{
    public string FieldName { get; set; } = null!;

    public string DisplayLabel { get; set; } = null!;

    public int Order { get; set; }

    public string? Format { get; set; }
}

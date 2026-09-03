namespace ERP.Modules.Reporting.Domain.ReportDefinitions;

/// <summary>
/// Value object describing how a report's tabular result is laid out for display/export: which
/// provider columns to show (with a display label, order and optional format string such as "yyyy-MM-dd"
/// or "N2"), optional grouping fields and a sort field/direction. Persisted as a single JSON column
/// (database-standard.md's "JSON allowed only for Configuration/Metadata" exception) - it never contains
/// SQL or an expression, only declarative layout data consumed by IReportExporter implementations.
/// </summary>
public sealed class ReportTemplate
{
    public IReadOnlyList<ReportTemplateColumn> Columns { get; private set; } = [];

    public IReadOnlyList<string> GroupByFields { get; private set; } = [];

    public string? SortByField { get; private set; }

    public bool SortDescending { get; private set; }

    private ReportTemplate()
    {
    }

    public ReportTemplate(
        IReadOnlyList<ReportTemplateColumn> columns,
        IReadOnlyList<string>? groupByFields = null,
        string? sortByField = null,
        bool sortDescending = false)
    {
        Columns = columns;
        GroupByFields = groupByFields ?? [];
        SortByField = sortByField;
        SortDescending = sortDescending;
    }
}

/// <summary>One displayed column in a ReportTemplate: the provider field it maps to, its label, order and optional format string.</summary>
public sealed class ReportTemplateColumn
{
    public string FieldName { get; private set; } = null!;

    public string DisplayLabel { get; private set; } = null!;

    public int Order { get; private set; }

    public string? Format { get; private set; }

    private ReportTemplateColumn()
    {
    }

    public ReportTemplateColumn(string fieldName, string displayLabel, int order, string? format = null)
    {
        FieldName = fieldName;
        DisplayLabel = displayLabel;
        Order = order;
        Format = format;
    }
}

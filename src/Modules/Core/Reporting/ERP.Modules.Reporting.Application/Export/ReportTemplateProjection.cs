using System.Globalization;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;

namespace ERP.Modules.Reporting.Application.Export;

/// <summary>
/// Shared, format-agnostic projection logic every IReportExporter uses: pick/order/label/format the
/// provider's raw ReportDataResult rows according to a ReportTemplate (selected columns, sort, grouping),
/// so no exporter re-implements this. Grouping is expressed as a leading "group value" column-set repeated
/// per row (the simplest representation every export format can render without per-format special-casing).
/// </summary>
public static class ReportTemplateProjection
{
    public sealed record ProjectedRow(IReadOnlyList<string> CellValues);

    public static (IReadOnlyList<string> Headers, IReadOnlyList<ProjectedRow> Rows) Project(ReportDataResult data, ReportTemplate template)
    {
        var orderedColumns = template.Columns.OrderBy(c => c.Order).ToList();
        var headers = orderedColumns.Select(c => c.DisplayLabel).ToList();

        IEnumerable<IReadOnlyDictionary<string, object?>> rows = data.Rows;

        if (!string.IsNullOrWhiteSpace(template.SortByField))
        {
            rows = template.SortDescending
                ? rows.OrderByDescending(r => FormatCell(r.GetValueOrDefault(template.SortByField), null), StringComparer.OrdinalIgnoreCase)
                : rows.OrderBy(r => FormatCell(r.GetValueOrDefault(template.SortByField), null), StringComparer.OrdinalIgnoreCase);
        }

        if (template.GroupByFields.Count > 0)
        {
            foreach (var field in template.GroupByFields.Reverse())
            {
                rows = rows.OrderBy(r => FormatCell(r.GetValueOrDefault(field), null), StringComparer.OrdinalIgnoreCase);
            }
        }

        var projected = rows
            .Select(row => new ProjectedRow(orderedColumns.Select(c => FormatCell(row.GetValueOrDefault(c.FieldName), c.Format)).ToList()))
            .ToList();

        return (headers, projected);
    }

    private static string FormatCell(object? value, string? format)
    {
        if (value is null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(format))
        {
            return value switch
            {
                IFormattable formattable => formattable.ToString(format, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            };
        }

        return value switch
        {
            DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
    }
}

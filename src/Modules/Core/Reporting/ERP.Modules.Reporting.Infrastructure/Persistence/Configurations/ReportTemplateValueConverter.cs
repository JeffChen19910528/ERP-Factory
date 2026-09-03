using System.Text.Json;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps ReportTemplate to/from a single JSON column (database-standard.md's "JSON allowed only for
/// Configuration/Metadata" exception - a ReportTemplate is pure display/layout metadata, never SQL or an
/// expression).
/// </summary>
public sealed class ReportTemplateValueConverter() : ValueConverter<ReportTemplate, string>(
    template => Serialize(template),
    json => Deserialize(json))
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

    private static string Serialize(ReportTemplate template)
    {
        var model = new ReportTemplateJsonModel
        {
            Columns = template.Columns
                .Select(c => new ReportTemplateColumnJsonModel { FieldName = c.FieldName, DisplayLabel = c.DisplayLabel, Order = c.Order, Format = c.Format })
                .ToList(),
            GroupByFields = template.GroupByFields.ToList(),
            SortByField = template.SortByField,
            SortDescending = template.SortDescending
        };

        return JsonSerializer.Serialize(model, SerializerOptions);
    }

    private static ReportTemplate Deserialize(string json)
    {
        var model = JsonSerializer.Deserialize<ReportTemplateJsonModel>(json, SerializerOptions) ?? new ReportTemplateJsonModel();

        return new ReportTemplate(
            model.Columns.Select(c => new ReportTemplateColumn(c.FieldName, c.DisplayLabel, c.Order, c.Format)).ToList(),
            model.GroupByFields,
            model.SortByField,
            model.SortDescending);
    }
}

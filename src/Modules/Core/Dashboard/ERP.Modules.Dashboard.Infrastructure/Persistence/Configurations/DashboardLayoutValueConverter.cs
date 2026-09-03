using System.Text.Json;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ERP.Modules.Dashboard.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps DashboardLayout to/from a single JSON column (database-standard.md's "JSON allowed only for
/// Configuration/Metadata" exception - a DashboardLayout is pure dashboard-wide grid configuration, never
/// SQL or an expression, and never duplicates per-widget position - see DashboardLayout's own XML doc).
/// </summary>
public sealed class DashboardLayoutValueConverter() : ValueConverter<DashboardLayout, string>(
    layout => Serialize(layout),
    json => Deserialize(json))
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

    private static string Serialize(DashboardLayout layout) =>
        JsonSerializer.Serialize(new DashboardLayoutJsonModel
        {
            ColumnCount = layout.ColumnCount,
            RowHeightPx = layout.RowHeightPx,
            GapPx = layout.GapPx
        }, SerializerOptions);

    private static DashboardLayout Deserialize(string json)
    {
        var model = JsonSerializer.Deserialize<DashboardLayoutJsonModel>(json, SerializerOptions) ?? new DashboardLayoutJsonModel();
        return new DashboardLayout(model.ColumnCount, model.RowHeightPx, model.GapPx);
    }
}

/// <summary>Plain serialization shape for DashboardLayout's JSON column (System.Text.Json needs a settable, parameterless-constructible model).</summary>
public sealed class DashboardLayoutJsonModel
{
    public int ColumnCount { get; set; }

    public int RowHeightPx { get; set; }

    public int GapPx { get; set; }
}

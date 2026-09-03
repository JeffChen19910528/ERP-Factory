namespace ERP.Modules.ImportExport.Application.Providers;

/// <summary>One parsed data row, 1-based RowNumber matching the row's position in the source file (header row is not counted), Values keyed by column header.</summary>
public sealed record ImportRowData(int RowNumber, IReadOnlyDictionary<string, string?> Values)
{
    public string? Get(string columnName) => Values.TryGetValue(columnName, out var value) ? value : null;
}

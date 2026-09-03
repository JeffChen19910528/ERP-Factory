namespace ERP.Modules.Reporting.Application.Providers;

/// <summary>
/// Generic tabular result every IReportDataProvider returns, regardless of the underlying module/data
/// source. Columns declares the ordered set of field names actually present in Rows; each row is a
/// column-name -> typed cell value map. This is the single shape every IReportExporter consumes, so no
/// per-format or per-provider business logic ever leaks into the export pipeline.
/// </summary>
public sealed record ReportDataResult(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows);

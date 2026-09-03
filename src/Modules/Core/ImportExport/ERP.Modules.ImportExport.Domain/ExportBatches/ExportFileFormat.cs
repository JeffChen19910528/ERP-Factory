namespace ERP.Modules.ImportExport.Domain.ExportBatches;

/// <summary>
/// Only Csv/Excel - PDF export is deliberately not offered here even though Reporting Engine has a PDF
/// exporter available: a bulk tabular data dump (arbitrary row counts, no page-oriented layout) does not
/// benefit from a paginated document format the way a formatted business report does. See module README.
/// </summary>
public enum ExportFileFormat
{
    Csv = 1,
    Excel = 2
}

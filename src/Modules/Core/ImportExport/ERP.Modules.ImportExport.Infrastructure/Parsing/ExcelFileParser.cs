using ClosedXML.Excel;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Domain.ImportBatches;

namespace ERP.Modules.ImportExport.Infrastructure.Parsing;

/// <summary>ClosedXML (MIT licensed) - same choice and licensing reasoning as Reporting Engine's ExcelReportExporter. Reads the first worksheet only; the first row is the header row.</summary>
public sealed class ExcelFileParser : IFileParser
{
    public ImportFileFormat Format => ImportFileFormat.Excel;

    public Task<ParsedImportFile> ParseAsync(Stream content, CancellationToken cancellationToken = default)
    {
        IXLWorksheet worksheet;
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(content);
            worksheet = workbook.Worksheets.First();
        }
        catch (Exception ex) when (ex is not FileParseException)
        {
            throw new FileParseException($"The Excel file could not be read: {ex.Message}");
        }

        using (workbook)
        {
            var usedRange = worksheet.RangeUsed();
            if (usedRange is null)
            {
                throw new FileParseException("The Excel file's first worksheet is empty.");
            }

            var firstRow = usedRange.FirstRow();
            var headers = firstRow.Cells().Select(c => c.GetString().Trim()).ToList();
            if (headers.Count == 0 || headers.All(string.IsNullOrWhiteSpace))
            {
                throw new FileParseException("The Excel file has no header row.");
            }

            var rows = new List<Application.Providers.ImportRowData>();
            foreach (var dataRow in usedRange.RowsUsed().Skip(1))
            {
                var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
                for (var column = 0; column < headers.Count; column++)
                {
                    var cell = dataRow.Cell(column + 1);
                    values[headers[column]] = cell.IsEmpty() ? null : cell.GetString();
                }

                rows.Add(new Application.Providers.ImportRowData(rows.Count + 1, values));
            }

            return Task.FromResult(new ParsedImportFile(headers, rows));
        }
    }
}

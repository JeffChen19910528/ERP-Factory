using System.Text;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Domain.ImportBatches;

namespace ERP.Modules.ImportExport.Infrastructure.Parsing;

/// <summary>Plain RFC 4180 CSV reader (quoted fields, doubled-quote escaping, embedded commas/newlines) - no library needed, matching Reporting Engine's CsvReportExporter's own reasoning for not pulling in a dependency for CSV.</summary>
public sealed class CsvFileParser : IFileParser
{
    public ImportFileFormat Format => ImportFileFormat.Csv;

    public async Task<ParsedImportFile> ParseAsync(Stream content, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);

        var records = ParseRecords(text);
        if (records.Count == 0)
        {
            throw new FileParseException("The CSV file is empty.");
        }

        var headers = records[0];
        if (headers.Count == 0 || headers.All(string.IsNullOrWhiteSpace))
        {
            throw new FileParseException("The CSV file has no header row.");
        }

        var rows = new List<ImportRowData>();
        for (var i = 1; i < records.Count; i++)
        {
            var record = records[i];
            if (record.Count == 1 && string.IsNullOrWhiteSpace(record[0]))
            {
                continue; // trailing blank line
            }

            var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            for (var column = 0; column < headers.Count; column++)
            {
                values[headers[column]] = column < record.Count ? record[column] : null;
            }

            rows.Add(new ImportRowData(rows.Count + 1, values));
        }

        return new ParsedImportFile(headers, rows);
    }

    private static List<List<string>> ParseRecords(string text)
    {
        var records = new List<List<string>>();
        var currentRecord = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var index = 0;

        while (index < text.Length)
        {
            var c = text[index];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        field.Append('"');
                        index += 2;
                        continue;
                    }

                    inQuotes = false;
                    index++;
                    continue;
                }

                field.Append(c);
                index++;
                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    index++;
                    break;
                case ',':
                    currentRecord.Add(field.ToString());
                    field.Clear();
                    index++;
                    break;
                case '\r':
                    index++;
                    break;
                case '\n':
                    currentRecord.Add(field.ToString());
                    field.Clear();
                    records.Add(currentRecord);
                    currentRecord = [];
                    index++;
                    break;
                default:
                    field.Append(c);
                    index++;
                    break;
            }
        }

        if (field.Length > 0 || currentRecord.Count > 0)
        {
            currentRecord.Add(field.ToString());
            records.Add(currentRecord);
        }

        return records;
    }
}

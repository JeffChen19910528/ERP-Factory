using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Domain.ImportBatches;

namespace ERP.Modules.ImportExport.Application.Parsing;

/// <summary>The header row plus every data row parsed as flat string values - no type coercion happens here, that is ValidateAsync's job against the target provider's declared column types.</summary>
public sealed record ParsedImportFile(IReadOnlyList<string> Headers, IReadOnlyList<ImportRowData> Rows);

/// <summary>Thrown for a genuinely malformed file (unreadable, no header row, etc.) - distinct from a valid-but-wrong-schema file, which ValidateImportCommand rejects by comparing Headers against the provider's declared Columns.</summary>
public sealed class FileParseException(string message) : Exception(message);

/// <summary>One implementation per ImportFileFormat (Csv/Excel). Every implementation returns the same ParsedImportFile shape - no per-format business logic leaks into the validation/commit pipeline.</summary>
public interface IFileParser
{
    ImportFileFormat Format { get; }

    Task<ParsedImportFile> ParseAsync(Stream content, CancellationToken cancellationToken = default);
}

public interface IFileParserRegistry
{
    IFileParser Get(ImportFileFormat format);
}

public sealed class FileParserRegistry(IEnumerable<IFileParser> parsers) : IFileParserRegistry
{
    public IFileParser Get(ImportFileFormat format) =>
        parsers.FirstOrDefault(p => p.Format == format)
        ?? throw new InvalidOperationException($"No IFileParser is registered for format '{format}'.");
}

using ERP.Modules.ImportExport.Application.Storage;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.SharedKernel.Exceptions;
using Microsoft.Extensions.Options;

namespace ERP.Modules.ImportExport.Infrastructure.Storage;

/// <summary>
/// Local/shared-filesystem implementation, mirroring Reporting Engine's FileSystemReportResultStorage
/// exactly for artifacts (validation/error reports, export results), plus security-standard.md's File
/// Upload Security controls specifically for the untrusted upload path:
/// - Allowed Types by declared Format's own extension (never the client-supplied Content-Type header).
/// - File Size Limit - configurable via ImportExportStorageOptions.MaxUploadSizeBytes.
/// - Renamed - stored under a generated (batch id) file name, never the original client filename.
/// - Stored Outside Web Root - RootPath defaults under App_Data, never a wwwroot/static-file directory.
/// </summary>
public sealed class LocalImportExportFileStorage(IOptions<ImportExportStorageOptions> options) : IImportExportFileStorage
{
    private static readonly IReadOnlyDictionary<ImportFileFormat, string> AllowedExtensionsByFormat = new Dictionary<ImportFileFormat, string>
    {
        [ImportFileFormat.Csv] = ".csv",
        [ImportFileFormat.Excel] = ".xlsx"
    };

    private readonly ImportExportStorageOptions _options = options.Value;

    public async Task<string> SaveUploadAsync(Guid tenantId, Guid importBatchId, string originalFileName, ImportFileFormat format, byte[] content, CancellationToken cancellationToken = default)
    {
        if (content.LongLength > _options.MaxUploadSizeBytes)
        {
            throw new UploadRejectedException($"The uploaded file exceeds the maximum allowed size of {_options.MaxUploadSizeBytes} bytes.");
        }

        var extension = Path.GetExtension(originalFileName);
        var expectedExtension = AllowedExtensionsByFormat[format];
        if (!string.Equals(extension, expectedExtension, StringComparison.OrdinalIgnoreCase))
        {
            throw new UploadRejectedException($"'{extension}' is not an allowed file extension for format '{format}' (expected '{expectedExtension}').");
        }

        var directory = Path.Combine(_options.RootPath, tenantId.ToString("N"), importBatchId.ToString("N"));
        Directory.CreateDirectory(directory);

        // Renamed - never trust or reuse the client-supplied file name on disk.
        var storedFileName = $"upload{expectedExtension}";
        await File.WriteAllBytesAsync(Path.Combine(directory, storedFileName), content, cancellationToken);

        var metadata = new StoredFileMetadata(storedFileName, ContentTypeFor(format));
        await File.WriteAllTextAsync(Path.Combine(directory, "upload.metadata.json"), System.Text.Json.JsonSerializer.Serialize(metadata), cancellationToken);

        return Path.Combine(tenantId.ToString("N"), importBatchId.ToString("N"), storedFileName);
    }

    public async Task<string> SaveArtifactAsync(Guid tenantId, Guid batchId, string fileName, byte[] content, string contentType, CancellationToken cancellationToken = default)
    {
        fileName = Path.GetFileName(fileName); // strip any directory segments (path traversal)
        var directory = Path.Combine(_options.RootPath, tenantId.ToString("N"), batchId.ToString("N"));
        Directory.CreateDirectory(directory);

        await File.WriteAllBytesAsync(Path.Combine(directory, fileName), content, cancellationToken);

        var metadataPath = Path.Combine(directory, $"{fileName}.metadata.json");
        await File.WriteAllTextAsync(metadataPath, System.Text.Json.JsonSerializer.Serialize(new StoredFileMetadata(fileName, contentType)), cancellationToken);

        return Path.Combine(tenantId.ToString("N"), batchId.ToString("N"), fileName);
    }

    public async Task<StoredFile> ReadAsync(string reference, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveWithinRoot(_options.RootPath, reference);
        var directory = Path.GetDirectoryName(fullPath)!;
        var fileName = Path.GetFileName(fullPath);
        var metadataPath = Path.Combine(directory, $"{fileName}.metadata.json");

        // The upload path stores its sidecar as "upload.metadata.json" regardless of the stored file name.
        if (!File.Exists(metadataPath))
        {
            metadataPath = Path.Combine(directory, "upload.metadata.json");
        }

        if (!File.Exists(metadataPath) || !File.Exists(fullPath))
        {
            throw new EntityNotFoundException("StoredFile", reference);
        }

        var metadata = System.Text.Json.JsonSerializer.Deserialize<StoredFileMetadata>(await File.ReadAllTextAsync(metadataPath, cancellationToken))
            ?? throw new EntityNotFoundException("StoredFile", reference);

        var content = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        return new StoredFile(content, metadata.ContentType, metadata.FileName);
    }

    private static string ContentTypeFor(ImportFileFormat format) => format switch
    {
        ImportFileFormat.Csv => "text/csv",
        ImportFileFormat.Excel => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => "application/octet-stream"
    };

    /// <summary>Resolves <paramref name="reference"/> under <paramref name="rootPath"/> and rejects anything that escapes it
    /// (e.g. "..\..\x" or an absolute path) - defence in depth against path traversal even though references normally come from the database.</summary>
    private static string ResolveWithinRoot(string rootPath, string reference)
    {
        var root = Path.GetFullPath(rootPath);
        var full = Path.GetFullPath(Path.Combine(root, reference));
        var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        if (!full.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new EntityNotFoundException("StoredFile", reference);
        }

        return full;
    }

    private sealed record StoredFileMetadata(string FileName, string ContentType);
}

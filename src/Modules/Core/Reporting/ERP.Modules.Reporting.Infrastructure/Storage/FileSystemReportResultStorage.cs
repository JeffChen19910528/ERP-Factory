using System.Text.Json;
using ERP.Modules.Reporting.Application.Export;
using ERP.SharedKernel.Exceptions;
using Microsoft.Extensions.Options;

namespace ERP.Modules.Reporting.Infrastructure.Storage;

/// <summary>
/// Local/shared-filesystem implementation of IReportResultStorage: writes the exported bytes plus a small
/// JSON sidecar (content type + original file name) under RootPath/{tenantId}/{executionId}/, and returns
/// the sidecar's relative path as the opaque "reference" ReportExecution.ResultFileReference stores. On a
/// multi-instance deployment RootPath must be a shared volume (documented as a known gap in README.md -
/// object storage such as Azure Blob/S3 is the production follow-up).
/// </summary>
public sealed class FileSystemReportResultStorage(IOptions<ReportingStorageOptions> options) : IReportResultStorage
{
    private readonly string _rootPath = options.Value.RootPath;

    public async Task<string> SaveAsync(Guid tenantId, Guid executionId, string fileName, byte[] content, string contentType, CancellationToken cancellationToken = default)
    {
        var directory = Path.Combine(_rootPath, tenantId.ToString("N"), executionId.ToString("N"));
        Directory.CreateDirectory(directory);

        var contentPath = Path.Combine(directory, fileName);
        await File.WriteAllBytesAsync(contentPath, content, cancellationToken);

        var metadataPath = Path.Combine(directory, "metadata.json");
        var metadata = new StoredFileMetadata(fileName, contentType);
        await File.WriteAllTextAsync(metadataPath, JsonSerializer.Serialize(metadata), cancellationToken);

        return Path.Combine(tenantId.ToString("N"), executionId.ToString("N"));
    }

    public async Task<ReportResultFile> ReadAsync(string reference, CancellationToken cancellationToken = default)
    {
        var directory = Path.Combine(_rootPath, reference);
        var metadataPath = Path.Combine(directory, "metadata.json");

        if (!File.Exists(metadataPath))
        {
            throw new EntityNotFoundException("ReportResultFile", reference);
        }

        var metadata = JsonSerializer.Deserialize<StoredFileMetadata>(await File.ReadAllTextAsync(metadataPath, cancellationToken))
            ?? throw new EntityNotFoundException("ReportResultFile", reference);

        var content = await File.ReadAllBytesAsync(Path.Combine(directory, metadata.FileName), cancellationToken);

        return new ReportResultFile(content, metadata.ContentType, metadata.FileName);
    }

    private sealed record StoredFileMetadata(string FileName, string ContentType);
}

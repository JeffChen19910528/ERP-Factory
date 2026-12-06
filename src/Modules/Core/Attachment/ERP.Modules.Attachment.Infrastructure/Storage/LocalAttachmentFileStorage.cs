using ERP.Modules.Attachment.Application.Storage;
using ERP.SharedKernel.Exceptions;
using Microsoft.Extensions.Options;

namespace ERP.Modules.Attachment.Infrastructure.Storage;

/// <summary>
/// Local/shared-filesystem implementation enforcing security-standard.md's File Upload Security controls:
/// - Allowed Types by extension allow-list (never the client-supplied Content-Type header alone).
/// - File Size Limit - configurable via AttachmentStorageOptions.MaxUploadSizeBytes.
/// - Renamed - stored under a generated file name, never the original client filename.
/// - Stored Outside Web Root - RootPath defaults under App_Data, never a wwwroot/static-file directory.
/// - Versioned - keyed by tenant/company/attachment/version, so a new version never overwrites a prior one.
/// </summary>
public sealed class LocalAttachmentFileStorage(IOptions<AttachmentStorageOptions> options) : IAttachmentFileStorage
{
    private readonly AttachmentStorageOptions _options = options.Value;

    public async Task<string> SaveAsync(Guid tenantId, Guid companyId, Guid attachmentId, int versionNumber, string fileName, string contentType, byte[] content, CancellationToken cancellationToken = default)
    {
        if (content.LongLength > _options.MaxUploadSizeBytes)
        {
            throw new AttachmentUploadRejectedException($"The uploaded file exceeds the maximum allowed size of {_options.MaxUploadSizeBytes} bytes.");
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(extension) || !_options.AllowedExtensions.Contains(extension.ToLowerInvariant()))
        {
            throw new AttachmentUploadRejectedException($"'{extension}' is not an allowed file extension.");
        }

        var directory = Path.Combine(_options.RootPath, tenantId.ToString("N"), companyId.ToString("N"), attachmentId.ToString("N"), versionNumber.ToString());
        Directory.CreateDirectory(directory);

        // Renamed - never trust or reuse the client-supplied file name on disk.
        var storedFileName = $"content{extension}";
        await File.WriteAllBytesAsync(Path.Combine(directory, storedFileName), content, cancellationToken);

        var metadata = new StoredFileMetadata(fileName, contentType);
        await File.WriteAllTextAsync(Path.Combine(directory, "content.metadata.json"), System.Text.Json.JsonSerializer.Serialize(metadata), cancellationToken);

        return Path.Combine(tenantId.ToString("N"), companyId.ToString("N"), attachmentId.ToString("N"), versionNumber.ToString(), storedFileName);
    }

    public async Task<StoredFile> ReadAsync(string reference, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveWithinRoot(_options.RootPath, reference);
        var directory = Path.GetDirectoryName(fullPath)!;
        var metadataPath = Path.Combine(directory, "content.metadata.json");

        if (!File.Exists(metadataPath) || !File.Exists(fullPath))
        {
            throw new EntityNotFoundException("StoredFile", reference);
        }

        var metadata = System.Text.Json.JsonSerializer.Deserialize<StoredFileMetadata>(await File.ReadAllTextAsync(metadataPath, cancellationToken))
            ?? throw new EntityNotFoundException("StoredFile", reference);

        var content = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        return new StoredFile(content, metadata.ContentType, metadata.FileName);
    }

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

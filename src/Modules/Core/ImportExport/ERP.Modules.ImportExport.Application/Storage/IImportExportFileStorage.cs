using ERP.Modules.ImportExport.Domain.ImportBatches;

namespace ERP.Modules.ImportExport.Application.Storage;

public sealed record StoredFile(byte[] Content, string ContentType, string FileName);

/// <summary>
/// Persists both the untrusted uploaded source file and every generated artifact (validation report,
/// error report, export result) outside the web root, mirroring Reporting Engine's IReportResultStorage.
/// Infrastructure's concrete implementation additionally enforces security-standard.md's File Upload
/// Security requirements for the upload path specifically (allowed-type check by declared format +
/// filename extension, configurable size limit, renamed-to-a-generated-name storage) - see this
/// interface's Infrastructure implementation and the module README for exactly what is/aren't covered
/// (no real virus-scan engine is wired in this pass - see IFileVirusScanner).
/// </summary>
public interface IImportExportFileStorage
{
    Task<string> SaveUploadAsync(Guid tenantId, Guid importBatchId, string originalFileName, ImportFileFormat format, byte[] content, CancellationToken cancellationToken = default);

    Task<string> SaveArtifactAsync(Guid tenantId, Guid batchId, string fileName, byte[] content, string contentType, CancellationToken cancellationToken = default);

    Task<StoredFile> ReadAsync(string reference, CancellationToken cancellationToken = default);
}

/// <summary>Rejected by SaveUploadAsync before any bytes are written to disk - wrong extension for the declared format, or over the configured size limit.</summary>
public sealed class UploadRejectedException(string message) : Exception(message);

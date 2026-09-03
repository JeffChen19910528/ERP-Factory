namespace ERP.Modules.Attachment.Application.Storage;

public sealed record StoredFile(byte[] Content, string ContentType, string FileName);

/// <summary>
/// Persists attachment content outside the web root, keyed by tenant/company/attachment/version so every
/// version is independently addressable and never overwritten (Version requirement,
/// docs/architecture.md's File Storage section). Concrete Infrastructure implementation additionally
/// enforces security-standard.md's File Upload Security requirements (size limit, renamed-to-generated-
/// name storage, no trust in client-supplied file names) - see that implementation and the module README
/// for exactly what is/isn't covered (no real object storage, no real virus-scan engine wired in this pass).
/// </summary>
public interface IAttachmentFileStorage
{
    Task<string> SaveAsync(Guid tenantId, Guid companyId, Guid attachmentId, int versionNumber, string fileName, string contentType, byte[] content, CancellationToken cancellationToken = default);

    Task<StoredFile> ReadAsync(string reference, CancellationToken cancellationToken = default);
}

/// <summary>Rejected by SaveAsync before any bytes are written to disk - over the configured size limit, or a disallowed extension.</summary>
public sealed class AttachmentUploadRejectedException(string message) : Exception(message);

using ERP.SharedKernel.Domain;

namespace ERP.Modules.Attachment.Domain.Attachments;

/// <summary>
/// Owned child entity - one immutable record per uploaded version of an Attachment. Never mutated after
/// creation; a new upload always creates a new AttachmentVersion rather than overwriting one, satisfying
/// the platform's "Version" requirement for file storage (docs/architecture.md's File Storage section).
/// </summary>
public sealed class AttachmentVersion : Entity<Guid>
{
    public Guid AttachmentId { get; private set; }

    public int VersionNumber { get; private set; }

    /// <summary>Opaque key into IAttachmentFileStorage - never a client-supplied path.</summary>
    public string StorageReference { get; private set; } = null!;

    public string FileName { get; private set; } = null!;

    public string ContentType { get; private set; } = null!;

    public long SizeBytes { get; private set; }

    /// <summary>SHA-256 hex digest of the stored content, recomputed on every read to detect corruption (Hash Verification).</summary>
    public string ContentHash { get; private set; } = null!;

    public Guid UploadedBy { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }

    private AttachmentVersion()
    {
    }

    internal AttachmentVersion(
        Guid attachmentId,
        int versionNumber,
        string storageReference,
        string fileName,
        string contentType,
        long sizeBytes,
        string contentHash,
        Guid uploadedBy,
        DateTimeOffset uploadedAt)
        : base(Guid.NewGuid())
    {
        AttachmentId = attachmentId;
        VersionNumber = versionNumber;
        StorageReference = storageReference;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        ContentHash = contentHash;
        UploadedBy = uploadedBy;
        UploadedAt = uploadedAt;
    }
}

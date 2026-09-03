using System.Security.Cryptography;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Attachment.Application.Storage;
using ERP.Modules.Attachment.Domain.Attachments;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Attachment.Application.Attachments.Queries.DownloadAttachment;

/// <summary>VersionNumber null downloads the current version.</summary>
public sealed record DownloadAttachmentQuery(Guid AttachmentId, int? VersionNumber) : IQuery<StoredFile>;

/// <summary>Raised when the stored content's recomputed SHA-256 hash no longer matches the hash recorded at upload time - Hash Verification (docs/architecture.md's File Storage section).</summary>
public sealed class AttachmentIntegrityException(string message) : Exception(message);

public sealed class DownloadAttachmentQueryHandler(
    IAttachmentRepository attachmentRepository,
    IAttachmentFileStorage fileStorage) : IRequestHandler<DownloadAttachmentQuery, StoredFile>
{
    public async Task<StoredFile> Handle(DownloadAttachmentQuery request, CancellationToken cancellationToken)
    {
        var attachment = await attachmentRepository.GetByIdAsync(request.AttachmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Attachment", request.AttachmentId);

        var version = attachment.GetVersion(request.VersionNumber);
        var storedFile = await fileStorage.ReadAsync(version.StorageReference, cancellationToken);

        var actualHash = Convert.ToHexStringLower(SHA256.HashData(storedFile.Content));
        if (!string.Equals(actualHash, version.ContentHash, StringComparison.OrdinalIgnoreCase))
        {
            throw new AttachmentIntegrityException(
                $"Attachment '{attachment.Id}' version {version.VersionNumber} failed hash verification - stored content does not match the hash recorded at upload time.");
        }

        return storedFile;
    }
}

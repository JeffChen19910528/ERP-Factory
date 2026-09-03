using ERP.Modules.Attachment.Application.Attachments.Dtos;
using ERP.Modules.Attachment.Domain.Attachments;

namespace ERP.Modules.Attachment.Application.Attachments.Mapping;

public static class AttachmentMapping
{
    public static AttachmentVersionDto ToDto(this AttachmentVersion version) => new(
        version.VersionNumber,
        version.FileName,
        version.ContentType,
        version.SizeBytes,
        version.ContentHash,
        version.UploadedBy,
        version.UploadedAt);

    public static AttachmentDto ToDto(this AttachmentFile attachment)
    {
        var current = attachment.CurrentVersion;
        return new AttachmentDto(
            attachment.Id,
            attachment.EntityType,
            attachment.EntityId,
            attachment.FileName,
            attachment.Description,
            attachment.CurrentVersionNumber,
            current.SizeBytes,
            current.ContentType,
            attachment.CreatedBy,
            attachment.CreatedAt,
            attachment.Versions.OrderBy(v => v.VersionNumber).Select(v => v.ToDto()).ToList());
    }
}

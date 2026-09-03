namespace ERP.Modules.Attachment.Application.Attachments.Dtos;

public sealed record AttachmentVersionDto(
    int VersionNumber,
    string FileName,
    string ContentType,
    long SizeBytes,
    string ContentHash,
    Guid UploadedBy,
    DateTimeOffset UploadedAt);

public sealed record AttachmentDto(
    Guid Id,
    string EntityType,
    Guid EntityId,
    string FileName,
    string? Description,
    int CurrentVersionNumber,
    long SizeBytes,
    string ContentType,
    Guid CreatedBy,
    DateTimeOffset CreatedAt,
    IReadOnlyList<AttachmentVersionDto> Versions);

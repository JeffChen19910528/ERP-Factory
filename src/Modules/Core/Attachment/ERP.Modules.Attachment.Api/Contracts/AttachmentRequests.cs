using Microsoft.AspNetCore.Http;

namespace ERP.Modules.Attachment.Api.Contracts;

/// <summary>Bound from multipart/form-data - the uploaded file is never trusted (security-standard.md); UploadAttachmentCommand re-validates extension/size regardless of what the client claims.</summary>
public sealed class UploadAttachmentRequest
{
    public string EntityType { get; set; } = null!;

    public Guid EntityId { get; set; }

    public string? Description { get; set; }

    public IFormFile File { get; set; } = null!;
}

public sealed class UploadAttachmentVersionRequest
{
    public IFormFile File { get; set; } = null!;
}

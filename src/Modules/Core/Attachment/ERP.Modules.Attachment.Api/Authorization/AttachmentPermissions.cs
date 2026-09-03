namespace ERP.Modules.Attachment.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Attachment Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class AttachmentPermissions
{
    public const string AttachmentFileDelete = "Attachment.File.Delete";
    public const string AttachmentFileDownload = "Attachment.File.Download";
    public const string AttachmentFileRead = "Attachment.File.Read";
    public const string AttachmentFileUpload = "Attachment.File.Upload";
}

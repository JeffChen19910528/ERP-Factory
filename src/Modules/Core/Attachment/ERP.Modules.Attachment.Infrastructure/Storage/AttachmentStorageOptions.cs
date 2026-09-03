namespace ERP.Modules.Attachment.Infrastructure.Storage;

/// <summary>
/// Bound from configuration section "Attachment:Storage". RootPath defaults to a local folder under the
/// content root, outside any web-servable static-file directory (security-standard.md's "Store Outside
/// Web Root" requirement) - same documented multi-instance-deployment gap as ImportExport/Reporting's own
/// local storage (a shared volume, or real object storage, is required for more than one Host instance;
/// not solved in this pass - see docs/architecture.md's File Storage section for the aspirational target).
/// </summary>
public sealed class AttachmentStorageOptions
{
    public const string SectionName = "Attachment:Storage";

    public string RootPath { get; set; } = "App_Data/attachment-files";

    /// <summary>security-standard.md's "File Size Limit - Configurable" requirement.</summary>
    public long MaxUploadSizeBytes { get; set; } = 50 * 1024 * 1024;

    /// <summary>Allow-listed extensions - never trust the client-supplied Content-Type header alone.</summary>
    public HashSet<string> AllowedExtensions { get; set; } =
    [
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".csv", ".txt",
        ".png", ".jpg", ".jpeg", ".gif", ".zip"
    ];
}

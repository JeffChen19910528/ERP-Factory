namespace ERP.Modules.Attachment.Application.Storage;

public sealed record AttachmentVirusScanResult(bool IsClean, string? ThreatName);

/// <summary>
/// Documented gap (per the task brief): security-standard.md requires a virus scan for uploaded files, but
/// no real AV engine (e.g. ClamAV) is wired into this platform yet - mirrors ImportExport's own
/// IFileVirusScanner gap exactly. Infrastructure's default registration (<c>NoOpAttachmentVirusScanner</c>)
/// always reports clean and is clearly documented as not a real control. Wiring a real scanner is a
/// follow-up, not part of this pass.
/// </summary>
public interface IAttachmentVirusScanner
{
    Task<AttachmentVirusScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default);
}

using ERP.Modules.Attachment.Application.Storage;

namespace ERP.Modules.Attachment.Infrastructure.Security;

/// <summary>
/// Documented gap: security-standard.md requires a virus scan for every uploaded file, but no real AV
/// engine (e.g. ClamAV) is wired into this platform yet - this default registration always reports clean.
/// Upload/UploadNewVersion commands always call IAttachmentVirusScanner regardless, so wiring a real
/// scanner later is a one-line DI change with zero Application-layer changes. Not a real control - do not
/// treat this as satisfying the requirement.
/// </summary>
public sealed class NoOpAttachmentVirusScanner : IAttachmentVirusScanner
{
    public Task<AttachmentVirusScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AttachmentVirusScanResult(IsClean: true, ThreatName: null));
}

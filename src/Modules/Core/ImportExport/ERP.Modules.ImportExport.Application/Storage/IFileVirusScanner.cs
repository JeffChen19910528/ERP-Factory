namespace ERP.Modules.ImportExport.Application.Storage;

public sealed record VirusScanResult(bool IsClean, string? ThreatName);

/// <summary>
/// Documented gap (per the task brief): security-standard.md requires a virus scan for uploaded files,
/// but no real AV engine (e.g. ClamAV) is wired into this platform yet. This interface is the hook point
/// UploadImportFileCommand always calls - Infrastructure's default registration
/// (<c>NoOpFileVirusScanner</c>) always reports clean and is clearly documented as not a real control.
/// Wiring a real scanner is a follow-up, not part of this pass.
/// </summary>
public interface IFileVirusScanner
{
    Task<VirusScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default);
}

using ERP.Modules.ImportExport.Application.Storage;

namespace ERP.Modules.ImportExport.Infrastructure.Security;

/// <summary>
/// Documented gap: security-standard.md requires a virus scan for every uploaded file, but no real AV
/// engine (e.g. ClamAV) is wired into this platform yet - this default registration always reports clean.
/// UploadImportFileCommand always calls IFileVirusScanner regardless, so wiring a real scanner later is a
/// one-line DI change (register a different IFileVirusScanner implementation) with zero Application-layer
/// changes. Not a real control - do not treat this as satisfying the requirement.
/// </summary>
public sealed class NoOpFileVirusScanner : IFileVirusScanner
{
    public Task<VirusScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default) =>
        Task.FromResult(new VirusScanResult(IsClean: true, ThreatName: null));
}

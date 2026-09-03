using ERP.Modules.RfDevice.Domain.ScanCommands;

namespace ERP.Modules.RfDevice.Application.Common.Ports;

/// <summary>
/// The one, explicit cross-module dependency this entire module has - Barcode Foundation's own public
/// Parse API, consumed through HTTP only (module-local port, no project reference), per
/// module-boundary-standard.md and docs/specifications/usecases/core/RfDeviceFoundation.md's Business Rule
/// 6 / Dependencies section.
/// </summary>
public interface IBarcodeService
{
    Task<BarcodeParseResult> ParseAsync(string rawValue, RfScanSymbology symbology, CancellationToken cancellationToken = default);
}

public sealed record BarcodeParseResult(bool IsValid, IReadOnlyDictionary<string, string> Fields, IReadOnlyCollection<string> Errors);

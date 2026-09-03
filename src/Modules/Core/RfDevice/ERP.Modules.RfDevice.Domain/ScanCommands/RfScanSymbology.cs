namespace ERP.Modules.RfDevice.Domain.ScanCommands;

/// <summary>A module-local copy of Barcode Foundation's own BarcodeSymbology shape, per the no-shared-
/// library convention every cross-module port in this platform already follows.</summary>
public enum RfScanSymbology
{
    Ean13 = 0,
    Code128 = 1,
    QrCode = 2,
    Gs1 = 3
}

namespace ERP.Modules.Barcode.Domain.Symbologies;

/// <summary>QR's payload interpretation (URL, JSON, plain text) is entirely caller-defined - pass-through
/// value formatting/validation only (Edge Cases, docs/specifications/usecases/core/BarcodeFoundation.md).</summary>
public static class QrCodec
{
    public static string Generate(string value) => value;

    public static bool IsValid(string value) => !string.IsNullOrEmpty(value);
}

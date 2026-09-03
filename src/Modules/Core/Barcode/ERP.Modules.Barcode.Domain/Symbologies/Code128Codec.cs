namespace ERP.Modules.Barcode.Domain.Symbologies;

/// <summary>Code128 is a general-purpose linear encoding with no platform-defined internal structure to
/// decompose (Edge Cases, docs/specifications/usecases/core/BarcodeFoundation.md) - pass-through
/// value formatting/validation only (full ASCII 0-127 charset).</summary>
public static class Code128Codec
{
    public static string Generate(string value) => value;

    public static bool IsValid(string value) => !string.IsNullOrEmpty(value) && value.All(c => c <= 127);
}

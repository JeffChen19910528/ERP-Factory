namespace ERP.Modules.Barcode.Domain.Symbologies;

/// <summary>Simple `{FieldName}` placeholder substitution over a BarcodeTemplate's FormatPattern - used by
/// the three non-GS1 symbologies (Ean13/Code128/QrCode), which have no element structure of their own
/// (Business Rule 1, docs/specifications/usecases/core/BarcodeFoundation.md).</summary>
public static class FormatPatternComposer
{
    public static string Compose(string pattern, IReadOnlyDictionary<string, string> fieldValues)
    {
        var result = pattern;
        foreach (var (key, value) in fieldValues)
        {
            result = result.Replace("{" + key + "}", value);
        }

        return result;
    }
}

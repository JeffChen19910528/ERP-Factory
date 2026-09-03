namespace ERP.Modules.Barcode.Domain.Symbologies;

public sealed record Gs1ApplicationIdentifierDefinition(string ApplicationIdentifier, string Name, bool IsFixedLength, int? FixedLength);

/// <summary>
/// A deliberately small, ERP-relevant subset of the real GS1 General Specifications Application Identifier
/// table (which has 100+ entries) - the seven AIs relevant to this platform's own Product/Lot/Batch/Serial/
/// Shipment/Goods Receipt concepts (Business Rule 2,
/// docs/specifications/usecases/core/BarcodeFoundation.md). Expanding this table is a small, additive
/// change, not a redesign.
/// </summary>
public static class Gs1ApplicationIdentifierCatalog
{
    public static readonly IReadOnlyDictionary<string, Gs1ApplicationIdentifierDefinition> Entries =
        new List<Gs1ApplicationIdentifierDefinition>
        {
            new("01", "GTIN", true, 14),
            new("10", "BatchOrLot", false, 20),
            new("21", "SerialNumber", false, 20),
            new("17", "ExpirationDate", true, 6),
            new("11", "ProductionDate", true, 6),
            new("30", "VariableCount", false, 8),
            new("37", "CountOfItems", false, 8)
        }.ToDictionary(e => e.ApplicationIdentifier);

    public static bool IsSupported(string applicationIdentifier) => Entries.ContainsKey(applicationIdentifier);

    public static Gs1ApplicationIdentifierDefinition Get(string applicationIdentifier) => Entries[applicationIdentifier];
}

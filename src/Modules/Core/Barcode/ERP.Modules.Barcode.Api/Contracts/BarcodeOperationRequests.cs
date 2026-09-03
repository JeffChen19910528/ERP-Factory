using BarcodeSymbology = global::ERP.Modules.Barcode.Domain.Templates.BarcodeSymbology;

namespace ERP.Modules.Barcode.Api.Contracts;

public sealed record GenerateBarcodeRequest(string? EntityType, Guid? TemplateId, IReadOnlyDictionary<string, string> FieldValues);

public sealed record ParseBarcodeRequest(string RawValue, BarcodeSymbology Symbology);

public sealed record ValidateBarcodeRequest(string RawValue, BarcodeSymbology Symbology);

namespace ERP.Modules.Barcode.Application.Operations.Dtos;

public sealed record GeneratedBarcodeDto(string RawValue, string Symbology, string DisplayValue);

public sealed record ParsedBarcodeDto(string Symbology, IReadOnlyDictionary<string, string> Fields, bool IsValid, IReadOnlyCollection<string> Errors);

public sealed record BarcodeValidationResultDto(bool IsValid, IReadOnlyCollection<string> Errors);

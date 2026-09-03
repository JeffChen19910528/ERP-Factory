namespace ERP.Modules.Barcode.Application.Templates.Dtos;

public sealed record Gs1ElementDefinitionDto(Guid Id, string ApplicationIdentifier, string FieldName, int Order, bool IsFixedLength, int? FixedLength);

public sealed record BarcodeTemplateDto(
    Guid Id,
    string Name,
    string Symbology,
    string? FormatPattern,
    string Status,
    string? Remark,
    IReadOnlyCollection<Gs1ElementDefinitionDto> Gs1Elements);

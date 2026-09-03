namespace ERP.Modules.Barcode.Application.Definitions.Dtos;

public sealed record BarcodeDefinitionDto(Guid Id, string EntityType, Guid BarcodeTemplateId, bool IsDefault);

namespace ERP.Modules.Barcode.Api.Contracts;

public sealed record CreateBarcodeDefinitionRequest(string EntityType, Guid BarcodeTemplateId, bool IsDefault);

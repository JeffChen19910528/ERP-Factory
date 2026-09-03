using ERP.Modules.Barcode.Application.Definitions.Dtos;
using ERP.Modules.Barcode.Domain.Definitions;

namespace ERP.Modules.Barcode.Application.Definitions.Mapping;

public static class BarcodeDefinitionMapping
{
    public static BarcodeDefinitionDto ToDto(this BarcodeDefinition definition) => new(
        definition.Id, definition.EntityType, definition.BarcodeTemplateId, definition.IsDefault);
}

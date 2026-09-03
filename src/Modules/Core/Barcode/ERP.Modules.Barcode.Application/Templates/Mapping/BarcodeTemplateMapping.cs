using ERP.Modules.Barcode.Application.Templates.Dtos;
using ERP.Modules.Barcode.Domain.Templates;

namespace ERP.Modules.Barcode.Application.Templates.Mapping;

public static class BarcodeTemplateMapping
{
    public static BarcodeTemplateDto ToDto(this BarcodeTemplate template) => new(
        template.Id,
        template.Name,
        template.Symbology.ToString(),
        template.FormatPattern,
        template.Status.ToString(),
        template.Remark,
        template.Gs1Elements
            .OrderBy(e => e.Order)
            .Select(e => new Gs1ElementDefinitionDto(e.Id, e.ApplicationIdentifier, e.FieldName, e.Order, e.IsFixedLength, e.FixedLength))
            .ToArray());
}

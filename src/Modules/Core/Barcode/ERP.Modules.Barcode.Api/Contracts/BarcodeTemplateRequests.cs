using ERP.Modules.Barcode.Application.Templates.Commands.CreateBarcodeTemplate;
using ERP.Modules.Barcode.Application.Templates.Commands.UpdateBarcodeTemplate;
using BarcodeSymbology = global::ERP.Modules.Barcode.Domain.Templates.BarcodeSymbology;

namespace ERP.Modules.Barcode.Api.Contracts;

public sealed record CreateBarcodeTemplateRequest(
    string Name, BarcodeSymbology Symbology, string? FormatPattern, IReadOnlyCollection<CreateBarcodeTemplateGs1ElementInput> Gs1Elements,
    string? Remark);

public sealed record UpdateBarcodeTemplateRequest(string? FormatPattern, IReadOnlyCollection<UpdateBarcodeTemplateGs1ElementInput> Gs1Elements, string? Remark);

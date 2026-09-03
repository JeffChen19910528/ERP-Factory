using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Operations.Dtos;
using ERP.Modules.Barcode.Domain.Symbologies;
using ERP.Modules.Barcode.Domain.Templates;
using MediatR;

namespace ERP.Modules.Barcode.Application.Operations.Queries.ParseBarcode;

/// <summary>Pure - no database lookup at all. GS1 parsing needs only the static
/// Gs1ApplicationIdentifierCatalog (a published standard, not this platform's own Template records);
/// EAN13/Code128/QR need only their own symbology-native structural rules (Edge Cases,
/// docs/specifications/usecases/core/BarcodeFoundation.md).</summary>
public sealed record ParseBarcodeQuery(string RawValue, BarcodeSymbology Symbology) : IQuery<ParsedBarcodeDto>;

public sealed class ParseBarcodeQueryHandler : IRequestHandler<ParseBarcodeQuery, ParsedBarcodeDto>
{
    public Task<ParsedBarcodeDto> Handle(ParseBarcodeQuery request, CancellationToken cancellationToken)
    {
        var result = request.Symbology switch
        {
            BarcodeSymbology.Ean13 => ParseEan13(request.RawValue),
            BarcodeSymbology.Code128 => ParsePassthrough(request.RawValue, Code128Codec.IsValid, "Code128"),
            BarcodeSymbology.QrCode => ParsePassthrough(request.RawValue, QrCodec.IsValid, "QrCode"),
            BarcodeSymbology.Gs1 => ParseGs1(request.RawValue),
            _ => new ParsedBarcodeDto(request.Symbology.ToString(), new Dictionary<string, string>(), false, ["BARCODE_SYMBOLOGY_UNSUPPORTED"])
        };

        return Task.FromResult(result);
    }

    private static ParsedBarcodeDto ParseEan13(string rawValue)
    {
        var validation = Ean13Codec.Validate(rawValue);
        var fields = validation.IsValid
            ? new Dictionary<string, string> { ["Value"] = rawValue }
            : new Dictionary<string, string>();

        return new ParsedBarcodeDto(BarcodeSymbology.Ean13.ToString(), fields, validation.IsValid, validation.Errors);
    }

    private static ParsedBarcodeDto ParsePassthrough(string rawValue, Func<string, bool> isValid, string symbologyName)
    {
        var valid = isValid(rawValue);
        var fields = valid ? new Dictionary<string, string> { ["Value"] = rawValue } : new Dictionary<string, string>();
        return new ParsedBarcodeDto(symbologyName, fields, valid, valid ? [] : ["BARCODE_VALUE_INVALID"]);
    }

    private static ParsedBarcodeDto ParseGs1(string rawValue)
    {
        var parsed = Gs1Codec.Parse(rawValue);
        return new ParsedBarcodeDto(BarcodeSymbology.Gs1.ToString(), parsed.Fields, parsed.IsValid, parsed.Errors);
    }
}

using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Operations.Dtos;
using ERP.Modules.Barcode.Domain.Symbologies;
using ERP.Modules.Barcode.Domain.Templates;
using MediatR;

namespace ERP.Modules.Barcode.Application.Operations.Queries.ValidateBarcode;

/// <summary>Pure - no database lookup, no field extraction (see ParseBarcodeQuery for the field-extracting
/// variant). Structural validation only.</summary>
public sealed record ValidateBarcodeQuery(string RawValue, BarcodeSymbology Symbology) : IQuery<BarcodeValidationResultDto>;

public sealed class ValidateBarcodeQueryHandler : IRequestHandler<ValidateBarcodeQuery, BarcodeValidationResultDto>
{
    public Task<BarcodeValidationResultDto> Handle(ValidateBarcodeQuery request, CancellationToken cancellationToken)
    {
        BarcodeValidationResultDto result;

        switch (request.Symbology)
        {
            case BarcodeSymbology.Ean13:
                var ean13 = Ean13Codec.Validate(request.RawValue);
                result = new BarcodeValidationResultDto(ean13.IsValid, ean13.Errors);
                break;
            case BarcodeSymbology.Code128:
                var code128Valid = Code128Codec.IsValid(request.RawValue);
                result = new BarcodeValidationResultDto(code128Valid, code128Valid ? [] : ["BARCODE_VALUE_INVALID"]);
                break;
            case BarcodeSymbology.QrCode:
                var qrValid = QrCodec.IsValid(request.RawValue);
                result = new BarcodeValidationResultDto(qrValid, qrValid ? [] : ["BARCODE_VALUE_INVALID"]);
                break;
            case BarcodeSymbology.Gs1:
                var gs1 = Gs1Codec.Parse(request.RawValue);
                result = new BarcodeValidationResultDto(gs1.IsValid, gs1.Errors);
                break;
            default:
                result = new BarcodeValidationResultDto(false, ["BARCODE_SYMBOLOGY_UNSUPPORTED"]);
                break;
        }

        return Task.FromResult(result);
    }
}

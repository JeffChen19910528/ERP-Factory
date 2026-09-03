using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Operations.Dtos;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.Modules.Barcode.Domain.Symbologies;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Barcode.Application.Operations.Queries.GenerateBarcode;

/// <summary>Stateless - computes a value from caller-supplied FieldValues and configuration
/// (BarcodeTemplate/BarcodeDefinition); nothing is persisted (Business Rule 4,
/// docs/specifications/usecases/core/BarcodeFoundation.md). Either TemplateId or EntityType must be
/// supplied - EntityType resolves to that type's Default BarcodeDefinition.</summary>
public sealed record GenerateBarcodeQuery(string? EntityType, Guid? TemplateId, IReadOnlyDictionary<string, string> FieldValues)
    : IQuery<GeneratedBarcodeDto>;

public sealed class GenerateBarcodeQueryHandler(
    IBarcodeTemplateRepository templateRepository, IBarcodeDefinitionRepository definitionRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GenerateBarcodeQuery, GeneratedBarcodeDto>
{
    public async Task<GeneratedBarcodeDto> Handle(GenerateBarcodeQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var template = await ResolveTemplateAsync(request, companyId, cancellationToken);

        return template.Symbology switch
        {
            BarcodeSymbology.Ean13 => GenerateEan13(template, request.FieldValues),
            BarcodeSymbology.Code128 => GenerateCode128(template, request.FieldValues),
            BarcodeSymbology.QrCode => GenerateQrCode(template, request.FieldValues),
            BarcodeSymbology.Gs1 => GenerateGs1(template, request.FieldValues),
            _ => throw new DomainException("BARCODE_SYMBOLOGY_UNSUPPORTED", $"Symbology '{template.Symbology}' is not supported.")
        };
    }

    private async Task<BarcodeTemplate> ResolveTemplateAsync(GenerateBarcodeQuery request, Guid companyId, CancellationToken cancellationToken)
    {
        if (request.TemplateId.HasValue)
        {
            var template = await templateRepository.GetByIdAsync(request.TemplateId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("BarcodeTemplate", request.TemplateId.Value);

            if (template.CompanyId != companyId)
            {
                throw new EntityNotFoundException("BarcodeTemplate", request.TemplateId.Value);
            }

            return template;
        }

        if (string.IsNullOrWhiteSpace(request.EntityType))
        {
            throw new DomainException("BARCODE_TEMPLATE_OR_ENTITY_TYPE_REQUIRED", "Either a TemplateId or an EntityType is required.");
        }

        var definition = await definitionRepository.GetDefaultByEntityTypeAsync(companyId, request.EntityType, cancellationToken)
            ?? throw new DomainException("BARCODE_DEFINITION_NOT_FOUND", $"No Default Barcode Definition exists for EntityType '{request.EntityType}'.");

        return await templateRepository.GetByIdAsync(definition.BarcodeTemplateId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeTemplate", definition.BarcodeTemplateId);
    }

    private static GeneratedBarcodeDto GenerateEan13(BarcodeTemplate template, IReadOnlyDictionary<string, string> fieldValues)
    {
        var payload = FormatPatternComposer.Compose(template.FormatPattern!, fieldValues);
        var value = Ean13Codec.Generate(payload);
        return new GeneratedBarcodeDto(value, template.Symbology.ToString(), value);
    }

    private static GeneratedBarcodeDto GenerateCode128(BarcodeTemplate template, IReadOnlyDictionary<string, string> fieldValues)
    {
        var composed = FormatPatternComposer.Compose(template.FormatPattern!, fieldValues);
        var value = Code128Codec.Generate(composed);
        if (!Code128Codec.IsValid(value))
        {
            throw new DomainException("CODE128_VALUE_INVALID", "The composed Code128 value is empty or contains unsupported characters.");
        }

        return new GeneratedBarcodeDto(value, template.Symbology.ToString(), value);
    }

    private static GeneratedBarcodeDto GenerateQrCode(BarcodeTemplate template, IReadOnlyDictionary<string, string> fieldValues)
    {
        var composed = FormatPatternComposer.Compose(template.FormatPattern!, fieldValues);
        var value = QrCodec.Generate(composed);
        if (!QrCodec.IsValid(value))
        {
            throw new DomainException("QRCODE_VALUE_INVALID", "The composed QR Code value is empty.");
        }

        return new GeneratedBarcodeDto(value, template.Symbology.ToString(), value);
    }

    private static GeneratedBarcodeDto GenerateGs1(BarcodeTemplate template, IReadOnlyDictionary<string, string> fieldValues)
    {
        var composed = Gs1Codec.Compose(template.Gs1Elements, fieldValues);
        return new GeneratedBarcodeDto(composed.RawValue, template.Symbology.ToString(), composed.DisplayValue);
    }
}

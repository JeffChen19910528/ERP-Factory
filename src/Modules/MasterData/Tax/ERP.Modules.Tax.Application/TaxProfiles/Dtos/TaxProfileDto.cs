namespace ERP.Modules.Tax.Application.TaxProfiles.Dtos;

public sealed record TaxRateDto(Guid Id, decimal Rate, DateOnly EffectiveDate, DateOnly? ExpiryDate);

public sealed record TaxProfileDto(
    Guid Id,
    string Code,
    string Name,
    string Type,
    string Status,
    IReadOnlyCollection<TaxRateDto> Rates);

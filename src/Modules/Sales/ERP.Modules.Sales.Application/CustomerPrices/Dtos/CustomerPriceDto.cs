namespace ERP.Modules.Sales.Application.CustomerPrices.Dtos;

public sealed record CustomerPriceDto(
    Guid Id,
    Guid CustomerId,
    Guid ProductId,
    Guid CurrencyId,
    string PricingType,
    decimal? UnitPrice,
    decimal? DiscountPercentage,
    int MinQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    string Status,
    Guid? RuleDefinitionId,
    DateTimeOffset CreatedAt);

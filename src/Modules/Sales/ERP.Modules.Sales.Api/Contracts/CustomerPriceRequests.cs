using CustomerPricingType = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPricingType;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreateCustomerPriceRequest(
    Guid CustomerId,
    Guid ProductId,
    Guid CurrencyId,
    CustomerPricingType PricingType,
    decimal? UnitPrice,
    decimal? DiscountPercentage,
    int MinQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority);

public sealed record UpdateCustomerPriceRequest(
    CustomerPricingType PricingType,
    decimal? UnitPrice,
    decimal? DiscountPercentage,
    int MinQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority);

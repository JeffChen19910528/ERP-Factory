using ERP.Modules.Sales.Application.CustomerPrices.Dtos;
using CustomerPriceEntity = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;

namespace ERP.Modules.Sales.Application.CustomerPrices.Mapping;

public static class CustomerPriceMapping
{
    public static CustomerPriceDto ToDto(this CustomerPriceEntity customerPrice) =>
        new(
            customerPrice.Id,
            customerPrice.CustomerId,
            customerPrice.ProductId,
            customerPrice.CurrencyId,
            customerPrice.PricingType.ToString(),
            customerPrice.UnitPrice,
            customerPrice.DiscountPercentage?.Value,
            customerPrice.MinQuantity,
            customerPrice.EffectiveFrom,
            customerPrice.EffectiveTo,
            customerPrice.Priority,
            customerPrice.Status.ToString(),
            customerPrice.RuleDefinitionId,
            customerPrice.CreatedAt);
}

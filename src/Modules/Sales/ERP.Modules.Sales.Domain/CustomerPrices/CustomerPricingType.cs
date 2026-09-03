namespace ERP.Modules.Sales.Domain.CustomerPrices;

/// <summary>Which kind of override a CustomerPrice record carries - a fixed replacement UnitPrice, or a
/// DiscountPercentage taken off whatever price PriceList/quantity-break resolution would otherwise
/// produce. Exactly one of CustomerPrice.UnitPrice/DiscountPercentage is populated, matching the type.</summary>
public enum CustomerPricingType
{
    FixedPrice = 1,
    DiscountPercentage = 2
}

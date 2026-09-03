namespace ERP.Modules.Sales.Domain.Promotions;

/// <summary>Which kind of promotional effect a Promotion carries. Percentage/FixedAmount both reduce a
/// Sales Order line's UnitPrice (mirrors CustomerPricingType's own FixedPrice/DiscountPercentage split);
/// BuyXGetY instead grants free units of the *same* Product rather than reducing its UnitPrice - see
/// Promotion.cs's own doc comment for how BuyXGetY is represented and interpreted at order-line time.</summary>
public enum PromotionType
{
    Percentage = 1,
    FixedAmount = 2,
    BuyXGetY = 3
}

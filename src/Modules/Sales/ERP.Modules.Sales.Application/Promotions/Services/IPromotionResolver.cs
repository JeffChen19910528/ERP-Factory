namespace ERP.Modules.Sales.Application.Promotions.Services;

/// <summary>
/// The runtime integration point SalesOrderLineResolver calls (additively, alongside its existing
/// PriceList/CustomerPricing/DiscountPolicy calls) to ask whether a Promotion should apply to a line. The
/// decision of which Promotion wins is always a Rule Engine evaluation - see DefaultPromotionResolver's
/// own doc comment and Sales/README.md's Promotion section.
/// </summary>
public interface IPromotionResolver
{
    Task<PromotionResolution?> ResolveAsync(
        Guid companyId,
        Guid customerId,
        Guid productId,
        decimal quantity,
        string? customerCategory,
        string? productCategory,
        DateOnly orderDate,
        CancellationToken cancellationToken = default);
}

/// <summary>Either DiscountPercentage, DiscountAmount, or both BuyQuantity/GetQuantity are populated,
/// matching whichever Promotion's mirrored RuleDefinition action won the Rule Engine evaluation. Never
/// more than one of the three "shapes" is populated at once, since a RuleDefinition's Action is one of
/// SetValue/DiscountPercentage, SetValue/DiscountAmount, or BuyXGetY/FreeGoods (see Promotion.cs's own
/// doc comment for the encoding).</summary>
public sealed record PromotionResolution(decimal? DiscountPercentage, decimal? DiscountAmount, int? BuyQuantity, int? GetQuantity);

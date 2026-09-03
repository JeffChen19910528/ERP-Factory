namespace ERP.Modules.Sales.Application.CustomerPrices.Services;

/// <summary>
/// The runtime integration point SalesOrderLineResolver calls (additively, alongside its existing
/// PriceList/DiscountPolicy calls) to ask whether a Customer Pricing override should apply to a line.
/// The decision of which override wins is always a Rule Engine evaluation - see
/// DefaultCustomerPricingResolver's own doc comment and Sales/README.md's Customer Pricing section.
/// </summary>
public interface ICustomerPricingResolver
{
    Task<CustomerPricingResolution?> ResolveAsync(
        Guid customerId,
        Guid productId,
        decimal quantity,
        string? customerCategory,
        string? productCategory,
        Guid currencyId,
        DateOnly orderDate,
        CancellationToken cancellationToken = default);
}

/// <summary>At most one of UnitPrice/DiscountPercentage is populated, matching whichever CustomerPrice
/// record's mirrored RuleDefinition action won the Rule Engine evaluation.</summary>
public sealed record CustomerPricingResolution(decimal? UnitPrice, decimal? DiscountPercentage);

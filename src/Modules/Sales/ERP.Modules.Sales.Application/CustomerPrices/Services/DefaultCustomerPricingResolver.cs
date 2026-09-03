using System.Globalization;
using ERP.Modules.Sales.Application.Common.Ports;
using CustomerPriceEntity = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;
using CustomerPriceStatus = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPriceStatus;
using ICustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;

namespace ERP.Modules.Sales.Application.CustomerPrices.Services;

/// <summary>
/// Default ICustomerPricingResolver. CustomerPrice's own repository remains the human-editable source
/// of truth and audit trail (an administrator creates/edits/activates records here); this resolver never
/// compares candidate CustomerPrice records against each other itself - it only uses the repository to
/// cheaply short-circuit ("is there even an Active, Rule-Engine-linked candidate for this Customer/
/// Product pair before paying for an HTTP round trip"), then delegates the actual winner-selection to
/// Rule Engine's EvaluateRulesQuery via ICustomerPricingRuleEngineService.EvaluateAsync. This is the
/// concrete mechanism behind the non-negotiable requirement that configurable pricing rules are not a
/// hardcoded if/else chain - see CustomerPrice.cs's own doc comment for the full activation-time design.
/// </summary>
public sealed class DefaultCustomerPricingResolver(
    ICustomerPriceRepository customerPriceRepository,
    ICustomerPricingRuleEngineService ruleEngineService) : ICustomerPricingResolver
{
    public const string Category = "Sales.CustomerPricing";

    public async Task<CustomerPricingResolution?> ResolveAsync(
        Guid customerId,
        Guid productId,
        decimal quantity,
        string? customerCategory,
        string? productCategory,
        Guid currencyId,
        DateOnly orderDate,
        CancellationToken cancellationToken = default)
    {
        var candidates = await customerPriceRepository.GetByCustomerAndProductAsync(customerId, productId, cancellationToken);
        if (!HasEvaluableCandidate(candidates, currencyId))
        {
            return null;
        }

        var context = new Dictionary<string, string>
        {
            ["CustomerId"] = customerId.ToString(),
            ["ProductId"] = productId.ToString(),
            ["CustomerCategory"] = customerCategory ?? string.Empty,
            ["ProductCategory"] = productCategory ?? string.Empty,
            ["Quantity"] = quantity.ToString(CultureInfo.InvariantCulture),
            ["CurrencyId"] = currencyId.ToString(),
            ["OrderDate"] = orderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        var result = await ruleEngineService.EvaluateAsync(Category, context, orderDate, cancellationToken);

        // Actions come back merged in Priority-ascending order across every matched RuleDefinition
        // (RuleEvaluationEngine's own contract) - the first action per TargetField is therefore the
        // highest-priority (lowest Priority number) matching rule's decision, i.e. the winner.
        var unitPriceAction = result.Actions.FirstOrDefault(a => a.TargetField == "UnitPrice");
        var discountAction = result.Actions.FirstOrDefault(a => a.TargetField == "DiscountPercentage");

        if (unitPriceAction is null && discountAction is null)
        {
            return null;
        }

        return new CustomerPricingResolution(
            unitPriceAction is not null ? decimal.Parse(unitPriceAction.Value, CultureInfo.InvariantCulture) : null,
            discountAction is not null ? decimal.Parse(discountAction.Value, CultureInfo.InvariantCulture) : null);
    }

    /// <summary>Only the Currency filter is applied here as a cheap short-circuit (an exact-match concept
    /// this resolver can safely pre-filter on); MinQuantity tier arbitration is deliberately left entirely
    /// to Rule Engine's own GreaterThanOrEqual Condition evaluation, never compared here, so that "which
    /// tier wins" is never a hardcoded Sales-side comparison.</summary>
    private static bool HasEvaluableCandidate(IReadOnlyList<CustomerPriceEntity> candidates, Guid currencyId) =>
        candidates.Any(c => c.Status == CustomerPriceStatus.Active && c.RuleDefinitionId is not null && c.CurrencyId == currencyId);
}

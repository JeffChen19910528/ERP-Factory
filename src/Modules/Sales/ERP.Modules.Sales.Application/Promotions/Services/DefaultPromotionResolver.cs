using System.Globalization;
using ERP.Modules.Sales.Application.Common.Ports;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.Application.Promotions.Services;

/// <summary>
/// Default IPromotionResolver. Mirrors DefaultCustomerPricingResolver exactly: Promotion's own repository
/// remains the human-editable source of truth an administrator creates/edits/activates; this resolver
/// only uses it to cheaply short-circuit ("is there even an Active, Rule-Engine-linked Promotion for this
/// Company before paying for an HTTP round trip"), then delegates the actual winner-selection entirely to
/// Rule Engine's EvaluateRulesQuery via IPromotionRuleEngineService.EvaluateAsync - eligibility (Customer/
/// CustomerCategory/Product/ProductCategory scoping) is never compared here.
/// </summary>
public sealed class DefaultPromotionResolver(
    PromotionRepository promotionRepository,
    IPromotionRuleEngineService ruleEngineService) : IPromotionResolver
{
    public const string Category = "Sales.Promotion";

    public async Task<PromotionResolution?> ResolveAsync(
        Guid companyId,
        Guid customerId,
        Guid productId,
        decimal quantity,
        string? customerCategory,
        string? productCategory,
        DateOnly orderDate,
        CancellationToken cancellationToken = default)
    {
        // NOTE: the short-circuit below is intentionally per-Company (not per-Customer/Product like
        // DefaultCustomerPricingResolver) - a Promotion may be scoped purely to a ProductCategory/
        // CustomerCategory rather than a specific Customer/Product pair, so there is no cheap local
        // Customer/Product filter that would not risk silently skipping a category-wide promotion.
        var candidates = await promotionRepository.GetActiveByCompanyAsync(companyId, cancellationToken);
        if (candidates.Count == 0)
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
            ["OrderDate"] = orderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        var result = await ruleEngineService.EvaluateAsync(Category, context, orderDate, cancellationToken);

        // Actions come back merged in Priority-ascending order across every matched RuleDefinition
        // (RuleEvaluationEngine's own contract) - the first action per TargetField is therefore the
        // highest-priority (lowest Priority number) matching Promotion's decision, i.e. the winner.
        var percentageAction = result.Actions.FirstOrDefault(a => a.TargetField == "DiscountPercentage");
        var amountAction = result.Actions.FirstOrDefault(a => a.TargetField == "DiscountAmount");
        var freeGoodsAction = result.Actions.FirstOrDefault(a => a.ActionType == "BuyXGetY" && a.TargetField == "FreeGoods");

        if (percentageAction is null && amountAction is null && freeGoodsAction is null)
        {
            return null;
        }

        int? buyQuantity = null;
        int? getQuantity = null;
        if (freeGoodsAction is not null)
        {
            var parts = freeGoodsAction.Value.Split(':', StringSplitOptions.RemoveEmptyEntries);
            buyQuantity = int.Parse(parts[0], CultureInfo.InvariantCulture);
            getQuantity = int.Parse(parts[1], CultureInfo.InvariantCulture);
        }

        return new PromotionResolution(
            percentageAction is not null ? decimal.Parse(percentageAction.Value, CultureInfo.InvariantCulture) : null,
            amountAction is not null ? decimal.Parse(amountAction.Value, CultureInfo.InvariantCulture) : null,
            buyQuantity,
            getQuantity);
    }
}

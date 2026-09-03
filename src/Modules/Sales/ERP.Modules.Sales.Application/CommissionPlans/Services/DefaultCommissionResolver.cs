using System.Globalization;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Domain.CommissionPlans;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Services;

/// <summary>
/// Default ICommissionResolver. Mirrors DefaultPromotionResolver exactly: CommissionPlan's own
/// repository remains the human-editable source of truth an administrator creates/edits/activates; this
/// resolver only uses it to cheaply short-circuit ("is there even an Active, Rule-Engine-linked
/// CommissionPlan for this Company before paying for an HTTP round trip"), then delegates the actual
/// winner-selection entirely to Rule Engine's EvaluateRulesQuery via
/// ICommissionRuleEngineService.EvaluateAsync.
///
/// Actions come back merged in Priority-ascending order across every matched RuleDefinition (the same
/// contract DefaultPromotionResolver relies on) - each action's TargetField is "Commission:{Code}:Tier{n}"
/// (see CommissionPlan.cs's own doc comment), so the *first* action's Code segment identifies the
/// highest-priority matching Plan. Only that Plan's own tier actions are then used; any other matched
/// Plan's actions (lower priority) are discarded, exactly like Promotion's "first action per TargetField
/// wins" rule generalized to a whole group of TargetFields sharing one Code prefix.
///
/// The bracket amount itself (a standard progressive/marginal-tier calculation: the portion of
/// OrderTotal within each tier's [From, To) range is charged at that tier's own Rate) is computed here in
/// Sales - but the breakpoints and rates it operates over always came from Rule Engine's evaluation, so
/// this is a generic algorithm applied to externally-resolved data, not a hardcoded business rule
/// (identical in spirit to DefaultPromotionResolver parsing "3:1" BuyXGetY encodings locally).
/// </summary>
public sealed class DefaultCommissionResolver(
    CommissionPlanRepository commissionPlanRepository,
    ICommissionRuleEngineService ruleEngineService) : ICommissionResolver
{
    public const string Category = "Sales.Commission";

    private const string ActionTargetPrefix = "Commission:";

    public async Task<CommissionResolution?> ResolveAsync(
        Guid companyId,
        Guid salespersonId,
        string? salespersonCategory,
        decimal orderTotal,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default)
    {
        var candidates = await commissionPlanRepository.GetActiveByCompanyAsync(companyId, cancellationToken);
        if (candidates.Count == 0)
        {
            return null;
        }

        var context = new Dictionary<string, string>
        {
            ["SalespersonId"] = salespersonId.ToString(),
            ["SalespersonCategory"] = salespersonCategory ?? string.Empty,
            ["OrderTotal"] = orderTotal.ToString(CultureInfo.InvariantCulture),
            // NOTE: ProductCategory/CustomerCategory are reserved context keys for future CommissionPlan
            // eligibility scoping (Commission.md's Constraints section) - CommissionPlan itself does not
            // yet expose either field, so they are always empty today.
            ["ProductCategory"] = string.Empty,
            ["CustomerCategory"] = string.Empty
        };

        var result = await ruleEngineService.EvaluateAsync(Category, context, asOfDate, cancellationToken);
        if (result.Actions.Count == 0)
        {
            return null;
        }

        var firstAction = result.Actions.First(a => a.TargetField.StartsWith(ActionTargetPrefix, StringComparison.Ordinal));
        var winningCode = ExtractCode(firstAction.TargetField);

        var winningPlan = candidates.FirstOrDefault(p => p.Code == winningCode);
        if (winningPlan is null)
        {
            return null;
        }

        var tiers = result.Actions
            .Where(a => ExtractCode(a.TargetField) == winningCode)
            .Select(a => CommissionRateTier.Parse(a.Value))
            .OrderBy(t => t.FromAmount)
            .ToList();

        if (tiers.Count == 0)
        {
            return null;
        }

        var computedAmount = ComputeBracketAmount(orderTotal, tiers);
        return new CommissionResolution(winningPlan.Id, computedAmount);
    }

    private static string ExtractCode(string targetField)
    {
        // "Commission:{Code}:Tier{n}" -> {Code}
        var withoutPrefix = targetField[ActionTargetPrefix.Length..];
        var lastColon = withoutPrefix.LastIndexOf(':');
        return lastColon < 0 ? withoutPrefix : withoutPrefix[..lastColon];
    }

    private static decimal ComputeBracketAmount(decimal orderTotal, IReadOnlyCollection<CommissionRateTier> tiers)
    {
        var total = 0m;

        foreach (var tier in tiers)
        {
            if (orderTotal <= tier.FromAmount)
            {
                break;
            }

            var bracketCeiling = tier.ToAmount is { } to ? Math.Min(to, orderTotal) : orderTotal;
            var amountInBracket = bracketCeiling - tier.FromAmount;
            if (amountInBracket > 0)
            {
                total += amountInBracket * (tier.RatePercentage / 100m);
            }
        }

        return total;
    }
}

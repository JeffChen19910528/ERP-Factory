namespace ERP.Modules.Purchase.Application.SupplierQuotations.Services;

/// <summary>
/// The shipped default ISupplierQuotationScoringPolicy: min-max normalizes Price and DeliveryLeadTimeDays
/// each to a 0-100 "closeness to the best value in this comparison set" sub-score (the cheapest/fastest
/// quotation scores 100 on that axis, others proportionally worse), then combines them via the caller's
/// weights. Per the BA spec's "Comparison / Scoring" section - normalization is always relative to the
/// comparison set itself, never against any global/external benchmark.
/// </summary>
public sealed class DefaultSupplierQuotationScoringPolicy : ISupplierQuotationScoringPolicy
{
    public IReadOnlyDictionary<Guid, decimal> Score(IReadOnlyCollection<SupplierQuotationComparisonFact> facts, SupplierQuotationScoringWeights weights)
    {
        if (facts.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }

        var minPrice = facts.Min(f => f.TotalPrice);
        var maxPrice = facts.Max(f => f.TotalPrice);
        var minLeadTime = facts.Min(f => f.DeliveryLeadTimeDays);
        var maxLeadTime = facts.Max(f => f.DeliveryLeadTimeDays);

        return facts.ToDictionary(
            f => f.SupplierQuotationId,
            f => NormalizeLowerIsBetter(f.TotalPrice, minPrice, maxPrice) * weights.PriceWeight
                 + NormalizeLowerIsBetter(f.DeliveryLeadTimeDays, minLeadTime, maxLeadTime) * weights.DeliveryLeadTimeWeight);
    }

    /// <summary>100 for the lowest (best) value in the set, 0 for the highest (worst), proportional between.
    /// When every value in the set is equal, every candidate scores 100 on that axis - there is no basis to
    /// prefer one over another on a factor with zero spread.</summary>
    private static decimal NormalizeLowerIsBetter(decimal value, decimal min, decimal max) =>
        max == min ? 100m : 100m * (max - value) / (max - min);
}

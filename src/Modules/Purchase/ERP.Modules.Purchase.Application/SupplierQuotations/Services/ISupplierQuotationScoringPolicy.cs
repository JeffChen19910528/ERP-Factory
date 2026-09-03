namespace ERP.Modules.Purchase.Application.SupplierQuotations.Services;

/// <summary>One Supplier Quotation's raw, already-computed comparison facts - never invented, always derived
/// directly from that quotation's own data (BA spec's "Comparison / Scoring" section). TotalPrice is
/// tax-inclusive and already converted to one comparison currency via the quotation's own frozen
/// ExchangeRate.</summary>
public sealed record SupplierQuotationComparisonFact(Guid SupplierQuotationId, decimal TotalPrice, int DeliveryLeadTimeDays);

/// <summary>Caller-specified weighting for each comparison factor - never hardcoded inside a policy
/// implementation. Both weights are expected to sum to a meaningful whole (typically 1.0), but this is left
/// to the caller's own judgment rather than enforced here.</summary>
public sealed record SupplierQuotationScoringWeights(decimal PriceWeight, decimal DeliveryLeadTimeWeight)
{
    public static SupplierQuotationScoringWeights Default { get; } = new(0.5m, 0.5m);
}

/// <summary>
/// Pluggable comparison-scoring port (architecture rule: "selection policy must support future Rule Engine
/// integration"). Scores a set of already-computed comparison facts under caller-supplied weights, returning
/// one 0-100 score per Supplier Quotation - never selects, never mutates any aggregate. A future
/// RuleEngineSupplierQuotationScoringPolicy could implement this same interface, delegating to Rule
/// Engine's own EvaluateRulesQuery, with zero change to the Query/Handler that calls it.
/// </summary>
public interface ISupplierQuotationScoringPolicy
{
    IReadOnlyDictionary<Guid, decimal> Score(IReadOnlyCollection<SupplierQuotationComparisonFact> facts, SupplierQuotationScoringWeights weights);
}

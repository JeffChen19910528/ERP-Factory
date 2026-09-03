using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.CommissionPlans;

/// <summary>
/// One rate breakpoint of a CommissionPlan - e.g. "2% for the portion of OrderTotal from 0 up to
/// 10,000; 3% for the portion above 10,000" is two CommissionRateTier records: (0, 10000, 2) and
/// (10000, null, 3). ToAmount is null only for the last (open-ended) tier. Tiers are never persisted as
/// their own table (see CommissionPlan.cs's own doc comment for the CSV-encoding rationale, identical to
/// CustomerIdsCsv/ProductIdsCsv on Promotion) - CommissionPlan.Create/Update validate that the full set
/// is contiguous and non-overlapping before mirroring it onto Rule Engine as one RuleAction per tier
/// (see ActivateCommissionPlanCommandHandler).
/// </summary>
public sealed record CommissionRateTier(decimal FromAmount, decimal? ToAmount, decimal RatePercentage)
{
    public static CommissionRateTier Parse(string encoded)
    {
        var parts = encoded.Split(':', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3)
        {
            throw new DomainException("COMMISSION_TIER_ENCODING_INVALID", $"Malformed commission tier encoding: '{encoded}'.");
        }

        var from = decimal.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
        var to = parts[1] == "OPEN" ? (decimal?)null : decimal.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        var rate = decimal.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
        return new CommissionRateTier(from, to, rate);
    }

    public string Encode() =>
        $"{FromAmount.ToString(System.Globalization.CultureInfo.InvariantCulture)}:" +
        $"{(ToAmount.HasValue ? ToAmount.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "OPEN")}:" +
        $"{RatePercentage.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
}

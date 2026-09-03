using ERP.SharedKernel.Domain;

namespace ERP.Modules.Tax.Domain.TaxProfiles;

/// <summary>Child entity - a Rate effective over a date range. Historical rates are never overwritten, only superseded by a new one.</summary>
public sealed class TaxRate : Entity<Guid>
{
    public Guid TaxProfileId { get; private set; }

    public decimal Rate { get; private set; }

    public DateOnly EffectiveDate { get; private set; }

    public DateOnly? ExpiryDate { get; private set; }

    private TaxRate()
    {
    }

    internal TaxRate(Guid taxProfileId, decimal rate, DateOnly effectiveDate, DateOnly? expiryDate)
        : base(Guid.NewGuid())
    {
        TaxProfileId = taxProfileId;
        Rate = rate;
        EffectiveDate = effectiveDate;
        ExpiryDate = expiryDate;
    }
}

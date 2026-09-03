using ERP.SharedKernel.Domain;

namespace ERP.Modules.Currency.Domain.Currencies;

/// <summary>
/// Child entity - the rate of this Currency against the Tenant's base/reporting currency, effective
/// on a given date. Append-only: "Never overwrite historical rate" (knowledge/finance/
/// accounting-principles.md "Currency Strategy").
/// </summary>
public sealed class CurrencyExchangeRate : Entity<Guid>
{
    public Guid CurrencyId { get; private set; }

    public DateOnly EffectiveDate { get; private set; }

    public decimal Rate { get; private set; }

    private CurrencyExchangeRate()
    {
    }

    internal CurrencyExchangeRate(Guid currencyId, DateOnly effectiveDate, decimal rate)
        : base(Guid.NewGuid())
    {
        CurrencyId = currencyId;
        EffectiveDate = effectiveDate;
        Rate = rate;
    }
}

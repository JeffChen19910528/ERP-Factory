using ERP.Modules.Currency.Domain.Currencies.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Currency.Domain.Currencies;

/// <summary>
/// Aggregate Root. Follows the Customer module's reference architecture (see Customer/README.md).
/// Unlike Customer/Supplier/Product/Warehouse, Currency is TenantOwnedAggregateRoot, not
/// CompanyOwnedAggregateRoot - currency codes and their exchange rate history are shared across every
/// Company within a Tenant (Company.md: "CurrencyId" is a per-Company *choice* of base currency, not
/// a per-Company *definition* of the currency itself).
/// </summary>
public sealed class Currency : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<CurrencyExchangeRate> _exchangeRates = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string Symbol { get; private set; } = null!;

    public int DecimalPlaces { get; private set; }

    public CurrencyStatus Status { get; private set; }

    public IReadOnlyCollection<CurrencyExchangeRate> ExchangeRates => _exchangeRates.AsReadOnly();

    private Currency()
    {
    }

    private Currency(Guid id, Guid tenantId, string code, string name, string symbol, int decimalPlaces, Guid createdBy)
        : base(id, tenantId)
    {
        Code = code;
        Name = name;
        Symbol = symbol;
        DecimalPlaces = decimalPlaces;
        Status = CurrencyStatus.Draft;
        MarkCreated(createdBy);
    }

    public static Currency Create(Guid tenantId, string code, string name, string symbol, int decimalPlaces, Guid createdBy)
    {
        if (code is null || code.Trim().Length != 3)
        {
            throw new DomainException("CURRENCY_CODE_INVALID", "Currency code must be a 3-letter ISO 4217 code.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("CURRENCY_NAME_REQUIRED", "Currency name is required.");
        }

        if (decimalPlaces is < 0 or > 6)
        {
            throw new DomainException("CURRENCY_DECIMAL_PLACES_INVALID", "Decimal places must be between 0 and 6.");
        }

        var currency = new Currency(Guid.NewGuid(), tenantId, code.Trim().ToUpperInvariant(), name.Trim(), symbol.Trim(), decimalPlaces, createdBy);
        currency.RaiseDomainEvent(new CurrencyCreated(currency.Id, currency.TenantId, currency.Code, currency.Name));
        return currency;
    }

    public void Update(string name, string symbol, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("CURRENCY_NAME_REQUIRED", "Currency name is required.");
        }

        Name = name.Trim();
        Symbol = symbol.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new CurrencyUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (CurrencyStatus.Draft or CurrencyStatus.Inactive))
        {
            throw new BusinessRuleViolationException("CURRENCY_INVALID_TRANSITION", "Only a Draft or Inactive currency can become Active.");
        }

        Status = CurrencyStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CurrencyActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != CurrencyStatus.Active)
        {
            throw new BusinessRuleViolationException("CURRENCY_INVALID_TRANSITION", "Only an Active currency can become Inactive.");
        }

        Status = CurrencyStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CurrencyDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != CurrencyStatus.Inactive)
        {
            throw new BusinessRuleViolationException("CURRENCY_INVALID_TRANSITION", "Only an Inactive currency can be archived.");
        }

        Status = CurrencyStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new CurrencyArchived(Id));
    }

    public bool IsUsable() => Status == CurrencyStatus.Active;

    /// <summary>Append-only - rejects re-adding a rate for a date that already has one ("Never overwrite historical rate").</summary>
    public void AddExchangeRate(DateOnly effectiveDate, decimal rate, Guid actorId)
    {
        if (rate <= 0)
        {
            throw new DomainException("CURRENCY_EXCHANGE_RATE_INVALID", "Exchange rate must be greater than zero.");
        }

        if (_exchangeRates.Any(r => r.EffectiveDate == effectiveDate))
        {
            throw new BusinessRuleViolationException(
                "CURRENCY_EXCHANGE_RATE_IMMUTABLE", $"An exchange rate for {effectiveDate:yyyy-MM-dd} already exists and cannot be overwritten.");
        }

        _exchangeRates.Add(new CurrencyExchangeRate(Id, effectiveDate, rate));
        MarkUpdated(actorId);
        RaiseDomainEvent(new CurrencyExchangeRateAdded(Id, effectiveDate, rate));
    }

    /// <summary>Most recent rate on or before the given date - the rate "frozen" for use on that date (sales-domain-knowledge.md: "Exchange Rate frozen after approval").</summary>
    public CurrencyExchangeRate? GetRateAsOf(DateOnly date) =>
        _exchangeRates.Where(r => r.EffectiveDate <= date).OrderByDescending(r => r.EffectiveDate).FirstOrDefault();
}

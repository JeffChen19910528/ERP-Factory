using ERP.Modules.Currency.Application.Currencies.Dtos;
using CurrencyEntity = global::ERP.Modules.Currency.Domain.Currencies.Currency;

namespace ERP.Modules.Currency.Application.Currencies.Mapping;

public static class CurrencyMapping
{
    public static CurrencyDto ToDto(this CurrencyEntity currency) => new(
        currency.Id,
        currency.Code,
        currency.Name,
        currency.Symbol,
        currency.DecimalPlaces,
        currency.Status.ToString(),
        currency.ExchangeRates
            .OrderByDescending(r => r.EffectiveDate)
            .Select(r => new CurrencyExchangeRateDto(r.Id, r.EffectiveDate, r.Rate))
            .ToArray());
}

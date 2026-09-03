namespace ERP.Modules.Currency.Application.Currencies.Dtos;

public sealed record CurrencyExchangeRateDto(Guid Id, DateOnly EffectiveDate, decimal Rate);

public sealed record CurrencyDto(
    Guid Id,
    string Code,
    string Name,
    string Symbol,
    int DecimalPlaces,
    string Status,
    IReadOnlyCollection<CurrencyExchangeRateDto> ExchangeRates);

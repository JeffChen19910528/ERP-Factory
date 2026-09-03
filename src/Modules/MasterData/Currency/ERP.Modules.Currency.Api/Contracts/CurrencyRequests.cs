namespace ERP.Modules.Currency.Api.Contracts;

public sealed record CreateCurrencyRequest(string Code, string Name, string Symbol, int DecimalPlaces);

public sealed record UpdateCurrencyRequest(string Name, string Symbol);

public sealed record AddExchangeRateRequest(DateOnly EffectiveDate, decimal Rate);

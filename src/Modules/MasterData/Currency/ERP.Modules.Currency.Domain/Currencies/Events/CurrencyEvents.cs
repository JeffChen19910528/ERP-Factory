using ERP.SharedKernel.Domain;

namespace ERP.Modules.Currency.Domain.Currencies.Events;

public sealed record CurrencyCreated(Guid CurrencyId, Guid TenantId, string Code, string Name) : DomainEvent;

public sealed record CurrencyUpdated(Guid CurrencyId) : DomainEvent;

public sealed record CurrencyActivated(Guid CurrencyId) : DomainEvent;

public sealed record CurrencyDeactivated(Guid CurrencyId) : DomainEvent;

public sealed record CurrencyArchived(Guid CurrencyId) : DomainEvent;

public sealed record CurrencyExchangeRateAdded(Guid CurrencyId, DateOnly EffectiveDate, decimal Rate) : DomainEvent;

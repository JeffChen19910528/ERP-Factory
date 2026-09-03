using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.CustomerPrices.Events;

public sealed record CustomerPriceCreated(Guid CustomerPriceId, Guid TenantId, Guid CompanyId, Guid CustomerId, Guid ProductId) : DomainEvent;

public sealed record CustomerPriceUpdated(Guid CustomerPriceId) : DomainEvent;

/// <summary>Consumed by ActivateCustomerPriceCommandHandler to know a RuleDefinition must now be
/// created/re-activated in the Rule Engine module for this record's Category/Priority/Conditions/Action -
/// see Sales/README.md's Customer Pricing section for the full rationale.</summary>
public sealed record CustomerPriceActivated(Guid CustomerPriceId, Guid CustomerId, Guid ProductId, int Priority) : DomainEvent;

public sealed record CustomerPriceDeactivated(Guid CustomerPriceId) : DomainEvent;

public sealed record CustomerPriceArchived(Guid CustomerPriceId) : DomainEvent;

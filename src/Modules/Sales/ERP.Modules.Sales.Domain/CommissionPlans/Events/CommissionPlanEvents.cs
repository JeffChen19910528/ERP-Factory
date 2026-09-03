using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.CommissionPlans.Events;

public sealed record CommissionPlanCreated(Guid CommissionPlanId, Guid TenantId, Guid CompanyId, string Code) : DomainEvent;

public sealed record CommissionPlanUpdated(Guid CommissionPlanId) : DomainEvent;

/// <summary>Consumed by ActivateCommissionPlanCommandHandler to know a RuleDefinition must now be
/// created (first activation of Version 1), created-as-a-new-version-and-updated (first activation of a
/// later Version), or merely re-activated - mirrors PromotionActivated exactly.</summary>
public sealed record CommissionPlanActivated(Guid CommissionPlanId, string Code, int Version, int Priority) : DomainEvent;

public sealed record CommissionPlanDeactivated(Guid CommissionPlanId) : DomainEvent;

public sealed record CommissionPlanExpired(Guid CommissionPlanId) : DomainEvent;

public sealed record CommissionPlanArchived(Guid CommissionPlanId) : DomainEvent;

public sealed record CommissionPlanNewVersionCreated(Guid CommissionPlanId, Guid NewVersionCommissionPlanId, string Code, int NewVersion) : DomainEvent;

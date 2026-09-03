using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.Promotions.Events;

public sealed record PromotionCreated(Guid PromotionId, Guid TenantId, Guid CompanyId, string Code) : DomainEvent;

public sealed record PromotionUpdated(Guid PromotionId) : DomainEvent;

/// <summary>Consumed by ActivatePromotionCommandHandler to know a RuleDefinition must now be created (first
/// activation of Version 1), created-as-a-new-version-and-updated (first activation of a later Version), or
/// merely re-activated (a Deactivated record being Activated again) in the Rule Engine module - see
/// Sales/README.md's Promotion section for the full rationale.</summary>
public sealed record PromotionActivated(Guid PromotionId, string Code, int Version, int Priority) : DomainEvent;

public sealed record PromotionDeactivated(Guid PromotionId) : DomainEvent;

public sealed record PromotionExpired(Guid PromotionId) : DomainEvent;

public sealed record PromotionArchived(Guid PromotionId) : DomainEvent;

/// <summary>Raised on the *source* Promotion when CreateNewVersion() produces its successor Draft -
/// mirrors RuleDefinitionNewVersionCreated's own shape.</summary>
public sealed record PromotionNewVersionCreated(Guid PromotionId, Guid NewVersionPromotionId, string Code, int NewVersion) : DomainEvent;

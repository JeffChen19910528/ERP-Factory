using ERP.SharedKernel.Domain;

namespace ERP.Modules.RuleEngine.Domain.RuleDefinitions.Events;

public sealed record RuleDefinitionCreated(Guid RuleDefinitionId, Guid TenantId, string Code, int Version, string Category) : DomainEvent;

public sealed record RuleDefinitionUpdated(Guid RuleDefinitionId) : DomainEvent;

public sealed record RuleDefinitionActivated(Guid RuleDefinitionId) : DomainEvent;

public sealed record RuleDefinitionDeactivated(Guid RuleDefinitionId) : DomainEvent;

public sealed record RuleDefinitionArchived(Guid RuleDefinitionId) : DomainEvent;

public sealed record RuleDefinitionNewVersionCreated(Guid RuleDefinitionId, Guid NewRuleDefinitionId, string Code, int NewVersion) : DomainEvent;

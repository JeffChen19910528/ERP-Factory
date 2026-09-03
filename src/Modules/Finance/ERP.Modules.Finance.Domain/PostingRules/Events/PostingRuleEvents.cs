using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.PostingRules.Events;

public sealed record PostingRuleCreated(Guid PostingRuleId, Guid TenantId, Guid CompanyId, string EventType, string? Direction) : DomainEvent;

public sealed record PostingRuleUpdated(Guid PostingRuleId) : DomainEvent;

public sealed record PostingRuleDeactivated(Guid PostingRuleId) : DomainEvent;

using ERP.SharedKernel.Domain;

namespace ERP.Modules.Identity.Domain.Tenants.Events;

public sealed record TenantCreated(Guid TenantId, string Code, string Name) : DomainEvent;

public sealed record TenantSuspended(Guid TenantId) : DomainEvent;

public sealed record TenantActivated(Guid TenantId) : DomainEvent;

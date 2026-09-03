using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Batches.Events;

public sealed record BatchCreated(Guid BatchId, Guid TenantId, Guid CompanyId, Guid ProductId, string BatchNumber) : DomainEvent;

public sealed record BatchQuarantined(Guid BatchId) : DomainEvent;

public sealed record BatchReleased(Guid BatchId) : DomainEvent;

public sealed record BatchRecalled(Guid BatchId, Guid TenantId, Guid ProductId, string BatchNumber) : DomainEvent;

public sealed record BatchExpired(Guid BatchId) : DomainEvent;

public sealed record BatchClosed(Guid BatchId) : DomainEvent;

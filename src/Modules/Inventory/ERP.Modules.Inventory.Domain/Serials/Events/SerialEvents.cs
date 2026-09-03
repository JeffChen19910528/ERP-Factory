using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Serials.Events;

public sealed record SerialCreated(Guid SerialId, Guid TenantId, Guid CompanyId, Guid ProductId, string SerialNumber) : DomainEvent;

public sealed record SerialQuarantined(Guid SerialId) : DomainEvent;

public sealed record SerialReleased(Guid SerialId) : DomainEvent;

public sealed record SerialRecalled(Guid SerialId, Guid TenantId, Guid ProductId, string SerialNumber) : DomainEvent;

public sealed record SerialExpired(Guid SerialId) : DomainEvent;

public sealed record SerialClosed(Guid SerialId) : DomainEvent;

using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Lots.Events;

public sealed record LotCreated(Guid LotId, Guid TenantId, Guid CompanyId, Guid ProductId, string LotNumber) : DomainEvent;

public sealed record LotQuarantined(Guid LotId) : DomainEvent;

public sealed record LotReleased(Guid LotId) : DomainEvent;

public sealed record LotRecalled(Guid LotId, Guid TenantId, Guid ProductId, string LotNumber) : DomainEvent;

public sealed record LotExpired(Guid LotId) : DomainEvent;

public sealed record LotClosed(Guid LotId) : DomainEvent;

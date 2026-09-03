using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.Rfqs.Events;

public sealed record RfqCreated(Guid RfqId, Guid TenantId, Guid CompanyId, string Code, Guid? PreviousRfqId) : DomainEvent;

public sealed record RfqRevisionCreated(Guid RfqId, Guid PreviousRfqId, string Code) : DomainEvent;

public sealed record RfqSupplierInvited(Guid RfqId, Guid SupplierId) : DomainEvent;

public sealed record RfqSupplierRemoved(Guid RfqId, Guid SupplierId) : DomainEvent;

public sealed record RfqSent(Guid RfqId, Guid TenantId, string Code, IReadOnlyCollection<Guid> SupplierIds) : DomainEvent;

public sealed record RfqClosed(Guid RfqId) : DomainEvent;

public sealed record RfqExpired(Guid RfqId) : DomainEvent;

public sealed record RfqCancelled(Guid RfqId) : DomainEvent;

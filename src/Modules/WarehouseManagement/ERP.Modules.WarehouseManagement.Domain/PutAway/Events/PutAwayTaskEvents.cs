using ERP.SharedKernel.Domain;

namespace ERP.Modules.WarehouseManagement.Domain.PutAway.Events;

public sealed record PutAwayTaskCreated(Guid PutAwayTaskId, Guid TenantId, Guid CompanyId, Guid WarehouseTaskId, Guid SuggestedBinId) : DomainEvent;

public sealed record PutAwayBinConfirmed(Guid PutAwayTaskId, Guid ConfirmedBinId) : DomainEvent;

public sealed record PutAwayItemConfirmed(Guid PutAwayTaskId) : DomainEvent;

public sealed record PutAwayExceptionFlagged(Guid PutAwayTaskId, string Reason) : DomainEvent;

public sealed record PutAwayExceptionResolved(Guid PutAwayTaskId) : DomainEvent;

public sealed record PutAwayTaskConfirmed(Guid PutAwayTaskId) : DomainEvent;

public sealed record PutAwayTaskCompleted(Guid PutAwayTaskId) : DomainEvent;

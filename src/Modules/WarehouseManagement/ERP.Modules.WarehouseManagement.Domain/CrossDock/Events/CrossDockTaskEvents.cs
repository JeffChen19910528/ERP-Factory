using ERP.SharedKernel.Domain;

namespace ERP.Modules.WarehouseManagement.Domain.CrossDock.Events;

public sealed record CrossDockTaskCreated(
    Guid CrossDockTaskId, Guid TenantId, Guid CompanyId, Guid WarehouseTaskId, Guid SourceBinId, Guid DestinationBinId) : DomainEvent;

public sealed record CrossDockSourceBinConfirmed(Guid CrossDockTaskId) : DomainEvent;

public sealed record CrossDockItemConfirmed(Guid CrossDockTaskId) : DomainEvent;

public sealed record CrossDockDestinationBinConfirmed(Guid CrossDockTaskId) : DomainEvent;

public sealed record CrossDockExceptionFlagged(Guid CrossDockTaskId, string Reason) : DomainEvent;

public sealed record CrossDockExceptionResolved(Guid CrossDockTaskId) : DomainEvent;

public sealed record CrossDockTaskConfirmed(Guid CrossDockTaskId) : DomainEvent;

public sealed record CrossDockTaskCompleted(Guid CrossDockTaskId) : DomainEvent;

public sealed record CrossDockTaskCancelled(Guid CrossDockTaskId) : DomainEvent;

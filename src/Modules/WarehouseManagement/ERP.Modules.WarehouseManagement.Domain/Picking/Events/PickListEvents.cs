using ERP.SharedKernel.Domain;

namespace ERP.Modules.WarehouseManagement.Domain.Picking.Events;

public sealed record PickListCreated(Guid PickListId, Guid TenantId, Guid CompanyId, Guid ShipmentId, Guid WarehouseId) : DomainEvent;

public sealed record PickListStarted(Guid PickListId) : DomainEvent;

public sealed record PickListLineConfirmed(Guid PickListId, Guid PickListLineId, decimal PickedQuantity, string LineStatus) : DomainEvent;

public sealed record PickListLineExceptionFlagged(Guid PickListId, Guid PickListLineId, string Reason) : DomainEvent;

public sealed record PickListLineExceptionResolved(Guid PickListId, Guid PickListLineId) : DomainEvent;

public sealed record PickListLineShortPicked(Guid PickListId, Guid PickListLineId, string Reason) : DomainEvent;

public sealed record PickListCompleted(Guid PickListId, Guid ShipmentId) : DomainEvent;

public sealed record PickListCancelled(Guid PickListId) : DomainEvent;

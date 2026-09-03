using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Reservations.Events;

public sealed record InventoryReservationCreated(Guid InventoryReservationId, Guid TenantId, Guid CompanyId, string SourceModule, string SourceEntityId) : DomainEvent;

public sealed record InventoryReservationCompleted(Guid InventoryReservationId, string SourceModule, string SourceEntityId) : DomainEvent;

public sealed record InventoryReservationPartiallyReserved(Guid InventoryReservationId, string SourceModule, string SourceEntityId) : DomainEvent;

public sealed record InventoryReservationReleased(Guid InventoryReservationId, string SourceModule, string SourceEntityId, string? Reason) : DomainEvent;

public sealed record InventoryReservationCancelled(Guid InventoryReservationId, string SourceModule, string SourceEntityId, string? Reason) : DomainEvent;

public sealed record InventoryReservationExpired(Guid InventoryReservationId, string SourceModule, string SourceEntityId) : DomainEvent;

public sealed record InventoryReservationFulfilled(Guid InventoryReservationId, string SourceModule, string SourceEntityId) : DomainEvent;

using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.Shipments.Events;

public sealed record ShipmentCreated(Guid ShipmentId, Guid TenantId, Guid CompanyId, string Code, Guid SalesOrderId) : DomainEvent;

public sealed record ShipmentPickListGenerated(Guid ShipmentId) : DomainEvent;

public sealed record ShipmentPickingConfirmed(Guid ShipmentId) : DomainEvent;

public sealed record ShipmentPackingConfirmed(Guid ShipmentId) : DomainEvent;

public sealed record ShipmentShipped(Guid ShipmentId, Guid SalesOrderId, string? TrackingNumber) : DomainEvent;

public sealed record ShipmentDeliveryConfirmed(Guid ShipmentId) : DomainEvent;

public sealed record ShipmentCancelled(Guid ShipmentId, string? Reason) : DomainEvent;

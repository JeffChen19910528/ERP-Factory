using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesOrders.Events;

public sealed record SalesOrderCreated(Guid SalesOrderId, Guid TenantId, Guid CompanyId, string Code, Guid CustomerId, decimal TotalAmount) : DomainEvent;

public sealed record SalesOrderSubmitted(Guid SalesOrderId) : DomainEvent;

/// <summary>
/// Consumed by SalesOrderApprovedReservationHandler to start the reservation choreography documented
/// in docs/knowledge/sales/sales-domain-knowledge.md ("SalesOrderApproved -> InventoryReserveRequested
/// -> InventoryReserved -> SalesOrderReadyForShipment") - that handler publishes the shared
/// InventoryReservationRequested contract towards the Inventory module.
/// </summary>
public sealed record SalesOrderApproved(Guid SalesOrderId, decimal TotalAmount) : DomainEvent;

public sealed record SalesOrderRejected(Guid SalesOrderId, string Reason) : DomainEvent;

public sealed record SalesOrderRecalled(Guid SalesOrderId) : DomainEvent;

public sealed record SalesOrderCancelled(Guid SalesOrderId) : DomainEvent;

public sealed record SalesOrderClosed(Guid SalesOrderId) : DomainEvent;

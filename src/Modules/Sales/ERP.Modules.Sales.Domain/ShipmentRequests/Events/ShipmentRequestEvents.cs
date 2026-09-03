using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.ShipmentRequests.Events;

public sealed record ShipmentRequested(Guid ShipmentRequestId, Guid TenantId, Guid CompanyId, string Code, Guid SalesOrderId) : DomainEvent;

public sealed record ShipmentRequestConfirmed(Guid ShipmentRequestId) : DomainEvent;

public sealed record ShipmentRequestCancelled(Guid ShipmentRequestId) : DomainEvent;

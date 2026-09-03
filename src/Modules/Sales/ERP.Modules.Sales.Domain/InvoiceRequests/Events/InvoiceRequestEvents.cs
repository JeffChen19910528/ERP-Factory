using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.InvoiceRequests.Events;

public sealed record InvoiceRequestCreated(Guid InvoiceRequestId, Guid TenantId, Guid CompanyId, string Code, Guid SalesOrderId, Guid ShipmentId) : DomainEvent;

public sealed record InvoiceRequestSubmitted(Guid InvoiceRequestId) : DomainEvent;

public sealed record InvoiceRequestApproved(Guid InvoiceRequestId, decimal RequestedAmount) : DomainEvent;

public sealed record InvoiceRequestRejected(Guid InvoiceRequestId, string Reason) : DomainEvent;

public sealed record InvoiceRequestCancelled(Guid InvoiceRequestId) : DomainEvent;

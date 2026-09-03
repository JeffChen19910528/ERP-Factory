using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesReturns.Events;

public sealed record SalesReturnCreated(Guid SalesReturnId, Guid TenantId, Guid CompanyId, string Code, Guid SalesOrderId) : DomainEvent;

public sealed record SalesReturnSubmitted(Guid SalesReturnId) : DomainEvent;

public sealed record SalesReturnApproved(Guid SalesReturnId, decimal TotalAmount) : DomainEvent;

public sealed record SalesReturnRejected(Guid SalesReturnId, string Reason) : DomainEvent;

public sealed record SalesReturnCancelled(Guid SalesReturnId) : DomainEvent;

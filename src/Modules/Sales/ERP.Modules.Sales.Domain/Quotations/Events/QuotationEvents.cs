using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.Quotations.Events;

public sealed record QuotationCreated(Guid QuotationId, Guid TenantId, Guid CompanyId, string Code, Guid CustomerId) : DomainEvent;

public sealed record QuotationSubmitted(Guid QuotationId) : DomainEvent;

public sealed record QuotationApproved(Guid QuotationId) : DomainEvent;

public sealed record QuotationRejected(Guid QuotationId, string Reason) : DomainEvent;

public sealed record QuotationConverted(Guid QuotationId, Guid SalesOrderId) : DomainEvent;

public sealed record QuotationCancelled(Guid QuotationId) : DomainEvent;

public sealed record QuotationExpired(Guid QuotationId) : DomainEvent;

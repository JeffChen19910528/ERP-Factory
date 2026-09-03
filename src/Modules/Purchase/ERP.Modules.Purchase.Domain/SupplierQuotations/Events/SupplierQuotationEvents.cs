using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.SupplierQuotations.Events;

public sealed record SupplierQuotationCreated(Guid SupplierQuotationId, Guid TenantId, Guid CompanyId, string Code, Guid RfqId, Guid SupplierId, Guid? PreviousSupplierQuotationId) : DomainEvent;

public sealed record SupplierQuotationRevisionCreated(Guid SupplierQuotationId, Guid PreviousSupplierQuotationId, string Code) : DomainEvent;

public sealed record SupplierQuotationSubmitted(Guid SupplierQuotationId) : DomainEvent;

public sealed record SupplierQuotationAccepted(Guid SupplierQuotationId, Guid TenantId, Guid SupplierId) : DomainEvent;

public sealed record SupplierQuotationRejected(Guid SupplierQuotationId, Guid TenantId, Guid SupplierId, string Reason) : DomainEvent;

public sealed record SupplierQuotationExpired(Guid SupplierQuotationId) : DomainEvent;

public sealed record SupplierQuotationCancelled(Guid SupplierQuotationId) : DomainEvent;

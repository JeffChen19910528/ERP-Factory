using ERP.SharedKernel.Domain;

namespace ERP.Modules.Supplier.Domain.Suppliers.Events;

public sealed record SupplierCreated(Guid SupplierId, Guid TenantId, Guid CompanyId, string Code, string Name) : DomainEvent;

public sealed record SupplierUpdated(Guid SupplierId) : DomainEvent;

public sealed record SupplierActivated(Guid SupplierId) : DomainEvent;

public sealed record SupplierBlocked(Guid SupplierId, string Reason) : DomainEvent;

public sealed record SupplierUnblocked(Guid SupplierId) : DomainEvent;

public sealed record SupplierDeactivated(Guid SupplierId) : DomainEvent;

public sealed record SupplierArchived(Guid SupplierId) : DomainEvent;

public sealed record SupplierPaymentTermChanged(Guid SupplierId, int PaymentTermDays) : DomainEvent;

public sealed record SupplierRatingChanged(Guid SupplierId, SupplierRating NewRating) : DomainEvent;

using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.PurchaseOrders.Events;

public sealed record PurchaseOrderCreated(Guid PurchaseOrderId, Guid TenantId, Guid CompanyId, string Code, Guid? SourceSupplierQuotationId, Guid SupplierId, Guid? PreviousPurchaseOrderId) : DomainEvent;

public sealed record PurchaseOrderRevisionCreated(Guid PurchaseOrderId, Guid PreviousPurchaseOrderId, string Code) : DomainEvent;

public sealed record PurchaseOrderSubmitted(Guid PurchaseOrderId) : DomainEvent;

public sealed record PurchaseOrderApproved(Guid PurchaseOrderId, Guid TenantId, string BuyerName) : DomainEvent;

public sealed record PurchaseOrderRejected(Guid PurchaseOrderId, Guid TenantId, string BuyerName, string Reason) : DomainEvent;

public sealed record PurchaseOrderCancelled(Guid PurchaseOrderId) : DomainEvent;

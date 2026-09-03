using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.PurchaseReturns.Events;

public sealed record PurchaseReturnCreated(Guid PurchaseReturnId, Guid TenantId, Guid CompanyId, string Code, Guid GoodsReceiptId) : DomainEvent;

public sealed record PurchaseReturnSubmitted(Guid PurchaseReturnId) : DomainEvent;

public sealed record PurchaseReturnApproved(Guid PurchaseReturnId) : DomainEvent;

public sealed record PurchaseReturnReturned(Guid PurchaseReturnId, Guid TenantId, Guid SupplierId) : DomainEvent;

public sealed record PurchaseReturnCancelled(Guid PurchaseReturnId, Guid TenantId) : DomainEvent;

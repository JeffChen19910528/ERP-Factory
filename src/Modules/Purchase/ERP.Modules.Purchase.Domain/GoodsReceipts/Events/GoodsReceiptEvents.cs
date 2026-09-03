using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.GoodsReceipts.Events;

public sealed record GoodsReceiptCreated(Guid GoodsReceiptId, Guid TenantId, Guid CompanyId, string Code, Guid PurchaseOrderId) : DomainEvent;

public sealed record GoodsReceiptSubmitted(Guid GoodsReceiptId) : DomainEvent;

public sealed record GoodsReceiptReceived(Guid GoodsReceiptId, Guid TenantId, string ReceiverName) : DomainEvent;

public sealed record GoodsReceiptCancelled(Guid GoodsReceiptId, Guid TenantId, string ReceiverName) : DomainEvent;

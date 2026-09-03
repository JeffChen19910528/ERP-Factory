using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.StockTransfers.Events;

public sealed record StockTransferCreated(Guid StockTransferId, Guid TenantId, Guid CompanyId, string Code) : DomainEvent;

public sealed record StockTransferSubmitted(Guid StockTransferId) : DomainEvent;

public sealed record StockTransferApproved(Guid StockTransferId) : DomainEvent;

public sealed record StockTransferCompleted(Guid StockTransferId, Guid TenantId, Guid RequestedBy) : DomainEvent;

public sealed record StockTransferCancelled(Guid StockTransferId, Guid TenantId, Guid RequestedBy) : DomainEvent;

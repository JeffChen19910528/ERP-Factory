using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.StockAdjustments.Events;

public sealed record StockAdjustmentCreated(Guid StockAdjustmentId, Guid TenantId, Guid CompanyId, string Code) : DomainEvent;

public sealed record StockAdjustmentSubmitted(Guid StockAdjustmentId) : DomainEvent;

public sealed record StockAdjustmentApproved(Guid StockAdjustmentId) : DomainEvent;

public sealed record StockAdjustmentCompleted(Guid StockAdjustmentId, Guid TenantId, Guid RequestedBy) : DomainEvent;

public sealed record StockAdjustmentCancelled(Guid StockAdjustmentId, Guid TenantId, Guid RequestedBy) : DomainEvent;

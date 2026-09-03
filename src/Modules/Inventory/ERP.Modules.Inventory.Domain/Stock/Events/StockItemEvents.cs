using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Stock.Events;

public sealed record StockReceived(Guid StockItemId, Guid ProductId, Guid WarehouseId, decimal Quantity) : DomainEvent;

public sealed record StockReserved(Guid StockItemId, Guid ProductId, Guid WarehouseId, decimal Quantity) : DomainEvent;

public sealed record StockReservationReleased(Guid StockItemId, Guid ProductId, Guid WarehouseId, decimal Quantity) : DomainEvent;

public sealed record StockIssued(Guid StockItemId, Guid ProductId, Guid WarehouseId, decimal Quantity) : DomainEvent;

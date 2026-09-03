using ERP.Modules.Inventory.Domain.Stock.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Stock;

/// <summary>
/// Aggregate Root - one on-hand stock record for a Product at a Warehouse, optionally scoped to a
/// specific Lot/Batch (a distinct row per Lot/Batch so FIFO/FEFO allocation can pick between them).
/// This is intentionally the minimal stock ledger this feature needs to make reservation real - not a
/// full Goods Receipt/Transfer/Adjustment module (those remain out of scope; see the module README).
///
/// "Reservation shall decrease Available Quantity. Reservation shall NOT decrease On-Hand Quantity" -
/// enforced structurally: `OnHandQuantity` only ever changes via `Receive`/`AdjustOnHand`;
/// `ReservedQuantity` only ever changes via `Reserve`/`Release`; `AvailableQuantity` is always the
/// computed difference, never stored, so the two can never drift apart.
/// </summary>
public sealed class StockItem : CompanyOwnedAggregateRoot<Guid>
{
    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    /// <summary>Null means this lot never expires - FEFO allocation only applies among lots that do.</summary>
    public DateOnly? ExpirationDate { get; private set; }

    public DateOnly ReceivedDate { get; private set; }

    public decimal OnHandQuantity { get; private set; }

    public decimal ReservedQuantity { get; private set; }

    public decimal AvailableQuantity => OnHandQuantity - ReservedQuantity;

    private StockItem()
    {
    }

    private StockItem(
        Guid id, Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, string? lotNumber, string? batchNumber,
        DateOnly? expirationDate, DateOnly receivedDate, decimal onHandQuantity, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        WarehouseId = warehouseId;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        ExpirationDate = expirationDate;
        ReceivedDate = receivedDate;
        OnHandQuantity = onHandQuantity;
        ReservedQuantity = 0m;
        MarkCreated(createdBy);
    }

    /// <summary>Minimal "receive stock" entry point so reservation has something real to allocate
    /// against - a placeholder for the real Goods Receipt workflow a future Purchase/Manufacturing
    /// integration would drive (out of scope for this feature - see the module README).</summary>
    public static StockItem Receive(
        Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, string? lotNumber, string? batchNumber,
        DateOnly? expirationDate, DateOnly receivedDate, decimal quantity, Guid createdBy)
    {
        if (quantity <= 0)
        {
            throw new DomainException("STOCK_QUANTITY_INVALID", "Received quantity must be greater than zero.");
        }

        var stockItem = new StockItem(
            Guid.NewGuid(), tenantId, companyId, productId, warehouseId, lotNumber, batchNumber, expirationDate,
            receivedDate, quantity, createdBy);

        stockItem.RaiseDomainEvent(new StockReceived(stockItem.Id, productId, warehouseId, quantity));
        return stockItem;
    }

    /// <summary>Increases OnHandQuantity on an existing lot record (e.g. a further receipt against the
    /// same Lot/Batch) - kept separate from Receive so the "new lot vs. same lot" decision is explicit
    /// at the call site (Application layer), not inferred here.</summary>
    public void AdjustOnHand(decimal delta, Guid actorId)
    {
        var newOnHand = OnHandQuantity + delta;
        if (newOnHand < ReservedQuantity)
        {
            throw new BusinessRuleViolationException(
                "STOCK_ADJUSTMENT_BELOW_RESERVED", "On-hand quantity cannot drop below the quantity already reserved.");
        }

        OnHandQuantity = newOnHand;
        MarkUpdated(actorId);
    }

    /// <summary>Decreases AvailableQuantity by increasing ReservedQuantity - OnHandQuantity is
    /// untouched, per this feature's explicit rule.</summary>
    public void Reserve(decimal quantity, Guid actorId)
    {
        if (quantity <= 0)
        {
            throw new DomainException("RESERVATION_QUANTITY_INVALID", "Reservation quantity must be greater than zero.");
        }

        if (quantity > AvailableQuantity)
        {
            throw new BusinessRuleViolationException(
                "INSUFFICIENT_AVAILABLE_QUANTITY", $"Only {AvailableQuantity} of Product '{ProductId}' is available at this lot/warehouse; {quantity} was requested.");
        }

        ReservedQuantity += quantity;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockReserved(Id, ProductId, WarehouseId, quantity));
    }

    /// <summary>Reversible rollback of a prior Reserve - restores AvailableQuantity. Never allowed to
    /// take ReservedQuantity negative (a defensive guard against double-release).</summary>
    public void ReleaseReservation(decimal quantity, Guid actorId)
    {
        if (quantity <= 0)
        {
            throw new DomainException("RESERVATION_QUANTITY_INVALID", "Release quantity must be greater than zero.");
        }

        if (quantity > ReservedQuantity)
        {
            throw new BusinessRuleViolationException(
                "RESERVATION_RELEASE_EXCEEDS_RESERVED", $"Cannot release {quantity} - only {ReservedQuantity} is currently reserved at this lot/warehouse.");
        }

        ReservedQuantity -= quantity;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockReservationReleased(Id, ProductId, WarehouseId, quantity));
    }

    /// <summary>The physical movement a Shipment triggers - "Shipment shall decrease On-Hand Quantity.
    /// Shipment shall consume Reserved Quantity." Unlike Reserve/ReleaseReservation (which only ever
    /// move quantity between Available and Reserved, both derived from OnHand), Issue is the one
    /// operation that permanently removes stock: both OnHandQuantity and ReservedQuantity decrease
    /// together, by the same amount, so AvailableQuantity (OnHand - Reserved) is unaffected - the stock
    /// simply leaves the warehouse instead of becoming available again.</summary>
    public void Issue(decimal quantity, Guid actorId)
    {
        if (quantity <= 0)
        {
            throw new DomainException("STOCK_ISSUE_QUANTITY_INVALID", "Issue quantity must be greater than zero.");
        }

        if (quantity > ReservedQuantity)
        {
            throw new BusinessRuleViolationException(
                "STOCK_ISSUE_EXCEEDS_RESERVED", $"Cannot issue {quantity} - only {ReservedQuantity} is currently reserved at this lot/warehouse.");
        }

        OnHandQuantity -= quantity;
        ReservedQuantity -= quantity;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockIssued(Id, ProductId, WarehouseId, quantity));
    }
}

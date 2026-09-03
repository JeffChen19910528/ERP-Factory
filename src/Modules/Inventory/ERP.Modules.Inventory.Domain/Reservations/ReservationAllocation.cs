using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Reservations;

/// <summary>Child entity - one actual allocation against a specific StockItem lot/warehouse, satisfying
/// (fully or partially) one ReservationRequestLine. `SerialNumbers` covers the "Serial Number"
/// integration requirement for serialized products; stored as a simple string list (no separate
/// SerialNumber module/aggregate exists to reference).</summary>
public sealed class ReservationAllocation : Entity<Guid>
{
    private readonly List<string> _serialNumbers = [];

    public Guid InventoryReservationId { get; private set; }

    public int LineNumber { get; private set; }

    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public Guid StockItemId { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    public decimal Quantity { get; private set; }

    public bool IsReleased { get; private set; }

    /// <summary>How much of this allocation a Shipment has actually issued from stock (permanently,
    /// via StockItem.Issue) - distinct from IsReleased, which means "given back to available stock
    /// unshipped". An allocation can be partially fulfilled (one shipment covers part of it) before a
    /// later CompleteFulfillment call releases whatever remains unfulfilled.</summary>
    public decimal FulfilledQuantity { get; private set; }

    public decimal RemainingToFulfill => Quantity - FulfilledQuantity;

    public bool IsFulfilled => !IsReleased && RemainingToFulfill <= 0;

    public IReadOnlyCollection<string> SerialNumbers => _serialNumbers.AsReadOnly();

    private ReservationAllocation()
    {
    }

    internal ReservationAllocation(
        Guid inventoryReservationId, int lineNumber, Guid productId, Guid warehouseId, Guid stockItemId,
        string? lotNumber, string? batchNumber, decimal quantity, IEnumerable<string>? serialNumbers)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("RESERVATION_ALLOCATION_QUANTITY_INVALID", "Allocation quantity must be greater than zero.");
        }

        InventoryReservationId = inventoryReservationId;
        LineNumber = lineNumber;
        ProductId = productId;
        WarehouseId = warehouseId;
        StockItemId = stockItemId;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        Quantity = quantity;
        IsReleased = false;

        if (serialNumbers is not null)
        {
            _serialNumbers.AddRange(serialNumbers);
        }
    }

    internal void MarkReleased() => IsReleased = true;

    internal void RecordFulfillment(decimal quantity)
    {
        if (quantity <= 0 || quantity > RemainingToFulfill)
        {
            throw new DomainException("RESERVATION_FULFILLMENT_INVALID", "Fulfillment quantity must be positive and cannot exceed the allocation's remaining-to-fulfill quantity.");
        }

        FulfilledQuantity += quantity;
    }
}

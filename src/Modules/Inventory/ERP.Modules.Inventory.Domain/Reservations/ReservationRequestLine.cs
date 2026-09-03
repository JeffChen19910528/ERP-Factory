using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Reservations;

/// <summary>Child entity - what the requester asked for on one line (before allocation). A single
/// RequestLine may be satisfied by multiple ReservationAllocation rows (split across lots/warehouses -
/// "Multiple Warehouse Reservation").</summary>
public sealed class ReservationRequestLine : Entity<Guid>
{
    public Guid InventoryReservationId { get; private set; }

    public int LineNumber { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal RequestedQuantity { get; private set; }

    public Guid? RequestedWarehouseId { get; private set; }

    public decimal AllocatedQuantity { get; private set; }

    public decimal RemainingQuantity => RequestedQuantity - AllocatedQuantity;

    private ReservationRequestLine()
    {
    }

    internal ReservationRequestLine(Guid inventoryReservationId, int lineNumber, Guid productId, decimal requestedQuantity, Guid? requestedWarehouseId)
        : base(Guid.NewGuid())
    {
        if (requestedQuantity <= 0)
        {
            throw new DomainException("RESERVATION_LINE_QUANTITY_INVALID", "Requested quantity must be greater than zero.");
        }

        InventoryReservationId = inventoryReservationId;
        LineNumber = lineNumber;
        ProductId = productId;
        RequestedQuantity = requestedQuantity;
        RequestedWarehouseId = requestedWarehouseId;
        AllocatedQuantity = 0m;
    }

    internal void RecordAllocation(decimal quantity)
    {
        if (quantity <= 0 || quantity > RemainingQuantity)
        {
            throw new DomainException("RESERVATION_ALLOCATION_INVALID", "Allocation quantity must be positive and cannot exceed the line's remaining quantity.");
        }

        AllocatedQuantity += quantity;
    }

    internal void RecordRelease(decimal quantity)
    {
        AllocatedQuantity -= quantity;
        if (AllocatedQuantity < 0)
        {
            AllocatedQuantity = 0;
        }
    }
}

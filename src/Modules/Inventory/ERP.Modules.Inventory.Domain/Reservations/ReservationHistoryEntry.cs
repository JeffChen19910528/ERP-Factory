using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Reservations;

/// <summary>Child entity - immutable, append-only audit record. Stores exactly what this feature's
/// Audit requirement calls for: Operator, Warehouse, Lot, Serial, Quantity, Timestamp, Reason.</summary>
public sealed class ReservationHistoryEntry : Entity<Guid>
{
    public Guid InventoryReservationId { get; private set; }

    public ReservationHistoryAction Action { get; private set; }

    public Guid OperatorId { get; private set; }

    public Guid? WarehouseId { get; private set; }

    public string? LotNumber { get; private set; }

    public string? SerialNumber { get; private set; }

    public decimal? Quantity { get; private set; }

    public string? Reason { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    private ReservationHistoryEntry()
    {
    }

    internal ReservationHistoryEntry(
        Guid inventoryReservationId, ReservationHistoryAction action, Guid operatorId, Guid? warehouseId,
        string? lotNumber, string? serialNumber, decimal? quantity, string? reason)
        : base(Guid.NewGuid())
    {
        InventoryReservationId = inventoryReservationId;
        Action = action;
        OperatorId = operatorId;
        WarehouseId = warehouseId;
        LotNumber = lotNumber;
        SerialNumber = serialNumber;
        Quantity = quantity;
        Reason = reason;
        OccurredAt = DateTimeOffset.UtcNow;
    }
}

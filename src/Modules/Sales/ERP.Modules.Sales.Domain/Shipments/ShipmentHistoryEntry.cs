using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.Shipments;

/// <summary>Child entity - immutable, append-only audit record. Stores exactly what this feature's
/// Audit requirement calls for: Operator, Warehouse, Carrier, Tracking Number, Shipment Status,
/// Timestamp, Reason.</summary>
public sealed class ShipmentHistoryEntry : Entity<Guid>
{
    public Guid ShipmentId { get; private set; }

    public ShipmentHistoryAction Action { get; private set; }

    public Guid OperatorId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public string? CarrierName { get; private set; }

    public string? TrackingNumber { get; private set; }

    public ShipmentStatus Status { get; private set; }

    public string? Reason { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    private ShipmentHistoryEntry()
    {
    }

    internal ShipmentHistoryEntry(
        Guid shipmentId, ShipmentHistoryAction action, Guid operatorId, Guid warehouseId, string? carrierName,
        string? trackingNumber, ShipmentStatus status, string? reason)
        : base(Guid.NewGuid())
    {
        ShipmentId = shipmentId;
        Action = action;
        OperatorId = operatorId;
        WarehouseId = warehouseId;
        CarrierName = carrierName;
        TrackingNumber = trackingNumber;
        Status = status;
        Reason = reason;
        OccurredAt = DateTimeOffset.UtcNow;
    }
}

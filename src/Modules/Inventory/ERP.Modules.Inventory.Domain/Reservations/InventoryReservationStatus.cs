namespace ERP.Modules.Inventory.Domain.Reservations;

/// <summary>Never a boolean flag (docs/standards/database-standard.md).</summary>
public enum InventoryReservationStatus
{
    Requested = 0,
    PartiallyReserved = 1,
    Reserved = 2,
    Released = 3,
    Cancelled = 4,
    Expired = 5,

    /// <summary>Every allocation has either been fulfilled by a shipment (StockItem.Issue) or released
    /// back to available stock ("Shipment shall automatically release remaining reservation when
    /// shipment is completed") - set by InventoryReservation.CompleteFulfillment.</summary>
    Fulfilled = 6
}

namespace ERP.Modules.Inventory.Domain.Reservations;

public enum ReservationHistoryAction
{
    Requested = 0,
    Allocated = 1,
    PartiallyAllocated = 2,
    Released = 3,
    Cancelled = 4,
    Expired = 5,
    RolledBack = 6,
    Fulfilled = 7
}

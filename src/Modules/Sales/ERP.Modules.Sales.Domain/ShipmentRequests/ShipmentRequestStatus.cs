namespace ERP.Modules.Sales.Domain.ShipmentRequests;

/// <summary>
/// Sales owns the *request*; Inventory owns the actual reservation/pick/pack/physical movement
/// (docs/specifications/blueprints/SalesBlueprint.md: "Inventory owns Reservation"). Since the
/// Inventory module does not exist yet (Phase 5+), this lifecycle stops at Confirmed - it does not
/// track Picking/Packed/Shipped states, which belong to Inventory's own Shipment execution.
/// </summary>
public enum ShipmentRequestStatus
{
    Draft = 0,
    Requested = 1,
    Confirmed = 2,
    Cancelled = 3
}

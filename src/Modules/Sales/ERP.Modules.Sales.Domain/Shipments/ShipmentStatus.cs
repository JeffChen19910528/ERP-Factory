namespace ERP.Modules.Sales.Domain.Shipments;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Draft -> Picking -> Packing ->
/// ReadyToShip -> Shipped -> Delivered is the happy path; Cancelled is reachable from every
/// pre-Shipped status ("Draft Can Cancel... Shipped Cannot Cancel" per sales-domain-knowledge.md's
/// Cancellation Strategy, applied here at the Shipment level rather than the SalesOrder level).</summary>
public enum ShipmentStatus
{
    Draft = 0,
    Picking = 1,
    Packing = 2,
    ReadyToShip = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6
}

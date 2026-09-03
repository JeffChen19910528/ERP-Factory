namespace ERP.Modules.Sales.Domain.Shipments;

public enum ShipmentHistoryAction
{
    Created = 0,
    PickListGenerated = 1,
    PickingConfirmed = 2,
    PackingConfirmed = 3,
    Shipped = 4,
    DeliveryConfirmed = 5,
    Cancelled = 6
}

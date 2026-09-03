namespace ERP.Modules.WarehouseManagement.Domain.Picking;

/// <summary>Create-time input for one Pick List line. Always derived from the referenced Shipment's own
/// ShipmentLines by the Application layer (Business Rule 2, docs/specifications/usecases/warehouse/
/// Picking.md), never hand-typed by a caller - mirrors GoodsReceiptLineInput's identical shape/intent.
/// WarehouseTaskId is resolved by the Application layer, which creates the linked WarehouseTask (TaskType =
/// Picking) before calling PickList.Create (Business Rule 1).</summary>
public sealed record PickListLineInput(
    Guid ShipmentLineId, Guid ProductId, decimal RequestedQuantity, Guid? SuggestedBinId, bool IsDirected, Guid WarehouseTaskId);

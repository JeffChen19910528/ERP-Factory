namespace ERP.Modules.WarehouseManagement.Application.Common.Ports;

/// <summary>New Warehouse-owned HTTP port to Sales' own already-existing public Shipment API (Business Rule
/// 8/Constraints, docs/specifications/usecases/warehouse/Picking.md) - backed by
/// PATCH /api/v1/sales/shipments/{id}/confirm-picking (Picking -> Packing). This is the platform's first
/// Warehouse-Management-writes-to-Sales interaction; called exactly once, from
/// CompletePickListCommandHandler, only after every Line/linked WarehouseTask has already been confirmed
/// locally. Must be called before the handler's own UnitOfWork.SaveChangesAsync - if this throws, nothing
/// commits, and PickList.Status stays InProgress, safe to retry (Edge Cases).</summary>
public interface IShipmentPickingService
{
    Task ConfirmPickingAsync(Guid shipmentId, CancellationToken cancellationToken = default);
}

namespace ERP.Modules.WarehouseManagement.Application.Common.Ports;

/// <summary>New Warehouse-owned HTTP port to Sales' own already-existing public Shipment API (Business Rule
/// 2/Constraints, docs/specifications/usecases/warehouse/Picking.md) - a module-local copy per the
/// established no-shared-library convention (module-boundary-standard.md), backed by
/// GET /api/v1/sales/shipments/{id}. Used only at Pick List Create time, to derive Lines and validate
/// Status == Picking - never re-validated on every subsequent Line action.</summary>
public interface IShipmentReadService
{
    Task<ShipmentReadResult?> GetShipmentAsync(Guid shipmentId, CancellationToken cancellationToken = default);
}

public sealed record ShipmentLineReadResult(Guid Id, Guid ProductId, decimal Quantity);

public sealed record ShipmentReadResult(Guid Id, Guid WarehouseId, string Status, IReadOnlyCollection<ShipmentLineReadResult> Lines);

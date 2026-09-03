namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>Looks up the Inventory module's reservation for a Sales Order via its public REST API
/// (`GET /api/v1/inventory/reservations/by-source`) - backs "Only approved and reserved Sales Orders
/// may create Shipment". Sales never reads Inventory's repository/DbContext directly
/// (docs/standards/module-boundary-standard.md); this is Sales' own copy of a validation port, the
/// same pattern as IWarehouseValidationService/IProductValidationService.</summary>
public interface IInventoryReservationValidationService
{
    Task<InventoryReservationValidationResult> GetBySourceAsync(string sourceModule, string sourceEntityId, CancellationToken cancellationToken = default);
}

public sealed record InventoryReservationValidationResult(bool Exists, string? Status);

using System.Net.Http;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;

namespace ERP.Modules.WarehouseManagement.Infrastructure.ExternalServices;

/// <summary>Warehouse-owned module-local copy calling Sales' own already-existing public
/// PATCH /api/v1/sales/shipments/{id}/confirm-picking endpoint - the platform's first
/// Warehouse-Management-writes-to-Sales interaction (module-boundary-standard.md). Deliberately does not
/// swallow failures the way HttpShipmentReadService/HttpWarehouseValidationService do: a failed call here
/// must propagate so CompletePickListCommandHandler never reaches its own SaveChangesAsync (Edge Cases,
/// docs/specifications/usecases/warehouse/Picking.md) - PickList.Status must stay InProgress on failure, not
/// silently fall back to "Shipment not found."</summary>
public sealed class HttpShipmentPickingService(HttpClient httpClient) : IShipmentPickingService
{
    public async Task ConfirmPickingAsync(Guid shipmentId, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PatchAsync($"/api/v1/sales/shipments/{shipmentId}/confirm-picking", content: null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

using System.Net;
using System.Net.Http.Json;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.WarehouseManagement.Infrastructure.ExternalServices;

/// <summary>Warehouse-owned module-local copy calling Sales' own already-existing public
/// GET /api/v1/sales/shipments/{id} endpoint - never a shared library reference or direct repository access
/// (module-boundary-standard.md).</summary>
public sealed class HttpShipmentReadService(HttpClient httpClient, ILogger<HttpShipmentReadService> logger) : IShipmentReadService
{
    private sealed record ShipmentEnvelope(bool Success, ShipmentPayload? Data);

    private sealed record ShipmentPayload(Guid Id, Guid WarehouseId, string Status, IReadOnlyCollection<ShipmentLinePayload>? Lines);

    private sealed record ShipmentLinePayload(Guid Id, Guid ProductId, decimal Quantity);

    public async Task<ShipmentReadResult?> GetShipmentAsync(Guid shipmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/sales/shipments/{shipmentId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<ShipmentEnvelope>(cancellationToken);
            if (envelope?.Data is null)
            {
                return null;
            }

            var lines = (envelope.Data.Lines ?? [])
                .Select(l => new ShipmentLineReadResult(l.Id, l.ProductId, l.Quantity))
                .ToList();

            return new ShipmentReadResult(envelope.Data.Id, envelope.Data.WarehouseId, envelope.Data.Status, lines);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to read Shipment {ShipmentId} from the Sales module", shipmentId);
            return null;
        }
    }
}

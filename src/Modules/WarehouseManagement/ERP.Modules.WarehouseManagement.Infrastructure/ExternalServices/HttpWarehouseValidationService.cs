using System.Net;
using System.Net.Http.Json;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.WarehouseManagement.Infrastructure.ExternalServices;

/// <summary>Mirrors Inventory's own HttpWarehouseValidationService exactly - a module-local copy, not a
/// shared library reference (module-boundary-standard.md).</summary>
public sealed class HttpWarehouseValidationService(HttpClient httpClient, ILogger<HttpWarehouseValidationService> logger) : IWarehouseValidationService
{
    private sealed record WarehouseEnvelope(bool Success, WarehousePayload? Data);

    private sealed record WarehousePayload(Guid Id, string Status);

    public async Task<WarehouseValidationResult> GetAsync(Guid warehouseId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/master/warehouses/{warehouseId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new WarehouseValidationResult(Exists: false, IsActive: false);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<WarehouseEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new WarehouseValidationResult(Exists: envelope?.Data is not null, IsActive: isActive);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Warehouse {WarehouseId} against the Warehouse module", warehouseId);
            return new WarehouseValidationResult(Exists: false, IsActive: false);
        }
    }
}

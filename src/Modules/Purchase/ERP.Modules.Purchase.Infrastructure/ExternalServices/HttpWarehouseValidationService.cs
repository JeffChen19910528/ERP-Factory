using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Purchase.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>Validates a Warehouse reference against the Warehouse module's public REST API.</summary>
public sealed class HttpWarehouseValidationService(HttpClient httpClient, ILogger<HttpWarehouseValidationService> logger)
    : IWarehouseValidationService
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

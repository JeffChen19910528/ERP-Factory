using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Sales.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Sales.Infrastructure.ExternalServices;

/// <summary>See HttpCustomerValidationService for the rationale. Calls Inventory's own public
/// `GET /api/v1/inventory/reservations/by-source` - Sales never reads Inventory's repository/DbContext
/// directly.</summary>
public sealed class HttpInventoryReservationValidationService(HttpClient httpClient, ILogger<HttpInventoryReservationValidationService> logger)
    : IInventoryReservationValidationService
{
    private sealed record ReservationEnvelope(bool Success, ReservationPayload? Data);

    private sealed record ReservationPayload(Guid Id, string Status);

    public async Task<InventoryReservationValidationResult> GetBySourceAsync(string sourceModule, string sourceEntityId, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = $"sourceModule={Uri.EscapeDataString(sourceModule)}&sourceEntityId={Uri.EscapeDataString(sourceEntityId)}";
            var response = await httpClient.GetAsync($"/api/v1/inventory/reservations/by-source?{query}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new InventoryReservationValidationResult(Exists: false, Status: null);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<ReservationEnvelope>(cancellationToken);

            return new InventoryReservationValidationResult(Exists: envelope?.Data is not null, Status: envelope?.Data?.Status);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate the Inventory Reservation for {SourceModule}/{SourceEntityId}", sourceModule, sourceEntityId);
            return new InventoryReservationValidationResult(Exists: false, Status: null);
        }
    }
}

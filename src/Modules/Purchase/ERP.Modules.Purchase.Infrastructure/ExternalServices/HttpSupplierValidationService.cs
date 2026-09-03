using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Purchase.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>Validates a Supplier reference against the Supplier module's public REST API.</summary>
public sealed class HttpSupplierValidationService(HttpClient httpClient, ILogger<HttpSupplierValidationService> logger)
    : ISupplierValidationService
{
    private sealed record SupplierEnvelope(bool Success, SupplierPayload? Data);

    private sealed record SupplierPayload(Guid Id, string Name, string Status);

    public async Task<SupplierValidationResult> GetAsync(Guid supplierId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/master/suppliers/{supplierId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new SupplierValidationResult(Exists: false, IsActive: false, Name: null);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<SupplierEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new SupplierValidationResult(Exists: envelope?.Data is not null, IsActive: isActive, Name: envelope?.Data?.Name);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Supplier {SupplierId} against the Supplier module", supplierId);
            return new SupplierValidationResult(Exists: false, IsActive: false, Name: null);
        }
    }
}

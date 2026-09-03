using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Finance-local copy of Purchase's own identically-shaped HttpSupplierValidationService - mirrors
/// HttpCurrencyValidationService's own try/catch/404 pattern exactly.</summary>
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

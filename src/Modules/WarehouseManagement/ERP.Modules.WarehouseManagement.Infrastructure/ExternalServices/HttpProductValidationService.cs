using System.Net;
using System.Net.Http.Json;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.WarehouseManagement.Infrastructure.ExternalServices;

/// <summary>Mirrors every other module's own HttpProductValidationService exactly - a module-local copy,
/// not a shared library reference (module-boundary-standard.md).</summary>
public sealed class HttpProductValidationService(HttpClient httpClient, ILogger<HttpProductValidationService> logger) : IProductValidationService
{
    private sealed record ProductEnvelope(bool Success, ProductPayload? Data);

    private sealed record ProductPayload(Guid Id, string Status);

    public async Task<ProductValidationResult> GetAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/master/products/{productId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ProductValidationResult(Exists: false, IsActive: false);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<ProductEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new ProductValidationResult(Exists: envelope?.Data is not null, IsActive: isActive);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Product {ProductId} against the Product module", productId);
            return new ProductValidationResult(Exists: false, IsActive: false);
        }
    }
}

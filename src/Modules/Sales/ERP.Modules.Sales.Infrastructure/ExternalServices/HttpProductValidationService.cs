using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Sales.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Sales.Infrastructure.ExternalServices;

/// <summary>Validates a Product reference against the Product module's public REST API - see
/// HttpCustomerValidationService for the rationale.</summary>
public sealed class HttpProductValidationService(HttpClient httpClient, ILogger<HttpProductValidationService> logger)
    : IProductValidationService
{
    private sealed record ProductEnvelope(bool Success, ProductPayload? Data);

    private sealed record ProductPayload(Guid Id, string Status, bool IsSaleable);

    public async Task<ProductValidationResult> GetAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/master/products/{productId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ProductValidationResult(Exists: false, IsActive: false, IsSaleable: false);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<ProductEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new ProductValidationResult(Exists: envelope?.Data is not null, IsActive: isActive, IsSaleable: envelope?.Data?.IsSaleable ?? false);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Product {ProductId} against the Product module", productId);
            return new ProductValidationResult(Exists: false, IsActive: false, IsSaleable: false);
        }
    }
}

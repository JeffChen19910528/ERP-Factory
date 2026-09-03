using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Sales.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Sales.Infrastructure.ExternalServices;

/// <summary>See HttpCustomerValidationService for the rationale. Backs SalesPricingService.</summary>
public sealed class HttpPriceListService(HttpClient httpClient, ILogger<HttpPriceListService> logger) : IPriceListService
{
    private sealed record PriceEnvelope(bool Success, decimal Data);

    public async Task<decimal?> GetPriceAsync(Guid priceListId, Guid productId, decimal quantity, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync(
                $"/api/v1/master/price-lists/{priceListId}/price?productId={productId}&quantity={quantity}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<PriceEnvelope>(cancellationToken);
            return envelope?.Data;
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to resolve price for Product {ProductId} in Price List {PriceListId}", productId, priceListId);
            return null;
        }
    }
}

using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Reads the Currency module's own already-public rate lookup over HTTP - mirrors
/// HttpCurrencyValidationService exactly (a module-local copy, not a shared library reference, per
/// module-boundary-standard.md). Never a fabricated 1.0 and never a zero - returns null on any failure to
/// resolve a rate, so the caller surfaces an explicit EXCHANGE_RATE_NOT_AVAILABLE skip (docs/specifications/
/// usecases/finance/ExchangeDifferenceManagement.md, Business Rule 7).</summary>
public sealed class HttpExchangeRateService(HttpClient httpClient, ILogger<HttpExchangeRateService> logger) : IExchangeRateService
{
    private sealed record ExchangeRateEnvelope(bool Success, ExchangeRatePayload? Data);

    private sealed record ExchangeRatePayload(decimal Rate);

    public async Task<decimal?> GetRateAsOfAsync(Guid currencyId, DateOnly asOfDate, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync(
                $"/api/v1/master/currencies/{currencyId}/exchange-rate?asOfDate={asOfDate:yyyy-MM-dd}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<ExchangeRateEnvelope>(cancellationToken);
            return envelope?.Data?.Rate;
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to resolve the exchange rate for Currency {CurrencyId} as of {AsOfDate}", currencyId, asOfDate);
            return null;
        }
    }
}

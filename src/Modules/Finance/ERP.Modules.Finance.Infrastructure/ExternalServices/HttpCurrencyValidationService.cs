using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Validates a Currency reference against the Currency module's public REST API - mirrors Purchase's
/// own HttpCurrencyValidationService exactly (a module-local copy, not a shared library reference, per
/// module-boundary-standard.md).</summary>
public sealed class HttpCurrencyValidationService(HttpClient httpClient, ILogger<HttpCurrencyValidationService> logger)
    : ICurrencyValidationService
{
    private sealed record CurrencyEnvelope(bool Success, CurrencyPayload? Data);

    private sealed record CurrencyPayload(Guid Id, string Status);

    public async Task<CurrencyValidationResult> GetAsync(Guid currencyId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/master/currencies/{currencyId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new CurrencyValidationResult(Exists: false, IsActive: false);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<CurrencyEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new CurrencyValidationResult(Exists: envelope?.Data is not null, IsActive: isActive);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Currency {CurrencyId} against the Currency module", currencyId);
            return new CurrencyValidationResult(Exists: false, IsActive: false);
        }
    }
}

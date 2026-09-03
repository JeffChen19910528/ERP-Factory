using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Resolves a Tax Profile's rate via the Tax module's public REST API - a module-local copy of
/// Sales' own HttpTaxProfileService, per module-boundary-standard.md.</summary>
public sealed class HttpTaxProfileService(HttpClient httpClient, ILogger<HttpTaxProfileService> logger) : ITaxProfileService
{
    private sealed record RateEnvelope(bool Success, decimal Data);

    public async Task<decimal?> GetRateAsOfAsync(Guid taxProfileId, DateOnly asOfDate, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync(
                $"/api/v1/master/tax-profiles/{taxProfileId}/rate?asOfDate={asOfDate:yyyy-MM-dd}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<RateEnvelope>(cancellationToken);
            return envelope?.Data;
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to resolve tax rate for Tax Profile {TaxProfileId} as of {AsOfDate}", taxProfileId, asOfDate);
            return null;
        }
    }
}

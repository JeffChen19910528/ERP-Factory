using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Purchase.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>Validates a Tax Profile reference and resolves its as-of rate against the Tax module's public
/// REST API - mirrors Sales' own HttpTaxProfileService exactly.</summary>
public sealed class HttpTaxProfileService(HttpClient httpClient, ILogger<HttpTaxProfileService> logger) : ITaxProfileService
{
    private sealed record TaxProfileEnvelope(bool Success, TaxProfilePayload? Data);

    private sealed record TaxProfilePayload(Guid Id, string Status);

    private sealed record RateEnvelope(bool Success, decimal Data);

    public async Task<TaxProfileValidationResult> GetAsync(Guid taxProfileId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/master/tax-profiles/{taxProfileId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new TaxProfileValidationResult(Exists: false, IsActive: false);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<TaxProfileEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new TaxProfileValidationResult(Exists: envelope?.Data is not null, IsActive: isActive);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Tax Profile {TaxProfileId} against the Tax module", taxProfileId);
            return new TaxProfileValidationResult(Exists: false, IsActive: false);
        }
    }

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

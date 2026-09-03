using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Finance-local copy of Sales' own identically-shaped HttpCustomerValidationService - mirrors
/// HttpSupplierValidationService's own try/catch/404 pattern exactly.</summary>
public sealed class HttpCustomerValidationService(HttpClient httpClient, ILogger<HttpCustomerValidationService> logger)
    : ICustomerValidationService
{
    private sealed record CustomerEnvelope(bool Success, CustomerPayload? Data);

    private sealed record CustomerPayload(Guid Id, string Status, string Category);

    public async Task<CustomerValidationResult> GetAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/master/customers/{customerId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new CustomerValidationResult(Exists: false, IsActive: false, Category: null);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<CustomerEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new CustomerValidationResult(Exists: envelope?.Data is not null, IsActive: isActive, Category: envelope?.Data?.Category);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Customer {CustomerId} against the Customer module", customerId);
            return new CustomerValidationResult(Exists: false, IsActive: false, Category: null);
        }
    }
}

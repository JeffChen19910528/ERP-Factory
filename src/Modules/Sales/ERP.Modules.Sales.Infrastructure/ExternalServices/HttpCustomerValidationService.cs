using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Sales.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Sales.Infrastructure.ExternalServices;

/// <summary>
/// Validates a Customer reference by calling the Customer module's own public REST API
/// (module-boundary-standard.md: "Sales May Read Customer" - never a direct repository/DbContext
/// reference across modules), mirroring Identity's HttpUserPermissionResolver pattern from Phase 1
/// and closing the gap flagged in Phase 2's PriceList README.
/// </summary>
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
                return new CustomerValidationResult(Exists: false, IsActive: false);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<CustomerEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new CustomerValidationResult(Exists: envelope?.Data is not null, IsActive: isActive, Category: envelope?.Data?.Category);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Customer {CustomerId} against the Customer module", customerId);
            return new CustomerValidationResult(Exists: false, IsActive: false);
        }
    }
}

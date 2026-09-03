using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Purchase.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>Validates a Department reference against the Organization module's public REST API.</summary>
public sealed class HttpDepartmentValidationService(HttpClient httpClient, ILogger<HttpDepartmentValidationService> logger)
    : IDepartmentValidationService
{
    private sealed record DepartmentEnvelope(bool Success, DepartmentPayload? Data);

    private sealed record DepartmentPayload(Guid Id, string Status);

    public async Task<DepartmentValidationResult> GetAsync(Guid departmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/core/departments/{departmentId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new DepartmentValidationResult(Exists: false, IsActive: false);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<DepartmentEnvelope>(cancellationToken);
            var isActive = string.Equals(envelope?.Data?.Status, "Active", StringComparison.OrdinalIgnoreCase);

            return new DepartmentValidationResult(Exists: envelope?.Data is not null, IsActive: isActive);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Department {DepartmentId} against the Organization module", departmentId);
            return new DepartmentValidationResult(Exists: false, IsActive: false);
        }
    }
}

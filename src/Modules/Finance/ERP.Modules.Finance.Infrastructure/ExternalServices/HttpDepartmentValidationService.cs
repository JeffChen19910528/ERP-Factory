using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Validates a Department reference against the Organization module's public REST API - mirrors
/// Purchase's own HttpDepartmentValidationService exactly (a module-local copy, not a shared library
/// reference, per module-boundary-standard.md).</summary>
public sealed class HttpDepartmentValidationService(HttpClient httpClient, ILogger<HttpDepartmentValidationService> logger)
    : IDepartmentValidationService
{
    private sealed record DepartmentEnvelope(bool Success, DepartmentPayload? Data);

    private sealed record DepartmentPayload(Guid Id, string Status);

    private const string ActiveStatus = "Active";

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
            var isActive = string.Equals(envelope?.Data?.Status, ActiveStatus, StringComparison.OrdinalIgnoreCase);

            return new DepartmentValidationResult(Exists: envelope?.Data is not null, IsActive: isActive);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Department {DepartmentId} against the Organization module", departmentId);
            return new DepartmentValidationResult(Exists: false, IsActive: false);
        }
    }
}

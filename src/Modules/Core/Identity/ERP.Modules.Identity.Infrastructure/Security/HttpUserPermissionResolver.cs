using System.Net.Http.Json;
using ERP.Modules.Identity.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Identity.Infrastructure.Security;

/// <summary>
/// Resolves permissions by calling the Permission module's own public REST endpoint
/// (module-boundary-standard.md: cross-module reads only through the owning module's Public API).
/// Registered as a named HttpClient "PermissionApi" pointing at this same host's base address -
/// the two modules are composed into one process today but this keeps the boundary real, so
/// splitting Permission into its own service later requires no Application/Domain code changes.
/// </summary>
public sealed class HttpUserPermissionResolver(HttpClient httpClient, ILogger<HttpUserPermissionResolver> logger)
    : IUserPermissionResolver
{
    public async Task<IReadOnlyCollection<string>> ResolveAsync(
        IReadOnlyCollection<Guid> roleIds,
        CancellationToken cancellationToken = default)
    {
        if (roleIds.Count == 0)
        {
            return [];
        }

        try
        {
            var query = string.Join("&", roleIds.Select(id => $"roleIds={id}"));
            var response = await httpClient.GetFromJsonAsync<string[]>(
                $"/api/v1/core/permissions/resolve?{query}",
                cancellationToken);

            return response ?? [];
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to resolve permissions from Permission module for roles {RoleIds}", roleIds);
            return [];
        }
    }
}

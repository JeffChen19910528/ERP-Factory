using System.Security.Claims;
using ERP.BuildingBlocks.Security.Claims;
using ERP.SharedKernel.Context;
using Microsoft.AspNetCore.Http;

namespace ERP.BuildingBlocks.Security.Context;

/// <summary>Resolves the current actor/tenant/company/permissions from the authenticated JWT (security-standard.md).</summary>
public class HttpCurrentUserContext(IHttpContextAccessor httpContextAccessor) : ICurrentUserContext
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public Guid UserId => Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id
        : Guid.Empty;

    public Guid TenantId => Guid.TryParse(Principal?.FindFirstValue(ErpClaimTypes.TenantId), out var id)
        ? id
        : Guid.Empty;

    public Guid? CompanyId => Guid.TryParse(Principal?.FindFirstValue(ErpClaimTypes.CompanyId), out var id)
        ? id
        : null;

    public string UserName => Principal?.FindFirstValue(ClaimTypes.Name) ?? "system";

    public IReadOnlyCollection<string> Permissions =>
        Principal?.FindAll(ErpClaimTypes.Permission).Select(c => c.Value).ToArray() ?? [];

    public bool HasPermission(string permission) =>
        Permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
}

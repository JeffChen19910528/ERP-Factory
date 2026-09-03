using Microsoft.AspNetCore.Authorization;

namespace ERP.BuildingBlocks.Security.Authorization;

/// <summary>Permission format: Module.Resource.Action (e.g. Sales.Order.Create) - security-standard.md.</summary>
public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

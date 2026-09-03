using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Domain.Roles;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Queries.ResolvePermissions;

/// <summary>
/// Backs the module's public REST endpoint (GET /api/v1/core/permissions/resolve) that Identity's
/// IUserPermissionResolver calls to enrich a login/refresh with the effective permission set of a
/// user's roles - disabled/archived roles never contribute permissions.
/// </summary>
public sealed record ResolvePermissionsQuery(IReadOnlyCollection<Guid> RoleIds) : IQuery<IReadOnlyCollection<string>>;

public sealed class ResolvePermissionsQueryHandler(IRoleRepository roleRepository)
    : IRequestHandler<ResolvePermissionsQuery, IReadOnlyCollection<string>>
{
    public async Task<IReadOnlyCollection<string>> Handle(ResolvePermissionsQuery request, CancellationToken cancellationToken)
    {
        var roles = await roleRepository.GetByIdsAsync(request.RoleIds, cancellationToken);

        return roles
            .Where(r => r.Status == RoleStatus.Active)
            .SelectMany(r => r.Permissions.Select(p => p.PermissionCode))
            .Distinct()
            .ToArray();
    }
}

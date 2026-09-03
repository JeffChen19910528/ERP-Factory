using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Application.Roles.Dtos;

namespace ERP.Modules.Permission.Application.Roles.Queries.SearchRoles;

public sealed record SearchRolesQuery(Guid TenantId, PagedQueryParameters Parameters) : IQuery<PagedResult<RoleDto>>;

public interface IRoleSearchReadStore
{
    Task<PagedResult<RoleDto>> SearchAsync(Guid tenantId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

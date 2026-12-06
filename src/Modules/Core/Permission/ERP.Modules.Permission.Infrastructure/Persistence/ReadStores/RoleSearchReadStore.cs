using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Application.Roles.Dtos;
using ERP.Modules.Permission.Application.Roles.Queries.SearchRoles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Permission.Infrastructure.Persistence.ReadStores;

public sealed class RoleSearchReadStore(PermissionDbContext dbContext) : IRoleSearchReadStore
{
    public async Task<PagedResult<RoleDto>> SearchAsync(
        Guid tenantId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Roles.AsNoTracking().Where(r => r.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword) || r.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt),
            _ => query.OrderBy(r => r.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var roles = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = roles.Select(r => new RoleDto(
            r.Id,
            r.Code,
            r.Name,
            r.Description,
            r.IsSystemRole,
            r.Status.ToString(),
            r.Permissions.Select(p => p.PermissionCode).ToArray())).ToList();

        return new PagedResult<RoleDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}

using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Identity.Application.Users.Dtos;
using ERP.Modules.Identity.Application.Users.Queries.SearchUsers;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Identity.Infrastructure.Persistence.ReadStores;

public sealed class UserSearchReadStore(IdentityDbContext dbContext) : IUserSearchReadStore
{
    public async Task<PagedResult<UserDto>> SearchAsync(
        Guid tenantId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Users.AsNoTracking().Where(u => u.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(u =>
                u.UserName.Contains(keyword) ||
                u.DisplayName.Contains(keyword) ||
                u.Email.Value.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "userName" => parameters.Descending ? query.OrderByDescending(u => u.UserName) : query.OrderBy(u => u.UserName),
            "createdAt" => parameters.Descending ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt),
            _ => query.OrderBy(u => u.UserName)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var users = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = users.Select(u => new UserDto(
            u.Id,
            u.UserName,
            u.DisplayName,
            u.Email.Value,
            u.Status.ToString(),
            u.LastLoginAt,
            u.Roles.Select(r => r.RoleId).ToArray(),
            u.Companies.Select(c => c.CompanyId).ToArray(),
            u.Companies.FirstOrDefault(c => c.IsDefault)?.CompanyId)).ToList();

        return new PagedResult<UserDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}

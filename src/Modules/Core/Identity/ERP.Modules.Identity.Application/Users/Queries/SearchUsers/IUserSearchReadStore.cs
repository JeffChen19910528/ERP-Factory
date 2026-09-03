using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Identity.Application.Users.Dtos;

namespace ERP.Modules.Identity.Application.Users.Queries.SearchUsers;

/// <summary>Read-side projection query, implemented directly against the DbContext in Infrastructure
/// (bypasses aggregate loading for list views - api-standard.md pagination/filter/sort).</summary>
public interface IUserSearchReadStore
{
    Task<PagedResult<UserDto>> SearchAsync(Guid tenantId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

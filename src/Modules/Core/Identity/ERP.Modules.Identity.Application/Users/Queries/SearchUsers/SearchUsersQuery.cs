using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Identity.Application.Users.Dtos;

namespace ERP.Modules.Identity.Application.Users.Queries.SearchUsers;

public sealed record SearchUsersQuery(Guid TenantId, PagedQueryParameters Parameters) : IQuery<PagedResult<UserDto>>;

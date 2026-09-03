using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Identity.Application.Users.Dtos;
using MediatR;

namespace ERP.Modules.Identity.Application.Users.Queries.SearchUsers;

public sealed class SearchUsersQueryHandler(IUserSearchReadStore readStore)
    : IRequestHandler<SearchUsersQuery, PagedResult<UserDto>>
{
    public Task<PagedResult<UserDto>> Handle(SearchUsersQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.Parameters, cancellationToken);
}

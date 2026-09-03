using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Application.Roles.Dtos;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Queries.SearchRoles;

public sealed class SearchRolesQueryHandler(IRoleSearchReadStore readStore)
    : IRequestHandler<SearchRolesQuery, PagedResult<RoleDto>>
{
    public Task<PagedResult<RoleDto>> Handle(SearchRolesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.Parameters, cancellationToken);
}

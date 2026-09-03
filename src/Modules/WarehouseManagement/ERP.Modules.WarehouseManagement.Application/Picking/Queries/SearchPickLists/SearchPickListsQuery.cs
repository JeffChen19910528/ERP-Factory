using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Picking.Dtos;
using MediatR;
using PickListStatus = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickListStatus;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Queries.SearchPickLists;

public sealed record SearchPickListsQuery(Guid CompanyId, PagedQueryParameters Parameters, PickListStatus? Status)
    : IQuery<PagedResult<PickListDto>>;

public interface IPickListSearchReadStore
{
    Task<PagedResult<PickListDto>> SearchAsync(SearchPickListsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchPickListsQueryHandler(IPickListSearchReadStore readStore) : IRequestHandler<SearchPickListsQuery, PagedResult<PickListDto>>
{
    public Task<PagedResult<PickListDto>> Handle(SearchPickListsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

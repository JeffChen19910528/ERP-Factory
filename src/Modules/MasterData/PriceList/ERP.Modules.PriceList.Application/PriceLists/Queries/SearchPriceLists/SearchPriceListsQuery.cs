using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.PriceList.Application.PriceLists.Dtos;
using MediatR;

namespace ERP.Modules.PriceList.Application.PriceLists.Queries.SearchPriceLists;

public sealed record SearchPriceListsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<PriceListDto>>;

public interface IPriceListSearchReadStore
{
    Task<PagedResult<PriceListDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchPriceListsQueryHandler(IPriceListSearchReadStore readStore)
    : IRequestHandler<SearchPriceListsQuery, PagedResult<PriceListDto>>
{
    public Task<PagedResult<PriceListDto>> Handle(SearchPriceListsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}

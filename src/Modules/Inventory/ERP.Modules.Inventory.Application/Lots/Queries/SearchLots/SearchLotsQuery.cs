using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Lots.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.Lots.Queries.SearchLots;

public sealed record SearchLotsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? ProductId, string? Status) : IQuery<PagedResult<LotDto>>;

public interface ILotSearchReadStore
{
    Task<PagedResult<LotDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, string? status, CancellationToken cancellationToken = default);
}

public sealed class SearchLotsQueryHandler(ILotSearchReadStore readStore) : IRequestHandler<SearchLotsQuery, PagedResult<LotDto>>
{
    public Task<PagedResult<LotDto>> Handle(SearchLotsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.ProductId, request.Status, cancellationToken);
}

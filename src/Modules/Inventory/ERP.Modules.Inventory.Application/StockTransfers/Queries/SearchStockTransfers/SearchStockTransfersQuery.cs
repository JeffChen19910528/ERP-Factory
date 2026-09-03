using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.StockTransfers.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.StockTransfers.Queries.SearchStockTransfers;

public sealed record SearchStockTransfersQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<StockTransferDto>>;

public interface IStockTransferSearchReadStore
{
    Task<PagedResult<StockTransferDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchStockTransfersQueryHandler(IStockTransferSearchReadStore readStore)
    : IRequestHandler<SearchStockTransfersQuery, PagedResult<StockTransferDto>>
{
    public Task<PagedResult<StockTransferDto>> Handle(SearchStockTransfersQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}

using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.StockAdjustments.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Queries.SearchStockAdjustments;

public sealed record SearchStockAdjustmentsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<StockAdjustmentDto>>;

public interface IStockAdjustmentSearchReadStore
{
    Task<PagedResult<StockAdjustmentDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchStockAdjustmentsQueryHandler(IStockAdjustmentSearchReadStore readStore)
    : IRequestHandler<SearchStockAdjustmentsQuery, PagedResult<StockAdjustmentDto>>
{
    public Task<PagedResult<StockAdjustmentDto>> Handle(SearchStockAdjustmentsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}

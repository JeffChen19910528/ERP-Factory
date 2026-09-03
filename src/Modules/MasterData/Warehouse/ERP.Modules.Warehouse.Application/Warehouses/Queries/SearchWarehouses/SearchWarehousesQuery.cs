using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Warehouse.Application.Warehouses.Dtos;
using MediatR;

namespace ERP.Modules.Warehouse.Application.Warehouses.Queries.SearchWarehouses;

public sealed record SearchWarehousesQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<WarehouseDto>>;

public interface IWarehouseSearchReadStore
{
    Task<PagedResult<WarehouseDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchWarehousesQueryHandler(IWarehouseSearchReadStore readStore)
    : IRequestHandler<SearchWarehousesQuery, PagedResult<WarehouseDto>>
{
    public Task<PagedResult<WarehouseDto>> Handle(SearchWarehousesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}

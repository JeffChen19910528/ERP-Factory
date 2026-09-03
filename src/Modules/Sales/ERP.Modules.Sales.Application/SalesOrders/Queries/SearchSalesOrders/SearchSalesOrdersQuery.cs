using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.SalesOrders.Queries.SearchSalesOrders;

/// <summary>Status is a Sales Order-specific filter (List page's "Filter" requirement) - kept on this
/// query rather than added to the shared PagedQueryParameters, which every module's search reuses.</summary>
public sealed record SearchSalesOrdersQuery(Guid CompanyId, PagedQueryParameters Parameters, string? Status) : IQuery<PagedResult<SalesOrderDto>>;

public interface ISalesOrderSearchReadStore
{
    Task<PagedResult<SalesOrderDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, string? status, CancellationToken cancellationToken = default);
}

public sealed class SearchSalesOrdersQueryHandler(ISalesOrderSearchReadStore readStore)
    : IRequestHandler<SearchSalesOrdersQuery, PagedResult<SalesOrderDto>>
{
    public Task<PagedResult<SalesOrderDto>> Handle(SearchSalesOrdersQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, cancellationToken);
}

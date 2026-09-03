using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesReturns.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.SalesReturns.Queries.SearchSalesReturns;

public sealed record SearchSalesReturnsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<SalesReturnDto>>;

public interface ISalesReturnSearchReadStore
{
    Task<PagedResult<SalesReturnDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchSalesReturnsQueryHandler(ISalesReturnSearchReadStore readStore)
    : IRequestHandler<SearchSalesReturnsQuery, PagedResult<SalesReturnDto>>
{
    public Task<PagedResult<SalesReturnDto>> Handle(SearchSalesReturnsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}

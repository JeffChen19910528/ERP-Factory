using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CustomerPrices.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.CustomerPrices.Queries.SearchCustomerPrices;

public sealed record SearchCustomerPricesQuery(
    Guid CompanyId, PagedQueryParameters Parameters, string? Status, Guid? CustomerId, Guid? ProductId) : IQuery<PagedResult<CustomerPriceDto>>;

public interface ICustomerPriceSearchReadStore
{
    Task<PagedResult<CustomerPriceDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, Guid? customerId, Guid? productId,
        CancellationToken cancellationToken = default);
}

public sealed class SearchCustomerPricesQueryHandler(ICustomerPriceSearchReadStore readStore)
    : IRequestHandler<SearchCustomerPricesQuery, PagedResult<CustomerPriceDto>>
{
    public Task<PagedResult<CustomerPriceDto>> Handle(SearchCustomerPricesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, request.CustomerId, request.ProductId, cancellationToken);
}

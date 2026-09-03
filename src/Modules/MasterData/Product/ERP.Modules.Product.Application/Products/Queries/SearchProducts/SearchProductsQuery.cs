using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Product.Application.Products.Dtos;
using MediatR;

namespace ERP.Modules.Product.Application.Products.Queries.SearchProducts;

public sealed record SearchProductsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<ProductDto>>;

public interface IProductSearchReadStore
{
    Task<PagedResult<ProductDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchProductsQueryHandler(IProductSearchReadStore readStore)
    : IRequestHandler<SearchProductsQuery, PagedResult<ProductDto>>
{
    public Task<PagedResult<ProductDto>> Handle(SearchProductsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}

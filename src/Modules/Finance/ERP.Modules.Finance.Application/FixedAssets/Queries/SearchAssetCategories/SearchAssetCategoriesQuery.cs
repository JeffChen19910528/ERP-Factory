using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.FixedAssets.Queries.SearchAssetCategories;

public sealed record SearchAssetCategoriesQuery(Guid CompanyId, PagedQueryParameters Parameters, string? Status)
    : IQuery<PagedResult<AssetCategoryDto>>;

public interface IAssetCategorySearchReadStore
{
    Task<PagedResult<AssetCategoryDto>> SearchAsync(SearchAssetCategoriesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchAssetCategoriesQueryHandler(IAssetCategorySearchReadStore readStore)
    : IRequestHandler<SearchAssetCategoriesQuery, PagedResult<AssetCategoryDto>>
{
    public Task<PagedResult<AssetCategoryDto>> Handle(SearchAssetCategoriesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

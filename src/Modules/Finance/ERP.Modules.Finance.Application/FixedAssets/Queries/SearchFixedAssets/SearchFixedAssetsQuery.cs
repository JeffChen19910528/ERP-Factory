using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.FixedAssets.Queries.SearchFixedAssets;

public sealed record SearchFixedAssetsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? AssetCategoryId, string? Status, Guid? DepartmentId)
    : IQuery<PagedResult<FixedAssetDto>>;

public interface IFixedAssetSearchReadStore
{
    Task<PagedResult<FixedAssetDto>> SearchAsync(SearchFixedAssetsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchFixedAssetsQueryHandler(IFixedAssetSearchReadStore readStore)
    : IRequestHandler<SearchFixedAssetsQuery, PagedResult<FixedAssetDto>>
{
    public Task<PagedResult<FixedAssetDto>> Handle(SearchFixedAssetsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

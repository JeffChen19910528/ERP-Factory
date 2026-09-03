using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationSchedules;

public sealed record SearchDepreciationSchedulesQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? FixedAssetId, Guid? AssetCategoryId, string? Status)
    : IQuery<PagedResult<DepreciationScheduleDto>>;

public interface IDepreciationScheduleSearchReadStore
{
    Task<PagedResult<DepreciationScheduleDto>> SearchAsync(SearchDepreciationSchedulesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchDepreciationSchedulesQueryHandler(IDepreciationScheduleSearchReadStore readStore)
    : IRequestHandler<SearchDepreciationSchedulesQuery, PagedResult<DepreciationScheduleDto>>
{
    public Task<PagedResult<DepreciationScheduleDto>> Handle(SearchDepreciationSchedulesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

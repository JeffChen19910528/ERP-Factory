using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationRuns;

public sealed record SearchDepreciationRunsQuery(Guid CompanyId, PagedQueryParameters Parameters, string? Status, Guid? FiscalPeriodId)
    : IQuery<PagedResult<DepreciationRunDto>>;

public interface IDepreciationRunSearchReadStore
{
    Task<PagedResult<DepreciationRunDto>> SearchAsync(SearchDepreciationRunsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchDepreciationRunsQueryHandler(IDepreciationRunSearchReadStore readStore)
    : IRequestHandler<SearchDepreciationRunsQuery, PagedResult<DepreciationRunDto>>
{
    public Task<PagedResult<DepreciationRunDto>> Handle(SearchDepreciationRunsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

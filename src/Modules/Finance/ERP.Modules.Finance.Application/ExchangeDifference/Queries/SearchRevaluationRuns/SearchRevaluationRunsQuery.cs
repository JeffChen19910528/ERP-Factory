using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Queries.SearchRevaluationRuns;

/// <summary>The "Revaluation History" read model (docs/specifications/usecases/finance/
/// ExchangeDifferenceManagement.md, Reporting Requirements #1) - paged, filterable by Status, Fiscal Period and
/// Difference Type. Mirrors SearchDepreciationRunsQuery exactly.</summary>
public sealed record SearchRevaluationRunsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, string? Status, Guid? FiscalPeriodId, string? DifferenceType)
    : IQuery<PagedResult<RevaluationRunDto>>;

public interface IRevaluationRunSearchReadStore
{
    Task<PagedResult<RevaluationRunDto>> SearchAsync(SearchRevaluationRunsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchRevaluationRunsQueryHandler(IRevaluationRunSearchReadStore readStore)
    : IRequestHandler<SearchRevaluationRunsQuery, PagedResult<RevaluationRunDto>>
{
    public Task<PagedResult<RevaluationRunDto>> Handle(SearchRevaluationRunsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

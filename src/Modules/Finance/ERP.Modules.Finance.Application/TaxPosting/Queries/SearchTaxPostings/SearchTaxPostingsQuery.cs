using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxPostings;

/// <summary>The "Tax Posting History" read model - paged, filterable by Status, Direction, Fiscal Period and
/// source document. Mirrors SearchRevaluationRunsQuery exactly.</summary>
public sealed record SearchTaxPostingsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, string? Status, string? Direction, Guid? FiscalPeriodId,
    string? SourceReferenceType, Guid? SourceReferenceId) : IQuery<PagedResult<TaxPostingDto>>;

public interface ITaxPostingSearchReadStore
{
    Task<PagedResult<TaxPostingDto>> SearchAsync(SearchTaxPostingsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchTaxPostingsQueryHandler(ITaxPostingSearchReadStore readStore)
    : IRequestHandler<SearchTaxPostingsQuery, PagedResult<TaxPostingDto>>
{
    public Task<PagedResult<TaxPostingDto>> Handle(SearchTaxPostingsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

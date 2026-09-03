using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Closing.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Closing.Queries.SearchYearEndClosings;

public sealed record SearchYearEndClosingsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? FiscalYearId, string? Status)
    : IQuery<PagedResult<YearEndClosingDto>>;

public interface IYearEndClosingSearchReadStore
{
    Task<PagedResult<YearEndClosingDto>> SearchAsync(SearchYearEndClosingsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchYearEndClosingsQueryHandler(IYearEndClosingSearchReadStore readStore)
    : IRequestHandler<SearchYearEndClosingsQuery, PagedResult<YearEndClosingDto>>
{
    public Task<PagedResult<YearEndClosingDto>> Handle(SearchYearEndClosingsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

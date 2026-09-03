using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Closing.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Closing.Queries.SearchPeriodClosings;

public sealed record SearchPeriodClosingsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? FiscalPeriodId, string? Status)
    : IQuery<PagedResult<PeriodClosingDto>>;

public interface IPeriodClosingSearchReadStore
{
    Task<PagedResult<PeriodClosingDto>> SearchAsync(SearchPeriodClosingsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchPeriodClosingsQueryHandler(IPeriodClosingSearchReadStore readStore)
    : IRequestHandler<SearchPeriodClosingsQuery, PagedResult<PeriodClosingDto>>
{
    public Task<PagedResult<PeriodClosingDto>> Handle(SearchPeriodClosingsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FiscalYears.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.FiscalYears.Queries.SearchFiscalYears;

public sealed record SearchFiscalYearsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<FiscalYearDto>>;

public interface IFiscalYearSearchReadStore
{
    Task<PagedResult<FiscalYearDto>> SearchAsync(SearchFiscalYearsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchFiscalYearsQueryHandler(IFiscalYearSearchReadStore readStore)
    : IRequestHandler<SearchFiscalYearsQuery, PagedResult<FiscalYearDto>>
{
    public Task<PagedResult<FiscalYearDto>> Handle(SearchFiscalYearsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

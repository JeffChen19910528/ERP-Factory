using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Cash.Queries.SearchCashAccounts;

public sealed record SearchCashAccountsQuery(Guid CompanyId, PagedQueryParameters Parameters, string? CashAccountType, string? Status)
    : IQuery<PagedResult<CashAccountDto>>;

public interface ICashAccountSearchReadStore
{
    Task<PagedResult<CashAccountDto>> SearchAsync(SearchCashAccountsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchCashAccountsQueryHandler(ICashAccountSearchReadStore readStore)
    : IRequestHandler<SearchCashAccountsQuery, PagedResult<CashAccountDto>>
{
    public Task<PagedResult<CashAccountDto>> Handle(SearchCashAccountsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

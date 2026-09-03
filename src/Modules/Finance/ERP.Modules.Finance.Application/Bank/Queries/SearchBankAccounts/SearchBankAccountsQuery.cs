using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Bank.Queries.SearchBankAccounts;

public sealed record SearchBankAccountsQuery(Guid CompanyId, PagedQueryParameters Parameters, string? Status) : IQuery<PagedResult<BankAccountDto>>;

public interface IBankAccountSearchReadStore
{
    Task<PagedResult<BankAccountDto>> SearchAsync(SearchBankAccountsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchBankAccountsQueryHandler(IBankAccountSearchReadStore readStore)
    : IRequestHandler<SearchBankAccountsQuery, PagedResult<BankAccountDto>>
{
    public Task<PagedResult<BankAccountDto>> Handle(SearchBankAccountsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

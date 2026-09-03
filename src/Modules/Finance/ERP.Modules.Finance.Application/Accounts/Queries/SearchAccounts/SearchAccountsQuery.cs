using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Accounts.Dtos;
using MediatR;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;

namespace ERP.Modules.Finance.Application.Accounts.Queries.SearchAccounts;

public sealed record SearchAccountsQuery(
    Guid CompanyId,
    PagedQueryParameters Parameters,
    Guid? ParentAccountId,
    AccountGroup? AccountGroup,
    AccountCategory? AccountCategory,
    AccountType? AccountType,
    AccountStatus? Status) : IQuery<PagedResult<AccountDto>>;

public interface IAccountSearchReadStore
{
    Task<PagedResult<AccountDto>> SearchAsync(SearchAccountsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchAccountsQueryHandler(IAccountSearchReadStore readStore)
    : IRequestHandler<SearchAccountsQuery, PagedResult<AccountDto>>
{
    public Task<PagedResult<AccountDto>> Handle(SearchAccountsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}

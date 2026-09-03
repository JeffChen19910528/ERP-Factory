using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetAccountsReceivableAging;

public sealed record GetAccountsReceivableAgingQuery(Guid CompanyId, DateOnly AsOfDate) : IQuery<AccountsReceivableAgingDto>;

public interface IAccountsReceivableAgingReadStore
{
    Task<AccountsReceivableAgingDto> GetAsync(GetAccountsReceivableAgingQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetAccountsReceivableAgingQueryHandler(IAccountsReceivableAgingReadStore readStore)
    : IRequestHandler<GetAccountsReceivableAgingQuery, AccountsReceivableAgingDto>
{
    public Task<AccountsReceivableAgingDto> Handle(GetAccountsReceivableAgingQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}

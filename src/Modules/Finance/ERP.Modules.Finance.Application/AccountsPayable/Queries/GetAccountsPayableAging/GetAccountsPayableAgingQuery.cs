using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsPayable.Queries.GetAccountsPayableAging;

public sealed record GetAccountsPayableAgingQuery(Guid CompanyId, DateOnly AsOfDate) : IQuery<AccountsPayableAgingDto>;

public interface IAccountsPayableAgingReadStore
{
    Task<AccountsPayableAgingDto> GetAsync(GetAccountsPayableAgingQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetAccountsPayableAgingQueryHandler(IAccountsPayableAgingReadStore readStore)
    : IRequestHandler<GetAccountsPayableAgingQuery, AccountsPayableAgingDto>
{
    public Task<AccountsPayableAgingDto> Handle(GetAccountsPayableAgingQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}

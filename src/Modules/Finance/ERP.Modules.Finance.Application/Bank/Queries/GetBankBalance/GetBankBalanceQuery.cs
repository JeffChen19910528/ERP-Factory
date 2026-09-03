using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Bank.Queries.GetBankBalance;

/// <summary>A computed read - OpeningBalance plus every Posted Bank Transaction's own SignedAmount for one
/// Bank Account, never stored state, mirrors GetCashBalanceQuery's own convention exactly
/// (docs/specifications/usecases/finance/BankManagement.md, "Bank Balance").</summary>
public sealed record GetBankBalanceQuery(Guid CompanyId, Guid BankAccountId) : IQuery<BankBalanceDto>;

public interface IBankBalanceReadStore
{
    Task<BankBalanceDto> GetAsync(GetBankBalanceQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetBankBalanceQueryHandler(IBankBalanceReadStore readStore) : IRequestHandler<GetBankBalanceQuery, BankBalanceDto>
{
    public Task<BankBalanceDto> Handle(GetBankBalanceQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}

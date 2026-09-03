using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Cash.Queries.GetCashBalance;

/// <summary>A computed read - OpeningBalance plus every Posted Cash Transaction's own SignedAmount for one
/// Cash Account, never stored state, mirrors GetTrialBalanceQuery's own convention exactly
/// (docs/specifications/usecases/finance/CashManagement.md, "Cash Balance").</summary>
public sealed record GetCashBalanceQuery(Guid CompanyId, Guid CashAccountId) : IQuery<CashBalanceDto>;

public interface ICashBalanceReadStore
{
    Task<CashBalanceDto> GetAsync(GetCashBalanceQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetCashBalanceQueryHandler(ICashBalanceReadStore readStore) : IRequestHandler<GetCashBalanceQuery, CashBalanceDto>
{
    public Task<CashBalanceDto> Handle(GetCashBalanceQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}

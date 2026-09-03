using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.Application.LedgerBalances.Queries.GetLedgerBalances;

public sealed record GetLedgerBalancesQuery(Guid? AccountId, Guid? FiscalPeriodId) : IQuery<IReadOnlyList<LedgerBalanceDto>>;

public sealed class GetLedgerBalancesQueryHandler(ILedgerBalanceRepository ledgerBalanceRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetLedgerBalancesQuery, IReadOnlyList<LedgerBalanceDto>>
{
    public async Task<IReadOnlyList<LedgerBalanceDto>> Handle(GetLedgerBalancesQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        if (request.FiscalPeriodId is null)
        {
            return [];
        }

        var balances = await ledgerBalanceRepository.GetByFiscalPeriodAsync(companyId, request.FiscalPeriodId.Value, request.AccountId, cancellationToken);

        return balances
            .Select(b => new LedgerBalanceDto(b.Id, b.AccountId, b.FiscalPeriodId, b.OpeningBalance, b.PeriodDebitTotal, b.PeriodCreditTotal, b.ClosingBalance))
            .ToList();
    }
}

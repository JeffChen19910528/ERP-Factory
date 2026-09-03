using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashBalance;
using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.Application.Dashboard.Queries.GetCashBalanceSummary;

/// <summary>Financial Dashboard sprint - company-wide Cash position: every Active Cash Account for the
/// Company plus its own computed current balance (reused unchanged from GetCashBalanceQuery), summed to a
/// total. Never reimplements the Opening Balance + Posted Transaction computation itself.</summary>
public sealed record GetCashBalanceSummaryQuery : IQuery<CashBalanceSummaryDto>;

public sealed class GetCashBalanceSummaryQueryHandler(ICashAccountRepository cashAccountRepository, ISender sender, ICurrentUserContext currentUser)
    : IRequestHandler<GetCashBalanceSummaryQuery, CashBalanceSummaryDto>
{
    public async Task<CashBalanceSummaryDto> Handle(GetCashBalanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var accounts = await cashAccountRepository.GetAllActiveByCompanyAsync(companyId, cancellationToken);

        var lines = new List<CashAccountBalanceLineDto>();
        foreach (var account in accounts)
        {
            var balance = await sender.Send(new GetCashBalanceQuery(companyId, account.Id), cancellationToken);
            lines.Add(new CashAccountBalanceLineDto(account.Id, balance.AccountCode, balance.AccountName, balance.CurrentBalance));
        }

        return new CashBalanceSummaryDto(lines, lines.Sum(l => l.CurrentBalance));
    }
}

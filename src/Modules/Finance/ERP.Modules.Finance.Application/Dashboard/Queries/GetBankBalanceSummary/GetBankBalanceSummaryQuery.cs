using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankBalance;
using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.Application.Dashboard.Queries.GetBankBalanceSummary;

/// <summary>Financial Dashboard sprint - company-wide Bank position: every Active Bank Account for the
/// Company plus its own computed current balance (reused unchanged from GetBankBalanceQuery), summed to a
/// total. Never reimplements the Opening Balance + Posted Transaction computation itself.</summary>
public sealed record GetBankBalanceSummaryQuery : IQuery<BankBalanceSummaryDto>;

public sealed class GetBankBalanceSummaryQueryHandler(IBankAccountRepository bankAccountRepository, ISender sender, ICurrentUserContext currentUser)
    : IRequestHandler<GetBankBalanceSummaryQuery, BankBalanceSummaryDto>
{
    public async Task<BankBalanceSummaryDto> Handle(GetBankBalanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var accounts = await bankAccountRepository.GetAllActiveByCompanyAsync(companyId, cancellationToken);

        var lines = new List<BankAccountBalanceLineDto>();
        foreach (var account in accounts)
        {
            var balance = await sender.Send(new GetBankBalanceQuery(companyId, account.Id), cancellationToken);
            lines.Add(new BankAccountBalanceLineDto(account.Id, balance.AccountCode, balance.AccountName, balance.CurrentBalance));
        }

        return new BankBalanceSummaryDto(lines, lines.Sum(l => l.CurrentBalance));
    }
}

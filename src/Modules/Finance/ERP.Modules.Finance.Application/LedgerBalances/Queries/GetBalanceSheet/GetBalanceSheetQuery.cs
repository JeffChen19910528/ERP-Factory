using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Services;
using ERP.SharedKernel.Context;
using MediatR;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.Application.LedgerBalances.Queries.GetBalanceSheet;

/// <summary>Computed read over LedgerBalance joined with Account, modeled on GetTrialBalanceQuery's own
/// join/aggregate pattern (docs/specifications/usecases/finance/FinancialReports.md). Unlike Trial Balance,
/// this is a point-in-time snapshot "as of" the given Period - every Asset/Liability/Equity Account's own
/// most recent existing ClosingBalance at or before the Period, not only Accounts with a LedgerBalance row
/// for that exact Period, so a carried-forward balance with no current-Period activity still appears.</summary>
public sealed record GetBalanceSheetQuery(Guid FiscalPeriodId) : IQuery<BalanceSheetDto>;

public sealed class GetBalanceSheetQueryHandler(
    ILedgerBalanceRepository ledgerBalanceRepository, IAccountRepository accountRepository, IFiscalYearRepository fiscalYearRepository,
    ICurrentUserContext currentUser)
    : IRequestHandler<GetBalanceSheetQuery, BalanceSheetDto>
{
    public async Task<BalanceSheetDto> Handle(GetBalanceSheetQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var context = await FiscalPeriodAsOfResolver.ResolveAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);
        var accounts = await accountRepository.GetAllByCompanyAsync(companyId, cancellationToken);

        var assetLines = new List<BalanceSheetLineDto>();
        var liabilityLines = new List<BalanceSheetLineDto>();
        var equityLines = new List<BalanceSheetLineDto>();

        foreach (var account in accounts)
        {
            if (account.AccountGroup is not (AccountGroup.Asset or AccountGroup.Liability or AccountGroup.Equity))
            {
                continue;
            }

            var latest = await ledgerBalanceRepository.GetLatestExistingAsync(companyId, account.Id, context.AtOrBeforeOrderedDesc, cancellationToken);
            var closingBalance = latest?.ClosingBalance ?? 0m;

            var line = new BalanceSheetLineDto(account.Id, account.AccountCode, account.AccountName, account.AccountGroup.ToString(), closingBalance);

            switch (account.AccountGroup)
            {
                case AccountGroup.Asset:
                    assetLines.Add(line);
                    break;
                case AccountGroup.Liability:
                    liabilityLines.Add(line);
                    break;
                default:
                    equityLines.Add(line);
                    break;
            }
        }

        return new BalanceSheetDto(
            request.FiscalPeriodId, assetLines, liabilityLines, equityLines,
            assetLines.Sum(l => l.ClosingBalance), liabilityLines.Sum(l => l.ClosingBalance), equityLines.Sum(l => l.ClosingBalance));
    }
}

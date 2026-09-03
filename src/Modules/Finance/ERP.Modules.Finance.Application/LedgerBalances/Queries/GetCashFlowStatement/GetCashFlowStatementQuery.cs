using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetIncomeStatementSummary;
using ERP.Modules.Finance.Application.LedgerBalances.Services;
using ERP.SharedKernel.Context;
using MediatR;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.Application.LedgerBalances.Queries.GetCashFlowStatement;

/// <summary>Indirect-Method Cash Flow Statement, computed entirely from already-posted LedgerBalance data -
/// no per-transaction cash-flow-category tag is added to any posting command
/// (docs/specifications/usecases/finance/FinancialReports.md's GetCashFlowStatementQuery). Classification is
/// a fixed, documented mapping from the existing, immutable AccountCategory - never an invented rule engine,
/// the same "fixed enum table" precedent Financial Closing's own Closing Checklist established. Starts from
/// NetIncome (GetIncomeStatementSummaryQuery, reused unchanged) and reconciles the computed NetChangeInCash
/// against every Cash/Bank Account's own actual ClosingBalance movement for the Period.</summary>
public sealed record GetCashFlowStatementQuery(Guid FiscalPeriodId) : IQuery<CashFlowStatementDto>;

public sealed class GetCashFlowStatementQueryHandler(
    ISender sender, ILedgerBalanceRepository ledgerBalanceRepository, IAccountRepository accountRepository,
    IFiscalYearRepository fiscalYearRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCashFlowStatementQuery, CashFlowStatementDto>
{
    public async Task<CashFlowStatementDto> Handle(GetCashFlowStatementQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var context = await FiscalPeriodAsOfResolver.ResolveAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);
        var incomeStatement = await sender.Send(new GetIncomeStatementSummaryQuery(request.FiscalPeriodId), cancellationToken);
        var accounts = await accountRepository.GetAllByCompanyAsync(companyId, cancellationToken);

        var operatingLines = new List<CashFlowLineDto>();
        var investingLines = new List<CashFlowLineDto>();
        var financingLines = new List<CashFlowLineDto>();
        decimal actualCashChange = 0m;

        foreach (var account in accounts)
        {
            var currentClosing = (await ledgerBalanceRepository.GetLatestExistingAsync(
                companyId, account.Id, context.AtOrBeforeOrderedDesc, cancellationToken))?.ClosingBalance ?? 0m;
            var priorClosing = (await ledgerBalanceRepository.GetLatestExistingAsync(
                companyId, account.Id, context.StrictlyBeforeOrderedDesc, cancellationToken))?.ClosingBalance ?? 0m;
            var change = currentClosing - priorClosing;

            if (account.AccountType is AccountType.Cash or AccountType.Bank)
            {
                actualCashChange += change;
                continue;
            }

            var line = new CashFlowLineDto(
                account.Id, account.AccountCode, account.AccountName, account.AccountCategory.ToString(), priorClosing, currentClosing, 0m);

            switch (account.AccountCategory)
            {
                case AccountCategory.CurrentAsset:
                    operatingLines.Add(line with { CashEffect = -change });
                    break;
                case AccountCategory.CurrentLiability:
                    operatingLines.Add(line with { CashEffect = change });
                    break;
                case AccountCategory.FixedAsset or AccountCategory.OtherAsset:
                    investingLines.Add(line with { CashEffect = -change });
                    break;
                case AccountCategory.LongTermLiability or AccountCategory.OwnerEquity:
                    financingLines.Add(line with { CashEffect = change });
                    break;
                // RetainedEarnings is excluded - already represented by the NetIncome starting line
                // (including it too would double-count). Revenue/Expense categories are excluded the same
                // way (Report Catalog table, docs/specifications/usecases/finance/FinancialReports.md).
            }
        }

        var totalOperating = operatingLines.Sum(l => l.CashEffect);
        var totalInvesting = investingLines.Sum(l => l.CashEffect);
        var totalFinancing = financingLines.Sum(l => l.CashEffect);
        var netChangeInCash = incomeStatement.NetProfit + totalOperating + totalInvesting + totalFinancing;

        return new CashFlowStatementDto(
            request.FiscalPeriodId, incomeStatement.NetProfit, operatingLines, investingLines, financingLines, totalOperating,
            totalInvesting, totalFinancing, netChangeInCash, actualCashChange, netChangeInCash == actualCashChange);
    }
}

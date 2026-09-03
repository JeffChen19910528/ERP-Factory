using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetCashFlowStatement;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetIncomeStatementSummary;
using ERP.Modules.Finance.UnitTests.Dashboard;
using ERP.SharedKernel.Context;
using FluentAssertions;
using MediatR;
using Moq;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using LedgerBalanceAggregate = global::ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance;

namespace ERP.Modules.Finance.UnitTests.LedgerBalances;

/// <summary>Exercises GetCashFlowStatementQueryHandler's own Indirect Method computation
/// (docs/specifications/usecases/finance/FinancialReports.md) - no real database, every repository is
/// mocked (Moq); GetIncomeStatementSummaryQuery (reused unchanged) is stubbed via ISender.</summary>
public sealed class GetCashFlowStatementQueryHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    private static FiscalYearAggregate CreateTwoPeriodYear(Guid companyId) =>
        FiscalYearAggregate.Open(TenantId, companyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 1), 2, ActorId);

    private static AccountAggregate CreateAccount(Guid companyId, AccountGroup group, AccountCategory category, AccountType type, string code) =>
        AccountAggregate.Create(TenantId, companyId, code, $"{code} Account", group, category, type, null, null, true, null, new DateOnly(2026, 1, 1), null, ActorId);

    private static LedgerBalanceAggregate Balance(Guid companyId, Guid accountId, Guid periodId, decimal debit, decimal credit, AccountGroup group)
    {
        var balance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, companyId, accountId, periodId, 0m, ActorId);
        balance.ApplyPosting(debit, credit, group, ActorId);
        return balance;
    }

    [Fact]
    public async Task Handle_Should_Reconcile_When_OnlyCashAccountAndCurrentAssetMove()
    {
        var fiscalYear = CreateTwoPeriodYear(CompanyId);
        var priorPeriod = fiscalYear.Periods.ElementAt(0);
        var targetPeriod = fiscalYear.Periods.ElementAt(1);

        var cashAccount = CreateAccount(CompanyId, AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, "1000");
        var receivableAccount = CreateAccount(CompanyId, AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.AccountsReceivable, "1100");

        // Prior period: Cash = 0, Receivable = 0. Target period: Cash = 800 (net income received), Receivable = 200 (uncollected).
        var cashPrior = Balance(CompanyId, cashAccount.Id, priorPeriod.Id, 0m, 0m, AccountGroup.Asset);
        var cashCurrent = Balance(CompanyId, cashAccount.Id, targetPeriod.Id, 800m, 0m, AccountGroup.Asset);
        var receivablePrior = Balance(CompanyId, receivableAccount.Id, priorPeriod.Id, 0m, 0m, AccountGroup.Asset);
        var receivableCurrent = Balance(CompanyId, receivableAccount.Id, targetPeriod.Id, 200m, 0m, AccountGroup.Asset);

        var ledgerRepo = new Mock<ILedgerBalanceRepository>();
        var accountRepo = new Mock<IAccountRepository>();
        var fiscalYearRepo = new Mock<IFiscalYearRepository>();
        var sender = new Mock<ISender>();

        fiscalYearRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYear]);
        accountRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([cashAccount, receivableAccount]);
        sender.Setup(s => s.Send(It.Is<GetIncomeStatementSummaryQuery>(q => q.FiscalPeriodId == targetPeriod.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IncomeStatementSummaryDto(targetPeriod.Id, [], [], 1000m, 0m, 1000m));

        ledgerRepo.Setup(r => r.GetLatestExistingAsync(
                CompanyId, cashAccount.Id, It.Is<IReadOnlyList<Guid>>(ids => ids[0] == targetPeriod.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cashCurrent);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(
                CompanyId, cashAccount.Id, It.Is<IReadOnlyList<Guid>>(ids => !ids.Contains(targetPeriod.Id)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cashPrior);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(
                CompanyId, receivableAccount.Id, It.Is<IReadOnlyList<Guid>>(ids => ids[0] == targetPeriod.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(receivableCurrent);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(
                CompanyId, receivableAccount.Id, It.Is<IReadOnlyList<Guid>>(ids => !ids.Contains(targetPeriod.Id)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(receivablePrior);

        var handler = new GetCashFlowStatementQueryHandler(
            sender.Object, ledgerRepo.Object, accountRepo.Object, fiscalYearRepo.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetCashFlowStatementQuery(targetPeriod.Id), CancellationToken.None);

        // NetIncome 1000 - increase in Receivable (200, a use of cash) = 800 net change in cash.
        result.NetChangeInCash.Should().Be(800m);
        result.ActualCashChange.Should().Be(800m);
        result.IsReconciled.Should().BeTrue();
        result.OperatingLines.Should().ContainSingle(l => l.AccountId == receivableAccount.Id && l.CashEffect == -200m);
    }

    [Fact]
    public async Task Handle_Should_ExcludeRetainedEarnings_When_AccountCategoryIsRetainedEarnings()
    {
        var fiscalYear = CreateTwoPeriodYear(CompanyId);
        var priorPeriod = fiscalYear.Periods.ElementAt(0);
        var targetPeriod = fiscalYear.Periods.ElementAt(1);

        var retainedEarningsAccount = CreateAccount(
            CompanyId, AccountGroup.Equity, AccountCategory.RetainedEarnings, AccountType.RetainedEarnings, "3900");
        var prior = Balance(CompanyId, retainedEarningsAccount.Id, priorPeriod.Id, 0m, 0m, AccountGroup.Equity);
        var current = Balance(CompanyId, retainedEarningsAccount.Id, targetPeriod.Id, 0m, 1000m, AccountGroup.Equity);

        var ledgerRepo = new Mock<ILedgerBalanceRepository>();
        var accountRepo = new Mock<IAccountRepository>();
        var fiscalYearRepo = new Mock<IFiscalYearRepository>();
        var sender = new Mock<ISender>();

        fiscalYearRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYear]);
        accountRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([retainedEarningsAccount]);
        sender.Setup(s => s.Send(It.IsAny<GetIncomeStatementSummaryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IncomeStatementSummaryDto(targetPeriod.Id, [], [], 0m, 0m, 0m));
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(
                CompanyId, retainedEarningsAccount.Id, It.Is<IReadOnlyList<Guid>>(ids => ids[0] == targetPeriod.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(current);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(
                CompanyId, retainedEarningsAccount.Id, It.Is<IReadOnlyList<Guid>>(ids => !ids.Contains(targetPeriod.Id)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(prior);

        var handler = new GetCashFlowStatementQueryHandler(
            sender.Object, ledgerRepo.Object, accountRepo.Object, fiscalYearRepo.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetCashFlowStatementQuery(targetPeriod.Id), CancellationToken.None);

        result.OperatingLines.Should().BeEmpty();
        result.InvestingLines.Should().BeEmpty();
        result.FinancingLines.Should().BeEmpty();
    }
}

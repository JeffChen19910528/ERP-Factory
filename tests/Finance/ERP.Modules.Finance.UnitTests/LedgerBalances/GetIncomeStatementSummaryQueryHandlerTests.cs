using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetIncomeStatementSummary;
using ERP.Modules.Finance.UnitTests.Dashboard;
using ERP.SharedKernel.Context;
using FluentAssertions;
using Moq;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using LedgerBalanceAggregate = global::ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance;

namespace ERP.Modules.Finance.UnitTests.LedgerBalances;

/// <summary>Exercises GetIncomeStatementSummaryQueryHandler's own Revenue/Expense roll-up, mirroring
/// GetTrialBalanceQuery's join/aggregate shape (docs/specifications/usecases/finance/GeneralLedger.md,
/// Business Rule 8). No real database - ILedgerBalanceRepository/IAccountRepository are mocked (Moq).</summary>
public sealed class GetIncomeStatementSummaryQueryHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();

    private static AccountAggregate CreateAccount(Guid companyId, AccountGroup group, string code) =>
        AccountAggregate.Create(
            TenantId, companyId, code, $"{code} Account", group,
            group switch
            {
                AccountGroup.Revenue => AccountCategory.OperatingRevenue,
                AccountGroup.Expense => AccountCategory.OperatingExpense,
                AccountGroup.Asset => AccountCategory.CurrentAsset,
                AccountGroup.Liability => AccountCategory.CurrentLiability,
                _ => AccountCategory.OwnerEquity
            },
            group switch
            {
                AccountGroup.Revenue => AccountType.SalesRevenue,
                AccountGroup.Expense => AccountType.OtherOperatingExpense,
                AccountGroup.Asset => AccountType.Cash,
                AccountGroup.Liability => AccountType.AccountsPayable,
                _ => AccountType.ShareCapital
            },
            null, null, true, null, new DateOnly(2026, 1, 1), null, ActorId);

    private static LedgerBalanceAggregate CreateBalance(Guid companyId, Guid accountId, decimal closingBalance, AccountGroup group)
    {
        var balance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, companyId, accountId, FiscalPeriodId, 0m, ActorId);
        balance.ApplyPosting(
            group is AccountGroup.Revenue ? 0m : closingBalance, group is AccountGroup.Revenue ? closingBalance : 0m, group, ActorId);
        return balance;
    }

    /// <summary>The handler batch-loads accounts; resolve each id through the per-test GetByIdAsync setups.</summary>
    private static void WireBatchLookup(Mock<IAccountRepository> accountRepo) =>
        accountRepo.Setup(r => r.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns(async (IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
            {
                var result = new Dictionary<Guid, AccountAggregate>();
                foreach (var id in ids)
                {
                    var account = await accountRepo.Object.GetByIdAsync(id, ct);
                    if (account is not null)
                    {
                        result[id] = account;
                    }
                }

                return (IReadOnlyDictionary<Guid, AccountAggregate>)result;
            });

    private static (
        Mock<ILedgerBalanceRepository> LedgerBalanceRepository, Mock<IAccountRepository> AccountRepository, ICurrentUserContext CurrentUser)
        BuildMocks(Guid? companyId = null)
    {
        var accountRepo = new Mock<IAccountRepository>();
        WireBatchLookup(accountRepo);

        return (new Mock<ILedgerBalanceRepository>(), accountRepo, new FakeCurrentUserContext(TenantId, companyId ?? CompanyId, Guid.NewGuid()));
    }

    [Fact]
    public async Task Handle_Should_ReturnZeroTotals_When_PeriodHasNoBalances()
    {
        var (ledgerRepo, accountRepo, currentUser) = BuildMocks();
        ledgerRepo.Setup(r => r.GetByFiscalPeriodAsync(CompanyId, FiscalPeriodId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var handler = new GetIncomeStatementSummaryQueryHandler(ledgerRepo.Object, accountRepo.Object, currentUser);

        var result = await handler.Handle(new GetIncomeStatementSummaryQuery(FiscalPeriodId), CancellationToken.None);

        result.RevenueLines.Should().BeEmpty();
        result.ExpenseLines.Should().BeEmpty();
        result.TotalRevenue.Should().Be(0m);
        result.TotalExpense.Should().Be(0m);
        result.NetProfit.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_SumRevenueOnly_When_NoExpenseAccountsPosted()
    {
        var (ledgerRepo, accountRepo, currentUser) = BuildMocks();
        var revenueAccount1 = CreateAccount(CompanyId, AccountGroup.Revenue, "4000");
        var revenueAccount2 = CreateAccount(CompanyId, AccountGroup.Revenue, "4001");
        var balance1 = CreateBalance(CompanyId, revenueAccount1.Id, 1000m, AccountGroup.Revenue);
        var balance2 = CreateBalance(CompanyId, revenueAccount2.Id, 500m, AccountGroup.Revenue);

        ledgerRepo.Setup(r => r.GetByFiscalPeriodAsync(CompanyId, FiscalPeriodId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([balance1, balance2]);
        accountRepo.Setup(r => r.GetByIdAsync(revenueAccount1.Id, It.IsAny<CancellationToken>())).ReturnsAsync(revenueAccount1);
        accountRepo.Setup(r => r.GetByIdAsync(revenueAccount2.Id, It.IsAny<CancellationToken>())).ReturnsAsync(revenueAccount2);

        var handler = new GetIncomeStatementSummaryQueryHandler(ledgerRepo.Object, accountRepo.Object, currentUser);

        var result = await handler.Handle(new GetIncomeStatementSummaryQuery(FiscalPeriodId), CancellationToken.None);

        result.RevenueLines.Should().HaveCount(2);
        result.ExpenseLines.Should().BeEmpty();
        result.TotalRevenue.Should().Be(1500m);
        result.TotalExpense.Should().Be(0m);
        result.NetProfit.Should().Be(1500m);
    }

    [Fact]
    public async Task Handle_Should_SumExpenseOnly_When_NoRevenueAccountsPosted()
    {
        var (ledgerRepo, accountRepo, currentUser) = BuildMocks();
        var expenseAccount = CreateAccount(CompanyId, AccountGroup.Expense, "5000");
        var balance = CreateBalance(CompanyId, expenseAccount.Id, 300m, AccountGroup.Expense);

        ledgerRepo.Setup(r => r.GetByFiscalPeriodAsync(CompanyId, FiscalPeriodId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([balance]);
        accountRepo.Setup(r => r.GetByIdAsync(expenseAccount.Id, It.IsAny<CancellationToken>())).ReturnsAsync(expenseAccount);

        var handler = new GetIncomeStatementSummaryQueryHandler(ledgerRepo.Object, accountRepo.Object, currentUser);

        var result = await handler.Handle(new GetIncomeStatementSummaryQuery(FiscalPeriodId), CancellationToken.None);

        result.RevenueLines.Should().BeEmpty();
        result.ExpenseLines.Should().HaveCount(1);
        result.TotalRevenue.Should().Be(0m);
        result.TotalExpense.Should().Be(300m);
        result.NetProfit.Should().Be(-300m);
    }

    [Fact]
    public async Task Handle_Should_ComputeNetProfit_And_ExcludeNonPnlAccountGroups_When_MultipleAccounts()
    {
        var (ledgerRepo, accountRepo, currentUser) = BuildMocks();
        var revenueAccount = CreateAccount(CompanyId, AccountGroup.Revenue, "4000");
        var expenseAccount = CreateAccount(CompanyId, AccountGroup.Expense, "5000");
        var assetAccount = CreateAccount(CompanyId, AccountGroup.Asset, "1000");

        var revenueBalance = CreateBalance(CompanyId, revenueAccount.Id, 2000m, AccountGroup.Revenue);
        var expenseBalance = CreateBalance(CompanyId, expenseAccount.Id, 800m, AccountGroup.Expense);
        var assetBalance = CreateBalance(CompanyId, assetAccount.Id, 10000m, AccountGroup.Asset);

        ledgerRepo.Setup(r => r.GetByFiscalPeriodAsync(CompanyId, FiscalPeriodId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([revenueBalance, expenseBalance, assetBalance]);
        accountRepo.Setup(r => r.GetByIdAsync(revenueAccount.Id, It.IsAny<CancellationToken>())).ReturnsAsync(revenueAccount);
        accountRepo.Setup(r => r.GetByIdAsync(expenseAccount.Id, It.IsAny<CancellationToken>())).ReturnsAsync(expenseAccount);
        accountRepo.Setup(r => r.GetByIdAsync(assetAccount.Id, It.IsAny<CancellationToken>())).ReturnsAsync(assetAccount);

        var handler = new GetIncomeStatementSummaryQueryHandler(ledgerRepo.Object, accountRepo.Object, currentUser);

        var result = await handler.Handle(new GetIncomeStatementSummaryQuery(FiscalPeriodId), CancellationToken.None);

        result.RevenueLines.Should().ContainSingle(l => l.AccountId == revenueAccount.Id);
        result.ExpenseLines.Should().ContainSingle(l => l.AccountId == expenseAccount.Id);
        result.TotalRevenue.Should().Be(2000m);
        result.TotalExpense.Should().Be(800m);
        result.NetProfit.Should().Be(1200m);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherValue_When_TwoCompaniesHaveDifferentData()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();

        var revenueAccountA = CreateAccount(companyA, AccountGroup.Revenue, "4000");
        var revenueAccountB = CreateAccount(companyB, AccountGroup.Revenue, "4000");
        var balanceA = CreateBalance(companyA, revenueAccountA.Id, 100m, AccountGroup.Revenue);
        var balanceB = CreateBalance(companyB, revenueAccountB.Id, 999m, AccountGroup.Revenue);

        var ledgerRepo = new Mock<ILedgerBalanceRepository>();
        var accountRepo = new Mock<IAccountRepository>();
        WireBatchLookup(accountRepo);
        ledgerRepo.Setup(r => r.GetByFiscalPeriodAsync(companyA, FiscalPeriodId, null, It.IsAny<CancellationToken>())).ReturnsAsync([balanceA]);
        ledgerRepo.Setup(r => r.GetByFiscalPeriodAsync(companyB, FiscalPeriodId, null, It.IsAny<CancellationToken>())).ReturnsAsync([balanceB]);
        accountRepo.Setup(r => r.GetByIdAsync(revenueAccountA.Id, It.IsAny<CancellationToken>())).ReturnsAsync(revenueAccountA);
        accountRepo.Setup(r => r.GetByIdAsync(revenueAccountB.Id, It.IsAny<CancellationToken>())).ReturnsAsync(revenueAccountB);

        var handlerForCompanyA = new GetIncomeStatementSummaryQueryHandler(
            ledgerRepo.Object, accountRepo.Object, new FakeCurrentUserContext(TenantId, companyA, Guid.NewGuid()));
        var handlerForCompanyB = new GetIncomeStatementSummaryQueryHandler(
            ledgerRepo.Object, accountRepo.Object, new FakeCurrentUserContext(TenantId, companyB, Guid.NewGuid()));

        var resultA = await handlerForCompanyA.Handle(new GetIncomeStatementSummaryQuery(FiscalPeriodId), CancellationToken.None);
        var resultB = await handlerForCompanyB.Handle(new GetIncomeStatementSummaryQuery(FiscalPeriodId), CancellationToken.None);

        resultA.TotalRevenue.Should().Be(100m);
        resultB.TotalRevenue.Should().Be(999m);
    }
}

using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetBalanceSheet;
using ERP.Modules.Finance.UnitTests.Dashboard;
using ERP.SharedKernel.Context;
using FluentAssertions;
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

/// <summary>Exercises GetBalanceSheetQueryHandler's own as-of-Period snapshot
/// (docs/specifications/usecases/finance/FinancialReports.md) - no real database, ILedgerBalanceRepository/
/// IAccountRepository/IFiscalYearRepository are mocked (Moq).</summary>
public sealed class GetBalanceSheetQueryHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    private static FiscalYearAggregate CreateTwoPeriodYear(Guid companyId) =>
        FiscalYearAggregate.Open(TenantId, companyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 1), 2, ActorId);

    private static AccountAggregate CreateAccount(Guid companyId, AccountGroup group, string code) =>
        AccountAggregate.Create(
            TenantId, companyId, code, $"{code} Account", group,
            group switch
            {
                AccountGroup.Asset => AccountCategory.CurrentAsset,
                AccountGroup.Liability => AccountCategory.CurrentLiability,
                _ => AccountCategory.OwnerEquity
            },
            group switch
            {
                AccountGroup.Asset => AccountType.Inventory,
                AccountGroup.Liability => AccountType.AccountsPayable,
                _ => AccountType.ShareCapital
            },
            null, null, true, null, new DateOnly(2026, 1, 1), null, ActorId);

    private static ICurrentUserContext CurrentUser(Guid? companyId = null) => new FakeCurrentUserContext(TenantId, companyId ?? CompanyId, Guid.NewGuid());

    [Fact]
    public async Task Handle_Should_CarryForwardBalance_When_AccountHasNoActivityInTargetPeriod()
    {
        var fiscalYear = CreateTwoPeriodYear(CompanyId);
        var priorPeriod = fiscalYear.Periods.ElementAt(0);
        var targetPeriod = fiscalYear.Periods.ElementAt(1);
        var account = CreateAccount(CompanyId, AccountGroup.Asset, "1000");

        var priorBalance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, CompanyId, account.Id, priorPeriod.Id, 0m, ActorId);
        priorBalance.ApplyPosting(500m, 0m, AccountGroup.Asset, ActorId);

        var ledgerRepo = new Mock<ILedgerBalanceRepository>();
        var accountRepo = new Mock<IAccountRepository>();
        var fiscalYearRepo = new Mock<IFiscalYearRepository>();

        fiscalYearRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYear]);
        accountRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([account]);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(
                CompanyId, account.Id, It.Is<IReadOnlyList<Guid>>(ids => ids[0] == targetPeriod.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(priorBalance);

        var handler = new GetBalanceSheetQueryHandler(ledgerRepo.Object, accountRepo.Object, fiscalYearRepo.Object, CurrentUser());

        var result = await handler.Handle(new GetBalanceSheetQuery(targetPeriod.Id), CancellationToken.None);

        result.AssetLines.Should().ContainSingle(l => l.AccountId == account.Id && l.ClosingBalance == 500m);
        result.TotalAssets.Should().Be(500m);
    }

    [Fact]
    public async Task Handle_Should_AssertTotalAssetsEqualsLiabilitiesPlusEquity_When_Balanced()
    {
        var fiscalYear = CreateTwoPeriodYear(CompanyId);
        var targetPeriod = fiscalYear.Periods.ElementAt(1);

        var assetAccount = CreateAccount(CompanyId, AccountGroup.Asset, "1000");
        var liabilityAccount = CreateAccount(CompanyId, AccountGroup.Liability, "2000");
        var equityAccount = CreateAccount(CompanyId, AccountGroup.Equity, "3000");

        var assetBalance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, CompanyId, assetAccount.Id, targetPeriod.Id, 0m, ActorId);
        assetBalance.ApplyPosting(1000m, 0m, AccountGroup.Asset, ActorId);
        var liabilityBalance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, CompanyId, liabilityAccount.Id, targetPeriod.Id, 0m, ActorId);
        liabilityBalance.ApplyPosting(0m, 600m, AccountGroup.Liability, ActorId);
        var equityBalance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, CompanyId, equityAccount.Id, targetPeriod.Id, 0m, ActorId);
        equityBalance.ApplyPosting(0m, 400m, AccountGroup.Equity, ActorId);

        var ledgerRepo = new Mock<ILedgerBalanceRepository>();
        var accountRepo = new Mock<IAccountRepository>();
        var fiscalYearRepo = new Mock<IFiscalYearRepository>();

        fiscalYearRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYear]);
        accountRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([assetAccount, liabilityAccount, equityAccount]);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(CompanyId, assetAccount.Id, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(assetBalance);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(CompanyId, liabilityAccount.Id, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(liabilityBalance);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(CompanyId, equityAccount.Id, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(equityBalance);

        var handler = new GetBalanceSheetQueryHandler(ledgerRepo.Object, accountRepo.Object, fiscalYearRepo.Object, CurrentUser());

        var result = await handler.Handle(new GetBalanceSheetQuery(targetPeriod.Id), CancellationToken.None);

        result.TotalAssets.Should().Be(result.TotalLiabilities + result.TotalEquity);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherValue_When_TwoCompaniesHaveDifferentData()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var fiscalYearA = CreateTwoPeriodYear(companyA);
        var fiscalYearB = CreateTwoPeriodYear(companyB);
        var targetPeriodA = fiscalYearA.Periods.ElementAt(1);
        var targetPeriodB = fiscalYearB.Periods.ElementAt(1);

        var accountA = CreateAccount(companyA, AccountGroup.Asset, "1000");
        var accountB = CreateAccount(companyB, AccountGroup.Asset, "1000");
        var balanceA = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, companyA, accountA.Id, targetPeriodA.Id, 0m, ActorId);
        balanceA.ApplyPosting(100m, 0m, AccountGroup.Asset, ActorId);
        var balanceB = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, companyB, accountB.Id, targetPeriodB.Id, 0m, ActorId);
        balanceB.ApplyPosting(999m, 0m, AccountGroup.Asset, ActorId);

        var ledgerRepo = new Mock<ILedgerBalanceRepository>();
        var accountRepo = new Mock<IAccountRepository>();
        var fiscalYearRepo = new Mock<IFiscalYearRepository>();

        fiscalYearRepo.Setup(r => r.GetAllByCompanyAsync(companyA, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYearA]);
        fiscalYearRepo.Setup(r => r.GetAllByCompanyAsync(companyB, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYearB]);
        accountRepo.Setup(r => r.GetAllByCompanyAsync(companyA, It.IsAny<CancellationToken>())).ReturnsAsync([accountA]);
        accountRepo.Setup(r => r.GetAllByCompanyAsync(companyB, It.IsAny<CancellationToken>())).ReturnsAsync([accountB]);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(companyA, accountA.Id, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceA);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(companyB, accountB.Id, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceB);

        var handlerA = new GetBalanceSheetQueryHandler(ledgerRepo.Object, accountRepo.Object, fiscalYearRepo.Object, CurrentUser(companyA));
        var handlerB = new GetBalanceSheetQueryHandler(ledgerRepo.Object, accountRepo.Object, fiscalYearRepo.Object, CurrentUser(companyB));

        var resultA = await handlerA.Handle(new GetBalanceSheetQuery(targetPeriodA.Id), CancellationToken.None);
        var resultB = await handlerB.Handle(new GetBalanceSheetQuery(targetPeriodB.Id), CancellationToken.None);

        resultA.TotalAssets.Should().Be(100m);
        resultB.TotalAssets.Should().Be(999m);
    }
}

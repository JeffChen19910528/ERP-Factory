using ERP.Modules.Finance.Application.JournalEntries.Queries.GetGeneralLedgerDetail;
using ERP.Modules.Finance.UnitTests.Dashboard;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Moq;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using JournalEntryAggregate = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;
using JournalEntryLineInput = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryLineInput;
using LedgerBalanceAggregate = global::ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance;

namespace ERP.Modules.Finance.UnitTests.JournalEntries;

/// <summary>Exercises GetGeneralLedgerDetailQueryHandler's own running-balance computation
/// (docs/specifications/usecases/finance/FinancialReports.md) - no real database, every repository is
/// mocked (Moq).</summary>
public sealed class GetGeneralLedgerDetailQueryHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    private static AccountAggregate CreateAccount(Guid companyId, string code) =>
        AccountAggregate.Create(
            TenantId, companyId, code, $"{code} Account", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash,
            null, null, true, null, new DateOnly(2026, 1, 1), null, ActorId);

    private static (
        Mock<IJournalEntryRepository> JournalEntryRepository, Mock<IAccountRepository> AccountRepository,
        Mock<ILedgerBalanceRepository> LedgerBalanceRepository, Mock<IFiscalYearRepository> FiscalYearRepository, ICurrentUserContext CurrentUser)
        BuildMocks(Guid? companyId = null) =>
        (new Mock<IJournalEntryRepository>(), new Mock<IAccountRepository>(), new Mock<ILedgerBalanceRepository>(),
            new Mock<IFiscalYearRepository>(), new FakeCurrentUserContext(TenantId, companyId ?? CompanyId, Guid.NewGuid()));

    [Fact]
    public async Task Handle_Should_ReturnSyntheticOpeningRow_When_NoMatchingLinesExist()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var (journalRepo, accountRepo, ledgerRepo, fiscalYearRepo, currentUser) = BuildMocks();
        var account = CreateAccount(CompanyId, "1000");
        var existingBalance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, CompanyId, account.Id, fiscalPeriodId, 250m, ActorId);

        accountRepo.Setup(r => r.GetByIdAsync(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(account);
        ledgerRepo.Setup(r => r.GetByAccountAndPeriodAsync(CompanyId, account.Id, fiscalPeriodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingBalance);
        journalRepo.Setup(r => r.GetByFiscalPeriodAsync(CompanyId, fiscalPeriodId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var handler = new GetGeneralLedgerDetailQueryHandler(journalRepo.Object, accountRepo.Object, ledgerRepo.Object, fiscalYearRepo.Object, currentUser);

        var result = await handler.Handle(new GetGeneralLedgerDetailQuery(account.Id, fiscalPeriodId), CancellationToken.None);

        result.Rows.Should().ContainSingle();
        result.Rows[0].JournalEntryId.Should().BeNull();
        result.Rows[0].RunningBalance.Should().Be(250m);
        result.OpeningBalance.Should().Be(250m);
        result.ClosingBalance.Should().Be(250m);
    }

    [Fact]
    public async Task Handle_Should_ComputeRunningBalance_MatchingLedgerBalanceClosingBalance_When_MultipleLinesPosted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var (journalRepo, accountRepo, ledgerRepo, fiscalYearRepo, currentUser) = BuildMocks();
        var account = CreateAccount(CompanyId, "1000");
        var otherAccount = CreateAccount(CompanyId, "4000");

        var entry1 = JournalEntryAggregate.Create(
            TenantId, CompanyId, fiscalPeriodId, new DateOnly(2026, 2, 1), "Entry 1", null, null,
            [new JournalEntryLineInput(account.Id, 100m, 0m, null, "Line A"), new JournalEntryLineInput(otherAccount.Id, 0m, 100m, null, null)], ActorId);
        entry1.Post(ActorId);

        var entry2 = JournalEntryAggregate.Create(
            TenantId, CompanyId, fiscalPeriodId, new DateOnly(2026, 2, 5), "Entry 2", null, null,
            [new JournalEntryLineInput(otherAccount.Id, 30m, 0m, null, null), new JournalEntryLineInput(account.Id, 0m, 30m, null, "Line B")], ActorId);
        entry2.Post(ActorId);

        var existingBalance = LedgerBalanceAggregate.CreateForFirstTouch(TenantId, CompanyId, account.Id, fiscalPeriodId, 0m, ActorId);
        existingBalance.ApplyPosting(100m, 30m, AccountGroup.Asset, ActorId);

        accountRepo.Setup(r => r.GetByIdAsync(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(account);
        ledgerRepo.Setup(r => r.GetByAccountAndPeriodAsync(CompanyId, account.Id, fiscalPeriodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingBalance);
        journalRepo.Setup(r => r.GetByFiscalPeriodAsync(CompanyId, fiscalPeriodId, It.IsAny<CancellationToken>())).ReturnsAsync([entry1, entry2]);

        var handler = new GetGeneralLedgerDetailQueryHandler(journalRepo.Object, accountRepo.Object, ledgerRepo.Object, fiscalYearRepo.Object, currentUser);

        var result = await handler.Handle(new GetGeneralLedgerDetailQuery(account.Id, fiscalPeriodId), CancellationToken.None);

        result.Rows.Should().HaveCount(2);
        result.Rows[0].RunningBalance.Should().Be(100m);
        result.Rows[1].RunningBalance.Should().Be(70m);
        result.ClosingBalance.Should().Be(existingBalance.ClosingBalance);
    }

    [Fact]
    public async Task Handle_Should_ExcludeDraftEntries_When_EntryNotPosted()
    {
        var fiscalYear = FiscalYearAggregate.Open(TenantId, CompanyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 1), 2, ActorId);
        var fiscalPeriodId = fiscalYear.Periods.ElementAt(1).Id;
        var (journalRepo, accountRepo, ledgerRepo, fiscalYearRepo, currentUser) = BuildMocks();
        var account = CreateAccount(CompanyId, "1000");
        var otherAccount = CreateAccount(CompanyId, "4000");

        var draftEntry = JournalEntryAggregate.Create(
            TenantId, CompanyId, fiscalPeriodId, new DateOnly(2026, 2, 1), "Draft Entry", null, null,
            [new JournalEntryLineInput(account.Id, 500m, 0m, null, null), new JournalEntryLineInput(otherAccount.Id, 0m, 500m, null, null)], ActorId);

        accountRepo.Setup(r => r.GetByIdAsync(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(account);
        ledgerRepo.Setup(r => r.GetByAccountAndPeriodAsync(CompanyId, account.Id, fiscalPeriodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((LedgerBalanceAggregate?)null);
        fiscalYearRepo.Setup(r => r.GetAllByCompanyAsync(CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYear]);
        ledgerRepo.Setup(r => r.GetLatestExistingAsync(CompanyId, account.Id, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LedgerBalanceAggregate?)null);
        journalRepo.Setup(r => r.GetByFiscalPeriodAsync(CompanyId, fiscalPeriodId, It.IsAny<CancellationToken>())).ReturnsAsync([draftEntry]);

        var handler = new GetGeneralLedgerDetailQueryHandler(journalRepo.Object, accountRepo.Object, ledgerRepo.Object, fiscalYearRepo.Object, currentUser);

        var result = await handler.Handle(new GetGeneralLedgerDetailQuery(account.Id, fiscalPeriodId), CancellationToken.None);

        result.Rows.Should().ContainSingle();
        result.Rows[0].JournalEntryId.Should().BeNull();
        result.OpeningBalance.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_AccountBelongsToAnotherCompany()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var otherCompanyId = Guid.NewGuid();
        var (journalRepo, accountRepo, ledgerRepo, fiscalYearRepo, currentUser) = BuildMocks();
        var account = CreateAccount(otherCompanyId, "1000");

        accountRepo.Setup(r => r.GetByIdAsync(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(account);

        var handler = new GetGeneralLedgerDetailQueryHandler(journalRepo.Object, accountRepo.Object, ledgerRepo.Object, fiscalYearRepo.Object, currentUser);

        var act = () => handler.Handle(new GetGeneralLedgerDetailQuery(account.Id, fiscalPeriodId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }
}

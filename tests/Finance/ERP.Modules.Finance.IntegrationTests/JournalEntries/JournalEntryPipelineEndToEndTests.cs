using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Commands.PostJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Commands.ReverseJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetTrialBalance;
using ERP.Modules.Finance.Application.LedgerBalances.Services;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.IntegrationTests.JournalEntries;

/// <summary>
/// True end-to-end proof of the Journal Entry pipeline against real SQLite-backed repositories/unit of work:
/// full Create -> Post -> Reverse lifecycle; balance/Account guard rejections; Trial Balance correctness
/// (docs/specifications/usecases/finance/GeneralLedger.md's own Integration Test list).
/// </summary>
public class JournalEntryPipelineEndToEndTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);

    private IAccountRepository AccountRepo() => new AccountRepository(_dbFactory.Context);
    private IFiscalYearRepository FiscalYearRepo() => new FiscalYearRepository(_dbFactory.Context);
    private IJournalEntryRepository JournalEntryRepo() => new JournalEntryRepository(_dbFactory.Context);
    private ILedgerBalanceRepository LedgerBalanceRepo() => new LedgerBalanceRepository(_dbFactory.Context);
    private FinanceUnitOfWork UnitOfWork() => new(_dbFactory.Context, Mock.Of<IPublisher>());

    private async Task<Guid> CreateAccountAsync(
        FakeCurrentUserContext currentUser, string code, AccountGroup group, AccountCategory category, AccountType type) =>
        await new CreateAccountCommandHandler(AccountRepo(), Mock.Of<ICurrencyValidationService>(), UnitOfWork(), currentUser)
            .Handle(new CreateAccountCommand(code, "Account " + code, group, category, type, null, true, null, EffectiveDate, null), CancellationToken.None);

    private async Task<Guid> OpenFiscalYearAsync(FakeCurrentUserContext currentUser) =>
        await new OpenFiscalYearCommandHandler(FiscalYearRepo(), UnitOfWork(), currentUser)
            .Handle(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12), CancellationToken.None);

    private CreateJournalEntryCommandHandler CreateHandler(FakeCurrentUserContext currentUser) =>
        new(JournalEntryRepo(), FiscalYearRepo(), AccountRepo(), UnitOfWork(), currentUser);

    private PostJournalEntryCommandHandler PostHandler(FakeCurrentUserContext currentUser) =>
        new(JournalEntryRepo(), FiscalYearRepo(), new LedgerBalancePostingService(LedgerBalanceRepo(), AccountRepo(), FiscalYearRepo()), UnitOfWork(), currentUser);

    private ReverseJournalEntryCommandHandler ReverseHandler(FakeCurrentUserContext currentUser) =>
        new(JournalEntryRepo(), FiscalYearRepo(), new LedgerBalancePostingService(LedgerBalanceRepo(), AccountRepo(), FiscalYearRepo()), UnitOfWork(), currentUser);

    private async Task<(Guid CashAccountId, Guid RevenueAccountId, Guid FirstPeriodId)> SetupAsync(FakeCurrentUserContext currentUser)
    {
        var cashAccountId = await CreateAccountAsync(currentUser, "1000", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash);
        _dbFactory.Context.ChangeTracker.Clear();
        var revenueAccountId = await CreateAccountAsync(currentUser, "4000", AccountGroup.Revenue, AccountCategory.OperatingRevenue, AccountType.SalesRevenue);
        _dbFactory.Context.ChangeTracker.Clear();
        var fiscalYearId = await OpenFiscalYearAsync(currentUser);
        _dbFactory.Context.ChangeTracker.Clear();
        var fiscalYear = await FiscalYearRepo().GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;
        _dbFactory.Context.ChangeTracker.Clear();

        return (cashAccountId, revenueAccountId, firstPeriodId);
    }

    private static List<JournalEntryLineRequest> BalancedLines(Guid debitAccountId, Guid creditAccountId, decimal amount) =>
        [new(debitAccountId, amount, 0, null, null), new(creditAccountId, 0, amount, null, null)];

    [Fact]
    public async Task FullLifecycle_Should_CreatePostAndReverse()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (cashAccountId, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        var entryId = await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 15), "Cash Sale", null, null, BalancedLines(cashAccountId, revenueAccountId, 100m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await PostHandler(currentUser).Handle(new PostJournalEntryCommand(entryId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var posted = await JournalEntryRepo().GetByIdAsync(entryId);
        posted!.Status.Should().Be(JournalEntryStatus.Posted);

        var cashBalance = await LedgerBalanceRepo().GetByAccountAndPeriodAsync(CompanyId, cashAccountId, firstPeriodId);
        cashBalance.Should().NotBeNull();
        cashBalance!.ClosingBalance.Should().Be(100m);

        var revenueBalance = await LedgerBalanceRepo().GetByAccountAndPeriodAsync(CompanyId, revenueAccountId, firstPeriodId);
        revenueBalance!.ClosingBalance.Should().Be(100m);

        var reversalId = await ReverseHandler(currentUser).Handle(new ReverseJournalEntryCommand(entryId, new DateOnly(2026, 1, 16)), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var original = await JournalEntryRepo().GetByIdAsync(entryId);
        original!.Status.Should().Be(JournalEntryStatus.Reversed);

        var reversal = await JournalEntryRepo().GetByIdAsync(reversalId);
        reversal!.Status.Should().Be(JournalEntryStatus.Posted);
        reversal.SourceReferenceType.Should().Be("Finance.JournalEntry");
        reversal.SourceReferenceId.Should().Be(entryId);
        reversal.Lines.Should().Contain(l => l.AccountId == cashAccountId && l.CreditAmount == 100m);
        reversal.Lines.Should().Contain(l => l.AccountId == revenueAccountId && l.DebitAmount == 100m);

        var cashBalanceAfterReversal = await LedgerBalanceRepo().GetByAccountAndPeriodAsync(CompanyId, cashAccountId, firstPeriodId);
        cashBalanceAfterReversal!.ClosingBalance.Should().Be(0m);
    }

    [Fact]
    public async Task Create_Should_Throw_When_NotBalanced()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (cashAccountId, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        var act = () => CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(
                firstPeriodId, new DateOnly(2026, 1, 15), "Unbalanced", null, null,
                [new JournalEntryLineRequest(cashAccountId, 100, 0, null, null), new JournalEntryLineRequest(revenueAccountId, 0, 90, null, null)]),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_ENTRY_NOT_BALANCED");
    }

    [Fact]
    public async Task Create_Should_Throw_When_AccountNotPostingAllowed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (_, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        var nonPostingAccountId = await new CreateAccountCommandHandler(AccountRepo(), Mock.Of<ICurrencyValidationService>(), UnitOfWork(), currentUser)
            .Handle(
                new CreateAccountCommand("9999", "No Posting", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, false, null, EffectiveDate, null),
                CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = () => CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 15), "Test", null, null, BalancedLines(nonPostingAccountId, revenueAccountId, 50m)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_NOT_POSTING_ALLOWED");
    }

    [Fact]
    public async Task Create_Should_Throw_When_FiscalPeriodNotOpen()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (cashAccountId, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        var fiscalYear = await FiscalYearRepo().GetByIdAsync((await FiscalYearRepo().GetAllByCompanyAsync(CompanyId)).Single().Id);
        fiscalYear!.CloseFiscalPeriod(firstPeriodId, ActorId);
        FiscalYearRepo().Update(fiscalYear);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var act = () => CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 15), "Test", null, null, BalancedLines(cashAccountId, revenueAccountId, 50m)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_PERIOD_NOT_OPEN");
    }

    [Fact]
    public async Task TrialBalance_Should_HaveEqualDebitAndCreditTotals_AcrossMultipleEntries()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (cashAccountId, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        var entry1Id = await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 15), "Sale 1", null, null, BalancedLines(cashAccountId, revenueAccountId, 100m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        await PostHandler(currentUser).Handle(new PostJournalEntryCommand(entry1Id), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var entry2Id = await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 20), "Sale 2", null, null, BalancedLines(cashAccountId, revenueAccountId, 50m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        await PostHandler(currentUser).Handle(new PostJournalEntryCommand(entry2Id), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var trialBalanceHandler = new GetTrialBalanceQueryHandler(LedgerBalanceRepo(), AccountRepo(), currentUser);
        var trialBalance = await trialBalanceHandler.Handle(new GetTrialBalanceQuery(firstPeriodId), CancellationToken.None);

        trialBalance.TotalDebit.Should().Be(trialBalance.TotalCredit);
        trialBalance.TotalDebit.Should().Be(150m);
        trialBalance.Rows.Should().HaveCount(2);
    }

    public void Dispose() => _dbFactory.Dispose();
}

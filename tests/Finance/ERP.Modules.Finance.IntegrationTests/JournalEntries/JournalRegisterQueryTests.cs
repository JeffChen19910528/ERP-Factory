using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalRegister;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;

namespace ERP.Modules.Finance.IntegrationTests.JournalEntries;

/// <summary>The Journal Register (docs/specifications/usecases/finance/Journal.md) against real SQLite-backed
/// repositories - filter correctness (Type/Account) and footer-totals correctness across multiple entries
/// (Acceptance Criteria), plus the empty-result-never-an-error Edge Cases.</summary>
public class JournalRegisterQueryTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);

    private IAccountRepository AccountRepo() => new AccountRepository(_dbFactory.Context);
    private IFiscalYearRepository FiscalYearRepo() => new FiscalYearRepository(_dbFactory.Context);
    private IJournalEntryRepository JournalEntryRepo() => new JournalEntryRepository(_dbFactory.Context);
    private FinanceUnitOfWork UnitOfWork() => new(_dbFactory.Context, Mock.Of<IPublisher>());
    private IJournalRegisterReadStore RegisterReadStore() => new JournalRegisterReadStore(_dbFactory.Context);

    private async Task<Guid> CreateAccountAsync(FakeCurrentUserContext currentUser, string code, AccountGroup group, AccountCategory category, AccountType type) =>
        await new CreateAccountCommandHandler(AccountRepo(), Mock.Of<ICurrencyValidationService>(), UnitOfWork(), currentUser)
            .Handle(new CreateAccountCommand(code, "Account " + code, group, category, type, null, true, null, EffectiveDate, null), CancellationToken.None);

    private async Task<Guid> OpenFiscalYearAsync(FakeCurrentUserContext currentUser) =>
        await new OpenFiscalYearCommandHandler(FiscalYearRepo(), UnitOfWork(), currentUser)
            .Handle(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12), CancellationToken.None);

    private CreateJournalEntryCommandHandler CreateHandler(FakeCurrentUserContext currentUser) =>
        new(JournalEntryRepo(), FiscalYearRepo(), AccountRepo(), UnitOfWork(), currentUser);

    private static List<JournalEntryLineRequest> BalancedLines(Guid debitAccountId, Guid creditAccountId, decimal amount) =>
        [new(debitAccountId, amount, 0, null, null), new(creditAccountId, 0, amount, null, null)];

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

    [Fact]
    public async Task Register_Should_FilterByJournalType_And_SumTotalsAcrossMatchingEntriesOnly()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (cashAccountId, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 5), "General Entry", null, null, BalancedLines(cashAccountId, revenueAccountId, 100m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(
                firstPeriodId, new DateOnly(2026, 1, 10), "Adjustment Entry", null, null, BalancedLines(cashAccountId, revenueAccountId, 40m),
                JournalEntryType.Adjustment),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(
                firstPeriodId, new DateOnly(2026, 1, 12), "Closing Entry", null, null, BalancedLines(cashAccountId, revenueAccountId, 15m),
                JournalEntryType.Closing),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var register = await RegisterReadStore().GetAsync(
            new GetJournalRegisterQuery(CompanyId, firstPeriodId, null, null, JournalEntryType.Adjustment.ToString(), null, null));

        register.Rows.Should().ContainSingle();
        register.Rows.Single().Description.Should().Be("Adjustment Entry");
        register.TotalDebit.Should().Be(40m);
        register.TotalCredit.Should().Be(40m);
        register.Count.Should().Be(1);
    }

    [Fact]
    public async Task Register_Should_FilterByAccountId_MatchingAnyLine()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (cashAccountId, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        var otherAccountId = await CreateAccountAsync(currentUser, "5000", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense);
        _dbFactory.Context.ChangeTracker.Clear();

        await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 5), "Cash Entry", null, null, BalancedLines(cashAccountId, revenueAccountId, 100m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 6), "Other Entry", null, null, BalancedLines(otherAccountId, revenueAccountId, 30m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var register = await RegisterReadStore().GetAsync(new GetJournalRegisterQuery(CompanyId, null, null, null, null, null, cashAccountId));

        register.Rows.Should().ContainSingle(r => r.Description == "Cash Entry");
    }

    [Fact]
    public async Task Register_Should_ReturnEmpty_When_DateRangeIsInverted()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var (cashAccountId, revenueAccountId, firstPeriodId) = await SetupAsync(currentUser);

        await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 5), "Entry", null, null, BalancedLines(cashAccountId, revenueAccountId, 100m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var register = await RegisterReadStore().GetAsync(
            new GetJournalRegisterQuery(CompanyId, null, new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), null, null, null));

        register.Rows.Should().BeEmpty();
        register.TotalDebit.Should().Be(0m);
        register.TotalCredit.Should().Be(0m);
        register.Count.Should().Be(0);
    }

    public void Dispose() => _dbFactory.Dispose();
}

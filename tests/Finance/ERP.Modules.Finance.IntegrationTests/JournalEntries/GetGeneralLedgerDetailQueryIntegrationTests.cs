using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Commands.PostJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetGeneralLedgerDetail;
using ERP.Modules.Finance.Application.LedgerBalances.Services;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.SharedKernel.Exceptions;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.IntegrationTests.JournalEntries;

/// <summary>General Ledger Detail (docs/specifications/usecases/finance/FinancialReports.md) against real
/// SQLite-backed repositories - proves IJournalEntryRepository.GetByFiscalPeriodAsync (new this sprint)
/// correctly scopes by Period, and that the report's own computed running balance matches the real,
/// independently-maintained LedgerBalance.ClosingBalance for the same Account/Period (Acceptance Criteria
/// 5), plus the Company-isolation IDOR guard (Acceptance Criteria 6).</summary>
public class GetGeneralLedgerDetailQueryIntegrationTests : IDisposable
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

    private async Task<Guid> CreateAccountAsync(FakeCurrentUserContext currentUser, string code, AccountGroup group, AccountCategory category, AccountType type) =>
        await new CreateAccountCommandHandler(AccountRepo(), Mock.Of<ICurrencyValidationService>(), UnitOfWork(), currentUser)
            .Handle(new CreateAccountCommand(code, "Account " + code, group, category, type, null, true, null, EffectiveDate, null), CancellationToken.None);

    private async Task<Guid> OpenFiscalYearAsync(FakeCurrentUserContext currentUser) =>
        await new OpenFiscalYearCommandHandler(FiscalYearRepo(), UnitOfWork(), currentUser)
            .Handle(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12), CancellationToken.None);

    private CreateJournalEntryCommandHandler CreateHandler(FakeCurrentUserContext currentUser) =>
        new(JournalEntryRepo(), FiscalYearRepo(), AccountRepo(), UnitOfWork(), currentUser);

    private PostJournalEntryCommandHandler PostHandler(FakeCurrentUserContext currentUser) =>
        new(JournalEntryRepo(), FiscalYearRepo(), new LedgerBalancePostingService(LedgerBalanceRepo(), AccountRepo(), FiscalYearRepo()), UnitOfWork(), currentUser);

    private static List<JournalEntryLineRequest> BalancedLines(Guid debitAccountId, Guid creditAccountId, decimal amount) =>
        [new(debitAccountId, amount, 0, null, null), new(creditAccountId, 0, amount, null, null)];

    [Fact]
    public async Task Detail_Should_ComputeRunningBalance_MatchingRealLedgerBalance_When_TwoEntriesPosted()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var cashAccountId = await CreateAccountAsync(currentUser, "1000", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash);
        _dbFactory.Context.ChangeTracker.Clear();
        var revenueAccountId = await CreateAccountAsync(currentUser, "4000", AccountGroup.Revenue, AccountCategory.OperatingRevenue, AccountType.SalesRevenue);
        _dbFactory.Context.ChangeTracker.Clear();
        var fiscalYearId = await OpenFiscalYearAsync(currentUser);
        _dbFactory.Context.ChangeTracker.Clear();
        var fiscalYear = await FiscalYearRepo().GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;
        _dbFactory.Context.ChangeTracker.Clear();

        var entry1Id = await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 5), "Entry 1", null, null, BalancedLines(cashAccountId, revenueAccountId, 100m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        await PostHandler(currentUser).Handle(new PostJournalEntryCommand(entry1Id), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var entry2Id = await CreateHandler(currentUser).Handle(
            new CreateJournalEntryCommand(firstPeriodId, new DateOnly(2026, 1, 10), "Entry 2", null, null, BalancedLines(cashAccountId, revenueAccountId, 40m)),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        await PostHandler(currentUser).Handle(new PostJournalEntryCommand(entry2Id), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var realBalance = await LedgerBalanceRepo().GetByAccountAndPeriodAsync(CompanyId, cashAccountId, firstPeriodId);

        var handler = new GetGeneralLedgerDetailQueryHandler(JournalEntryRepo(), AccountRepo(), LedgerBalanceRepo(), FiscalYearRepo(), currentUser);
        var result = await handler.Handle(new GetGeneralLedgerDetailQuery(cashAccountId, firstPeriodId), CancellationToken.None);

        result.Rows.Should().HaveCount(2);
        result.Rows[0].RunningBalance.Should().Be(100m);
        result.Rows[1].RunningBalance.Should().Be(140m);
        result.ClosingBalance.Should().Be(realBalance!.ClosingBalance);
    }

    [Fact]
    public async Task Detail_Should_Throw_When_AccountBelongsToAnotherCompany()
    {
        var companyA = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var otherCompanyId = Guid.NewGuid();
        var companyB = new FakeCurrentUserContext(TenantId, otherCompanyId, Guid.NewGuid(), "Bob");

        var accountBId = await CreateAccountAsync(companyB, "1000", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash);
        _dbFactory.Context.ChangeTracker.Clear();
        var fiscalYearAId = await OpenFiscalYearAsync(companyA);
        _dbFactory.Context.ChangeTracker.Clear();
        var fiscalYearA = await FiscalYearRepo().GetByIdAsync(fiscalYearAId);
        var firstPeriodId = fiscalYearA!.Periods.OrderBy(p => p.PeriodNumber).First().Id;
        _dbFactory.Context.ChangeTracker.Clear();

        var handler = new GetGeneralLedgerDetailQueryHandler(JournalEntryRepo(), AccountRepo(), LedgerBalanceRepo(), FiscalYearRepo(), companyA);

        var act = () => handler.Handle(new GetGeneralLedgerDetailQuery(accountBId, firstPeriodId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}

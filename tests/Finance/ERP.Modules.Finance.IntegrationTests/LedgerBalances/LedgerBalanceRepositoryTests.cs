using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.LedgerBalances;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.LedgerBalances;

public class LedgerBalanceRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly LedgerBalanceRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid AccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    public LedgerBalanceRepositoryTests() => _repository = new LedgerBalanceRepository(_factory.Context);

    [Fact]
    public async Task Add_Then_GetByAccountAndPeriod_Should_RoundTrip()
    {
        var balance = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, FiscalPeriodId, 0m, ActorId);
        balance.ApplyPosting(100m, 0m, AccountGroup.Asset, ActorId);
        _repository.Add(balance);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByAccountAndPeriodAsync(CompanyId, AccountId, FiscalPeriodId);

        loaded.Should().NotBeNull();
        loaded!.ClosingBalance.Should().Be(100m);
        loaded.PeriodDebitTotal.Should().Be(100m);
    }

    [Fact]
    public async Task GetLatestExistingAsync_Should_ReturnFirstMatch_InOrderedList()
    {
        var period1 = Guid.NewGuid();
        var period2 = Guid.NewGuid();

        var balance1 = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, period1, 0m, ActorId);
        balance1.ApplyPosting(50m, 0m, AccountGroup.Asset, ActorId);
        var balance2 = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, period2, 0m, ActorId);
        balance2.ApplyPosting(200m, 0m, AccountGroup.Asset, ActorId);
        _repository.Add(balance1);
        _repository.Add(balance2);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var latest = await _repository.GetLatestExistingAsync(CompanyId, AccountId, [period2, period1]);

        latest.Should().NotBeNull();
        latest!.FiscalPeriodId.Should().Be(period2);
        latest.ClosingBalance.Should().Be(200m);
    }

    [Fact]
    public async Task GetByFiscalPeriodAsync_Should_ScopeByCompanyAndPeriod()
    {
        var otherCompany = Guid.NewGuid();
        var balance = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, FiscalPeriodId, 0m, ActorId);
        balance.ApplyPosting(10m, 0m, AccountGroup.Asset, ActorId);
        var otherBalance = LedgerBalance.CreateForFirstTouch(TenantId, otherCompany, AccountId, FiscalPeriodId, 0m, ActorId);
        otherBalance.ApplyPosting(20m, 0m, AccountGroup.Asset, ActorId);
        _repository.Add(balance);
        _repository.Add(otherBalance);
        await _factory.Context.SaveChangesAsync();

        var results = await _repository.GetByFiscalPeriodAsync(CompanyId, FiscalPeriodId, null);

        results.Should().ContainSingle().Which.CompanyId.Should().Be(CompanyId);
    }

    public void Dispose() => _factory.Dispose();
}

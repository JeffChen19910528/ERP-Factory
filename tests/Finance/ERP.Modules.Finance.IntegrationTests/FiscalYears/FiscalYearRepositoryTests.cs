using ERP.Modules.Finance.Domain.FiscalYears;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.FiscalYears;

public class FiscalYearRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly FiscalYearRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    public FiscalYearRepositoryTests() => _repository = new FiscalYearRepository(_factory.Context);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_WithPeriods()
    {
        var fiscalYear = FiscalYear.Open(TenantId, CompanyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12, ActorId);
        _repository.Add(fiscalYear);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(fiscalYear.Id);

        loaded.Should().NotBeNull();
        loaded!.Code.Should().Be("FY2026");
        loaded.Periods.Should().HaveCount(12);
    }

    [Fact]
    public async Task GetByPeriodDateAsync_Should_ResolveOwningYear()
    {
        var fiscalYear = FiscalYear.Open(TenantId, CompanyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12, ActorId);
        _repository.Add(fiscalYear);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByPeriodDateAsync(CompanyId, new DateOnly(2026, 6, 15));

        loaded.Should().NotBeNull();
        loaded!.Code.Should().Be("FY2026");
    }

    [Fact]
    public async Task GetByFiscalPeriodIdAsync_Should_ResolveOwningYear()
    {
        var fiscalYear = FiscalYear.Open(TenantId, CompanyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 4, ActorId);
        var periodId = fiscalYear.Periods.First().Id;
        _repository.Add(fiscalYear);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByFiscalPeriodIdAsync(CompanyId, periodId);

        loaded.Should().NotBeNull();
        loaded!.Periods.Should().Contain(p => p.Id == periodId);
    }

    [Fact]
    public async Task GetAllByCompanyAsync_Should_ScopeByCompany()
    {
        var companyB = Guid.NewGuid();
        _repository.Add(FiscalYear.Open(TenantId, CompanyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 4, ActorId));
        _repository.Add(FiscalYear.Open(TenantId, companyB, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 4, ActorId));
        await _factory.Context.SaveChangesAsync();

        var years = await _repository.GetAllByCompanyAsync(CompanyId);

        years.Should().ContainSingle();
    }

    public void Dispose() => _factory.Dispose();
}

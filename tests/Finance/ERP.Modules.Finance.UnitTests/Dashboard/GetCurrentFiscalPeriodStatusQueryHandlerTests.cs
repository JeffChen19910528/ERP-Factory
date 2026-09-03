using ERP.Modules.Finance.Application.Dashboard.Queries.GetCurrentFiscalPeriodStatus;
using FluentAssertions;
using Moq;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.UnitTests.Dashboard;

/// <summary>Exercises GetCurrentFiscalPeriodStatusQueryHandler's own "the Company's currently Open Fiscal
/// Period" resolution.</summary>
public sealed class GetCurrentFiscalPeriodStatusQueryHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static FiscalYearAggregate CreateFiscalYear(Guid companyId, string code, DateOnly start, DateOnly end) =>
        FiscalYearAggregate.Open(TenantId, companyId, code, start, end, 12, ActorId);

    [Fact]
    public async Task Handle_Should_ReturnNull_When_NoFiscalYearsExist()
    {
        var companyId = Guid.NewGuid();
        var repository = new Mock<IFiscalYearRepository>();
        repository.Setup(r => r.GetAllByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var handler = new GetCurrentFiscalPeriodStatusQueryHandler(repository.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetCurrentFiscalPeriodStatusQuery(), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnNull_When_EveryFiscalPeriodIsClosed()
    {
        var companyId = Guid.NewGuid();
        var fiscalYear = CreateFiscalYear(companyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));
        foreach (var period in fiscalYear.Periods)
        {
            fiscalYear.CloseFiscalPeriod(period.Id, ActorId);
        }

        var repository = new Mock<IFiscalYearRepository>();
        repository.Setup(r => r.GetAllByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYear]);

        var handler = new GetCurrentFiscalPeriodStatusQueryHandler(repository.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetCurrentFiscalPeriodStatusQuery(), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnEarliestOpenPeriod_When_SingleFiscalYearHasOnePeriodOpen()
    {
        var companyId = Guid.NewGuid();
        var fiscalYear = CreateFiscalYear(companyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));
        var periods = fiscalYear.Periods.OrderBy(p => p.PeriodNumber).ToList();
        for (var i = 0; i < periods.Count - 1; i++)
        {
            fiscalYear.CloseFiscalPeriod(periods[i].Id, ActorId);
        }

        var repository = new Mock<IFiscalYearRepository>();
        repository.Setup(r => r.GetAllByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYear]);

        var handler = new GetCurrentFiscalPeriodStatusQueryHandler(repository.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetCurrentFiscalPeriodStatusQuery(), CancellationToken.None);

        result.Should().NotBeNull();
        result!.FiscalPeriodId.Should().Be(periods[^1].Id);
        result.Status.Should().Be("Open");
    }

    [Fact]
    public async Task Handle_Should_PreferMostRecentFiscalYear_When_MultipleFiscalYearsHaveOpenPeriods()
    {
        var companyId = Guid.NewGuid();
        var olderYear = CreateFiscalYear(companyId, "FY2025", new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31));
        var newerYear = CreateFiscalYear(companyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        var repository = new Mock<IFiscalYearRepository>();
        repository.Setup(r => r.GetAllByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([olderYear, newerYear]);

        var handler = new GetCurrentFiscalPeriodStatusQueryHandler(repository.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetCurrentFiscalPeriodStatusQuery(), CancellationToken.None);

        result.Should().NotBeNull();
        result!.FiscalYearId.Should().Be(newerYear.Id);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var fiscalYearA = CreateFiscalYear(companyA, "FY2026-A", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));
        var fiscalYearB = CreateFiscalYear(companyB, "FY2026-B", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        var repository = new Mock<IFiscalYearRepository>();
        repository.Setup(r => r.GetAllByCompanyAsync(companyA, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYearA]);
        repository.Setup(r => r.GetAllByCompanyAsync(companyB, It.IsAny<CancellationToken>())).ReturnsAsync([fiscalYearB]);

        var handlerForCompanyA = new GetCurrentFiscalPeriodStatusQueryHandler(repository.Object, new FakeCurrentUserContext(TenantId, companyA, Guid.NewGuid()));
        var handlerForCompanyB = new GetCurrentFiscalPeriodStatusQueryHandler(repository.Object, new FakeCurrentUserContext(TenantId, companyB, Guid.NewGuid()));

        var resultA = await handlerForCompanyA.Handle(new GetCurrentFiscalPeriodStatusQuery(), CancellationToken.None);
        var resultB = await handlerForCompanyB.Handle(new GetCurrentFiscalPeriodStatusQuery(), CancellationToken.None);

        resultA!.FiscalYearId.Should().Be(fiscalYearA.Id);
        resultB!.FiscalYearId.Should().Be(fiscalYearB.Id);
        resultA.FiscalYearId.Should().NotBe(resultB.FiscalYearId);
    }
}

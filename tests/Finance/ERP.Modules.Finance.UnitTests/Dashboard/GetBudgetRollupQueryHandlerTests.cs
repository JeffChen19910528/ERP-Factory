using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVsActual;
using ERP.Modules.Finance.Application.Budget.Queries.SearchBudgetDefinitions;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetBudgetRollup;
using FluentAssertions;
using MediatR;
using Moq;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.UnitTests.Dashboard;

/// <summary>Exercises GetBudgetRollupQueryHandler's own "every Approved/Frozen Budget Definition owning the
/// requested Fiscal Period's own Fiscal Year, compared to Actual" roll-up. GetBudgetVsActualQuery is mocked -
/// never reimplements Budget vs Actual's own comparison logic.</summary>
public sealed class GetBudgetRollupQueryHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static FiscalYearAggregate CreateFiscalYear(Guid companyId) =>
        FiscalYearAggregate.Open(TenantId, companyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), 12, ActorId);

    private static BudgetDefinitionDto CreateDefinitionDto(Guid fiscalYearId, string status) =>
        new(Guid.NewGuid(), "Annual Budget", fiscalYearId, "Baseline", status, null, null, null, Guid.NewGuid(), 1, 0m, []);

    private static (Mock<ISender> Sender, Mock<IFiscalYearRepository> FiscalYearRepository, Guid FiscalPeriodId) BuildMocks(Guid companyId, FiscalYearAggregate fiscalYear)
    {
        var sender = new Mock<ISender>();
        var fiscalYearRepository = new Mock<IFiscalYearRepository>();
        var fiscalPeriodId = fiscalYear.Periods.First().Id;
        fiscalYearRepository.Setup(r => r.GetByFiscalPeriodIdAsync(companyId, fiscalPeriodId, It.IsAny<CancellationToken>())).ReturnsAsync(fiscalYear);
        return (sender, fiscalYearRepository, fiscalPeriodId);
    }

    [Fact]
    public async Task Handle_Should_ReturnZeroTotals_When_FiscalPeriodDoesNotResolveToAnyFiscalYear()
    {
        var companyId = Guid.NewGuid();
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        var fiscalYearRepository = new Mock<IFiscalYearRepository>();
        fiscalYearRepository.Setup(r => r.GetByFiscalPeriodIdAsync(companyId, fiscalPeriodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FiscalYearAggregate?)null);

        var handler = new GetBudgetRollupQueryHandler(sender.Object, fiscalYearRepository.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetBudgetRollupQuery(fiscalPeriodId), CancellationToken.None);

        result.Definitions.Should().BeEmpty();
        result.TotalBudgetAmount.Should().Be(0m);
        result.TotalActualAmount.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_ReturnZeroTotals_When_NoActiveBudgetDefinitions()
    {
        var companyId = Guid.NewGuid();
        var fiscalYear = CreateFiscalYear(companyId);
        var (sender, fiscalYearRepository, fiscalPeriodId) = BuildMocks(companyId, fiscalYear);

        sender.Setup(s => s.Send(It.Is<SearchBudgetDefinitionsQuery>(q => q.CompanyId == companyId && q.FiscalYearId == fiscalYear.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<BudgetDefinitionDto>([], 1, 200, 0));

        var handler = new GetBudgetRollupQueryHandler(sender.Object, fiscalYearRepository.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetBudgetRollupQuery(fiscalPeriodId), CancellationToken.None);

        result.Definitions.Should().BeEmpty();
        result.TotalBudgetAmount.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_ExcludeNonActiveDefinitions_And_IncludeApprovedAndFrozen_When_Multiple()
    {
        var companyId = Guid.NewGuid();
        var fiscalYear = CreateFiscalYear(companyId);
        var (sender, fiscalYearRepository, fiscalPeriodId) = BuildMocks(companyId, fiscalYear);

        var approvedDefinition = CreateDefinitionDto(fiscalYear.Id, "Approved");
        var frozenDefinition = CreateDefinitionDto(fiscalYear.Id, "Frozen");
        var draftDefinition = CreateDefinitionDto(fiscalYear.Id, "Draft");

        sender.Setup(s => s.Send(It.Is<SearchBudgetDefinitionsQuery>(q => q.CompanyId == companyId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<BudgetDefinitionDto>([approvedDefinition, frozenDefinition, draftDefinition], 1, 200, 3));

        sender.Setup(s => s.Send(It.Is<GetBudgetVsActualQuery>(q => q.BudgetDefinitionId == approvedDefinition.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BudgetVsActualDto(approvedDefinition.Id, Guid.NewGuid(), 1, [], 1000m, 800m));
        sender.Setup(s => s.Send(It.Is<GetBudgetVsActualQuery>(q => q.BudgetDefinitionId == frozenDefinition.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BudgetVsActualDto(frozenDefinition.Id, Guid.NewGuid(), 1, [], 500m, 600m));

        var handler = new GetBudgetRollupQueryHandler(sender.Object, fiscalYearRepository.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetBudgetRollupQuery(fiscalPeriodId), CancellationToken.None);

        result.Definitions.Should().HaveCount(2);
        result.TotalBudgetAmount.Should().Be(1500m);
        result.TotalActualAmount.Should().Be(1400m);
        result.TotalVarianceAmount.Should().Be(-100m);
        sender.Verify(s => s.Send(It.Is<GetBudgetVsActualQuery>(q => q.BudgetDefinitionId == draftDefinition.Id), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var fiscalYearA = CreateFiscalYear(companyA);
        var fiscalYearB = CreateFiscalYear(companyB);
        var fiscalPeriodIdA = fiscalYearA.Periods.First().Id;
        var fiscalPeriodIdB = fiscalYearB.Periods.First().Id;

        var definitionA = CreateDefinitionDto(fiscalYearA.Id, "Approved");
        var definitionB = CreateDefinitionDto(fiscalYearB.Id, "Approved");

        var fiscalYearRepository = new Mock<IFiscalYearRepository>();
        fiscalYearRepository.Setup(r => r.GetByFiscalPeriodIdAsync(companyA, fiscalPeriodIdA, It.IsAny<CancellationToken>())).ReturnsAsync(fiscalYearA);
        fiscalYearRepository.Setup(r => r.GetByFiscalPeriodIdAsync(companyB, fiscalPeriodIdB, It.IsAny<CancellationToken>())).ReturnsAsync(fiscalYearB);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<SearchBudgetDefinitionsQuery>(q => q.CompanyId == companyA), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<BudgetDefinitionDto>([definitionA], 1, 200, 1));
        sender.Setup(s => s.Send(It.Is<SearchBudgetDefinitionsQuery>(q => q.CompanyId == companyB), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<BudgetDefinitionDto>([definitionB], 1, 200, 1));
        sender.Setup(s => s.Send(It.Is<GetBudgetVsActualQuery>(q => q.BudgetDefinitionId == definitionA.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BudgetVsActualDto(definitionA.Id, Guid.NewGuid(), 1, [], 10m, 10m));
        sender.Setup(s => s.Send(It.Is<GetBudgetVsActualQuery>(q => q.BudgetDefinitionId == definitionB.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BudgetVsActualDto(definitionB.Id, Guid.NewGuid(), 1, [], 9999m, 9999m));

        var handlerForCompanyA = new GetBudgetRollupQueryHandler(sender.Object, fiscalYearRepository.Object, new FakeCurrentUserContext(TenantId, companyA, Guid.NewGuid()));
        var handlerForCompanyB = new GetBudgetRollupQueryHandler(sender.Object, fiscalYearRepository.Object, new FakeCurrentUserContext(TenantId, companyB, Guid.NewGuid()));

        var resultA = await handlerForCompanyA.Handle(new GetBudgetRollupQuery(fiscalPeriodIdA), CancellationToken.None);
        var resultB = await handlerForCompanyB.Handle(new GetBudgetRollupQuery(fiscalPeriodIdB), CancellationToken.None);

        resultA.TotalBudgetAmount.Should().Be(10m);
        resultB.TotalBudgetAmount.Should().Be(9999m);
    }
}

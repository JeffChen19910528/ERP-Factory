using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetBudgetRollup;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class BudgetVsActualReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new BudgetVsActualReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.BudgetVsActual");
        provider.DisplayName.Should().Be("Finance - Budget vs Actual");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new BudgetVsActualReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_FiscalPeriodIdParameterMissing()
    {
        var provider = new BudgetVsActualReportDataProvider(
            Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.Budget.Read"]));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnDefinitionRowsPlusTotalRow_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetBudgetRollupQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BudgetRollupDto(
                fiscalPeriodId, [new BudgetRollupLineDto(Guid.NewGuid(), "Annual Budget", 1000m, 900m, -100m)], 1000m, 900m, -100m));

        var provider = new BudgetVsActualReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.Budget.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().HaveCount(2);
        result.Rows.Should().ContainSingle(r => (bool)r["IsTotalRow"]! && (decimal)r["VarianceAmount"]! == -100m);
    }
}

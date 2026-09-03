using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetTrialBalance;
using ERP.Modules.Finance.Application.Reports.Providers;
using ERP.Modules.Finance.UnitTests.Dashboard;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Reports.Providers;

public sealed class TrialBalanceReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new TrialBalanceReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.TrialBalance");
        provider.DisplayName.Should().Be("Finance - Trial Balance");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new TrialBalanceReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_FiscalPeriodIdParameterMissing()
    {
        var provider = new TrialBalanceReportDataProvider(
            Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.LedgerBalance.Read"]));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnRowsPlusOneTotalRow_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetTrialBalanceQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TrialBalanceDto(
                fiscalPeriodId, [new TrialBalanceRowDto(Guid.NewGuid(), "1000", "Cash", "Asset", 500m, 0m, 500m)], 500m, 500m));

        var provider = new TrialBalanceReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.LedgerBalance.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().HaveCount(2); // 1 account row + 1 total row.
        result.Rows.Count(r => (bool)r["IsTotalRow"]!).Should().Be(1);
    }
}

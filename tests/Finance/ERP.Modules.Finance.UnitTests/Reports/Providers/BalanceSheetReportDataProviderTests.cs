using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetBalanceSheet;
using ERP.Modules.Finance.Application.Reports.Providers;
using ERP.Modules.Finance.UnitTests.Dashboard;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Reports.Providers;

public sealed class BalanceSheetReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new BalanceSheetReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.BalanceSheet");
        provider.DisplayName.Should().Be("Finance - Balance Sheet");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new BalanceSheetReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnLinesPlusThreeTotalRows_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetBalanceSheetQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BalanceSheetDto(
                fiscalPeriodId,
                [new BalanceSheetLineDto(Guid.NewGuid(), "1000", "Cash", "Asset", 1000m)],
                [new BalanceSheetLineDto(Guid.NewGuid(), "2000", "Payable", "Liability", 400m)],
                [new BalanceSheetLineDto(Guid.NewGuid(), "3000", "Capital", "Equity", 600m)],
                1000m, 400m, 600m));

        var provider = new BalanceSheetReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.LedgerBalance.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().HaveCount(6); // 3 lines + 3 total rows.
        result.Rows.Count(r => (string)r["RowKind"]! == "TotalRow").Should().Be(3);
    }
}

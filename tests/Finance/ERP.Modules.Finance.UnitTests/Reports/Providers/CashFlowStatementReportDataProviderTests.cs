using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetCashFlowStatement;
using ERP.Modules.Finance.Application.Reports.Providers;
using ERP.Modules.Finance.UnitTests.Dashboard;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Reports.Providers;

public sealed class CashFlowStatementReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new CashFlowStatementReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.CashFlowStatement");
        provider.DisplayName.Should().Be("Finance - Cash Flow Statement");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new CashFlowStatementReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_IncludeReconciliationFlagRow_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetCashFlowStatementQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashFlowStatementDto(fiscalPeriodId, 1000m, [], [], [], 0m, 0m, 0m, 1000m, 1000m, true));

        var provider = new CashFlowStatementReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.LedgerBalance.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().Contain(r => (string)r["RowKind"]! == "ReconciliationFlag" && (decimal)r["CashEffect"]! == 1m);
    }
}

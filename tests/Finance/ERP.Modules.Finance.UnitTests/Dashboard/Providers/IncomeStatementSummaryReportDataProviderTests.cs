using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetIncomeStatementSummary;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class IncomeStatementSummaryReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new IncomeStatementSummaryReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.IncomeStatementSummary");
        provider.DisplayName.Should().Be("Finance - Income Statement Summary");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new IncomeStatementSummaryReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_FiscalPeriodIdParameterMissing()
    {
        var provider = new IncomeStatementSummaryReportDataProvider(
            Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.LedgerBalance.Read"]));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnLinesPlusThreeTotalRows_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetIncomeStatementSummaryQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IncomeStatementSummaryDto(
                fiscalPeriodId,
                [new IncomeStatementLineDto(Guid.NewGuid(), "4000", "Sales", "Revenue", 1000m)],
                [new IncomeStatementLineDto(Guid.NewGuid(), "5000", "Rent", "Expense", 400m)],
                1000m, 400m, 600m));

        var provider = new IncomeStatementSummaryReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.LedgerBalance.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().HaveCount(5); // 1 revenue line + 1 expense line + 3 total rows.
        result.Rows.Count(r => (string)r["RowKind"]! == "TotalRow").Should().Be(3);
    }
}

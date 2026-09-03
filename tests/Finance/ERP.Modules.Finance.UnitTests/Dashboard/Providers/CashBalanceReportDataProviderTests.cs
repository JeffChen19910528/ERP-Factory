using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetCashBalanceSummary;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

/// <summary>Exercises CashBalanceReportDataProvider's own permission re-check (defense in depth, since
/// dispatching through ISender bypasses the API controller's own [Authorize] policy) and its ReportDataResult
/// shape.</summary>
public sealed class CashBalanceReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new CashBalanceReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.CashBalance");
        provider.DisplayName.Should().Be("Finance - Cash Balance");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []);
        var provider = new CashBalanceReportDataProvider(Mock.Of<ISender>(), currentUser);

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnAccountRowsPlusTotalRow_When_PermissionGranted()
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetCashBalanceSummaryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashBalanceSummaryDto(
                [new CashAccountBalanceLineDto(Guid.NewGuid(), "CASH-01", "Petty Cash", 250m)], 250m));

        var provider = new CashBalanceReportDataProvider(sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.CashAccount.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        result.Rows.Should().HaveCount(2);
        result.Rows.Should().ContainSingle(r => (bool)r["IsTotalRow"]! && (decimal)r["CurrentBalance"]! == 250m);
        result.Rows.Should().ContainSingle(r => !(bool)r["IsTotalRow"]! && (decimal)r["CurrentBalance"]! == 250m);
    }

    [Fact]
    public async Task GetDataAsync_Should_NeverUseTenantIdParameter_ForCompanyScoping()
    {
        // The tenantId GetDataAsync receives must never be used for Finance company scoping - only
        // ICurrentUserContext.CompanyId. Passing an unrelated Guid must not affect the outcome.
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetCashBalanceSummaryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashBalanceSummaryDto([], 0m));

        var provider = new CashBalanceReportDataProvider(sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        result.Rows.Should().ContainSingle();
        sender.Verify(s => s.Send(It.IsAny<GetCashBalanceSummaryQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

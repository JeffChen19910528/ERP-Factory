using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetCurrentFiscalPeriodStatus;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class ClosingStatusReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new ClosingStatusReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.ClosingStatus");
        provider.DisplayName.Should().Be("Finance - Closing Status");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new ClosingStatusReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnZeroRows_When_NoFiscalPeriodIsOpen()
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetCurrentFiscalPeriodStatusQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FiscalPeriodStatusDto?)null);

        var provider = new ClosingStatusReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.FiscalYear.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        result.Rows.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnOneRow_When_AFiscalPeriodIsOpen()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetCurrentFiscalPeriodStatusQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FiscalPeriodStatusDto(fiscalPeriodId, Guid.NewGuid(), 3, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31), "Open"));

        var provider = new ClosingStatusReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.FiscalYear.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        result.Rows.Should().ContainSingle(r => (Guid)r["FiscalPeriodId"]! == fiscalPeriodId && (string)r["Status"]! == "Open");
    }
}

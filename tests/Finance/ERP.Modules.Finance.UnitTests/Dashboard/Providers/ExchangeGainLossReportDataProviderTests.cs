using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetExchangeGainLoss;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class ExchangeGainLossReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new ExchangeGainLossReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.ExchangeGainLoss");
        provider.DisplayName.Should().Be("Finance - Exchange Gain/Loss");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new ExchangeGainLossReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_FiscalPeriodIdParameterMissing()
    {
        var provider = new ExchangeGainLossReportDataProvider(
            Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.ExchangeGainLoss.Read"]));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnCurrencyRowsPlusTotalRow_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetExchangeGainLossQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExchangeGainLossDto(
                fiscalPeriodId, 100m, 40m, 20m, 10m, [new ExchangeGainLossByCurrencyDto(Guid.NewGuid(), 100m, 40m, 20m, 10m)]));

        var provider = new ExchangeGainLossReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.ExchangeGainLoss.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().HaveCount(2);
        result.Rows.Should().ContainSingle(r => (bool)r["IsTotalRow"]! && (decimal)r["RealizedGain"]! == 100m);
    }
}

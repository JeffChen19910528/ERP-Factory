using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetTaxPositionSummary;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class TaxPositionReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new TaxPositionReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.TaxPosition");
        provider.DisplayName.Should().Be("Finance - Tax Position");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new TaxPositionReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_FiscalPeriodIdParameterMissing()
    {
        var provider = new TaxPositionReportDataProvider(
            Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.TaxSettlement.Read"]));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnProfileRowsPlusTotalRow_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetTaxPositionSummaryQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxPositionSummaryDto(fiscalPeriodId, [new TaxPositionLineDto(Guid.NewGuid(), 100m, 80m, -20m)], 100m, 80m, -20m));

        var provider = new TaxPositionReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.TaxSettlement.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().HaveCount(2);
        result.Rows.Should().ContainSingle(r => (bool)r["IsTotalRow"]! && (decimal)r["NetTax"]! == -20m);
    }
}

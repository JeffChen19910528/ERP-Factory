using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetFixedAssetSummary;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class FixedAssetSummaryReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new FixedAssetSummaryReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.FixedAssetSummary");
        provider.DisplayName.Should().Be("Finance - Fixed Asset Summary");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new FixedAssetSummaryReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnAssetRowsPlusTotalRow_When_PermissionGranted()
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetFixedAssetSummaryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FixedAssetSummaryDto(
                [new FixedAssetSummaryLineDto(Guid.NewGuid(), "FA-01", "Laptop", 2000m, 500m, 1500m)], 1, 2000m, 500m, 1500m));

        var provider = new FixedAssetSummaryReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.FixedAsset.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        result.Rows.Should().HaveCount(2);
        result.Rows.Should().ContainSingle(r => (bool)r["IsTotalRow"]! && (decimal)r["NetBookValue"]! == 1500m);
    }
}
